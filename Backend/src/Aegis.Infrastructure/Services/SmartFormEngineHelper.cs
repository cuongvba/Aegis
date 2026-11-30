using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Aegis.Domain.Entities;
using Aegis.Domain.Security;
using NPOI.XWPF.UserModel;

namespace Aegis.Infrastructure.Services;

public sealed record CustomerNfcProfile(
    string CccdNumber,
    string OldIdNumber,
    string FullName,
    string DateOfBirth,
    string Gender,
    string PermanentAddress,
    string IssueDate,
    string SourceChannel);

public sealed record DynamicTableData(
    string TableName,
    List<string> Headers,
    List<Dictionary<string, string>> Rows);

public sealed record InspectionCriterionDef(
    string Key,
    string Label,
    string Severity,
    bool Required);

public sealed record InspectionSubmissionItem(
    string CriterionKey,
    bool Passed,
    string? Note);

public static class SmartFormEngineHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Parses Vietnam CCCD QR / NFC chip payload (7 pipe-delimited fields or JSON NFC object).
    /// Format: CCCD|OldCMND|FullName|ddMMyyyy|Gender|Address|IssueDate
    /// </summary>
    public static CustomerNfcProfile ParseCccdNfcOrQr(string rawPayload)
    {
        if (string.IsNullOrWhiteSpace(rawPayload))
            throw new ArgumentException("NFC/QR CCCD payload is empty.");

        var trimmed = rawPayload.Trim();
        if (trimmed.StartsWith('{'))
        {
            using var doc = JsonDocument.Parse(trimmed);
            var r = doc.RootElement;
            string GetStr(string prop) => r.TryGetProperty(prop, out var v) ? v.GetString() ?? "" : "";
            return new CustomerNfcProfile(
                CccdNumber: GetStr("cccdNumber"),
                OldIdNumber: GetStr("oldIdNumber"),
                FullName: GetStr("fullName"),
                DateOfBirth: GetStr("dateOfBirth"),
                Gender: GetStr("gender"),
                PermanentAddress: GetStr("permanentAddress"),
                IssueDate: GetStr("issueDate"),
                SourceChannel: "NFC_CHIP");
        }

        var parts = trimmed.Split('|');
        if (parts.Length < 6)
            throw new ArgumentException("Invalid CCCD QR/NFC payload format. Expected >= 6 pipe-delimited fields.");

        static string FormatDate(string d) => d.Length == 8 ? $"{d[..2]}/{d[2..4]}/{d[4..8]}" : d;

        return new CustomerNfcProfile(
            CccdNumber: parts[0].Trim(),
            OldIdNumber: parts[1].Trim(),
            FullName: parts[2].Trim(),
            DateOfBirth: FormatDate(parts[3].Trim()),
            Gender: parts[4].Trim(),
            PermanentAddress: parts[5].Trim(),
            IssueDate: parts.Length >= 7 ? FormatDate(parts[6].Trim()) : string.Empty,
            SourceChannel: "QR_BARCODE");
    }

    public static IsmsUnifiedAsset BuildCustomerInformationAsset(Guid tenantId, CustomerNfcProfile profile, string orgTier = "TRAN_OFFICE")
    {
        var attrs = JsonSerializer.Serialize(new
        {
            profile.CccdNumber,
            profile.OldIdNumber,
            profile.FullName,
            profile.DateOfBirth,
            profile.Gender,
            profile.PermanentAddress,
            profile.IssueDate,
            profile.SourceChannel,
            verifiedAtUtc = DateTime.UtcNow
        }, JsonOpts);

        var seal = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{tenantId:N}|{profile.CccdNumber}|{profile.FullName}"))).ToLowerInvariant();
        return new IsmsUnifiedAsset
        {
            TenantId = tenantId,
            OrgTier = orgTier.ToUpperInvariant(),
            AssetCode = $"CUST-{profile.CccdNumber}",
            AssetType = "INFORMATION",
            SubType = "CUSTOMER_PROFILE",
            MaterializedPath = $"/{orgTier.ToUpperInvariant()}/CUSTOMER/CUST-{profile.CccdNumber}",
            Name = profile.FullName,
            Classification = "RESTRICTED",
            Status = "ACTIVE",
            OwnerUnit = orgTier.ToUpperInvariant(),
            Custodian = "NFC/QR Intake Counter",
            Location = profile.PermanentAddress,
            AcquiredDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            ControlNote = $"Verified via {profile.SourceChannel} | CCCD={profile.CccdNumber}",
            AttributesJson = attrs,
            AuditSeal = seal,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    /// <summary>
    /// Merges {{Entity.Field}} variables and expands {{#table:ListName}}...{{/table}} dynamic tables into HTML.
    /// </summary>
    public static string RenderHtml(
        string bodyTemplate,
        IDictionary<string, string> variables,
        IReadOnlyDictionary<string, List<Dictionary<string, string>>>? tables = null)
    {
        var output = bodyTemplate ?? string.Empty;

        if (tables != null)
        {
            output = Regex.Replace(output, @"\{\{#table:([A-Za-z0-9_]+)\}\}([\s\S]*?)\{\{/table\}\}", match =>
            {
                var tableName = match.Groups[1].Value;
                var rowTpl = match.Groups[2].Value;
                if (!tables.TryGetValue(tableName, out var rows) || rows.Count == 0)
                    return string.Empty;

                var sb = new StringBuilder();
                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    var renderedRow = rowTpl.Replace("{{row._index}}", (i + 1).ToString());
                    renderedRow = Regex.Replace(renderedRow, @"\{\{row\.([A-Za-z0-9_]+)\}\}", m =>
                    {
                        var col = m.Groups[1].Value;
                        return row.TryGetValue(col, out var val) ? System.Net.WebUtility.HtmlEncode(val) : string.Empty;
                    });
                    sb.Append(renderedRow);
                }
                return sb.ToString();
            });
        }

        output = Regex.Replace(output, @"\{\{([A-Za-z0-9_.]+)\}\}", m =>
        {
            var key = m.Groups[1].Value;
            return variables.TryGetValue(key, out var val) ? System.Net.WebUtility.HtmlEncode(val) : string.Empty;
        });

        return output;
    }

    /// <summary>
    /// Generates a genuine OpenXML .docx binary document using NPOI XWPF with merged paragraphs and dynamic data tables.
    /// </summary>
    public static byte[] RenderDocxBytes(
        string documentTitle,
        string mergedPlainText,
        IEnumerable<DynamicTableData>? tables = null)
    {
        using var doc = new XWPFDocument();

        var titlePara = doc.CreateParagraph();
        var titleRun = titlePara.CreateRun();
        titleRun.IsBold = true;
        titleRun.FontSize = 14;
        titleRun.SetText(documentTitle);

        var cleanText = Regex.Replace(mergedPlainText ?? string.Empty, "<[^>]+>", "\n");
        foreach (var line in cleanText.Split('\n').Select(l => l.Trim()).Where(l => !string.IsNullOrWhiteSpace(l)))
        {
            var p = doc.CreateParagraph();
            p.CreateRun().SetText(line);
        }

        if (tables != null)
        {
            foreach (var tblData in tables)
            {
                if (tblData.Headers.Count == 0) continue;
                var labelPara = doc.CreateParagraph();
                var labelRun = labelPara.CreateRun();
                labelRun.IsBold = true;
                labelRun.SetText(tblData.TableName);

                var tbl = doc.CreateTable(1 + tblData.Rows.Count, tblData.Headers.Count);
                for (int c = 0; c < tblData.Headers.Count; c++)
                {
                    var cellPara = tbl.GetRow(0).GetCell(c).Paragraphs[0];
                    var r = cellPara.CreateRun();
                    r.IsBold = true;
                    r.SetText(tblData.Headers[c]);
                }

                for (int rIdx = 0; rIdx < tblData.Rows.Count; rIdx++)
                {
                    var rowDict = tblData.Rows[rIdx];
                    for (int c = 0; c < tblData.Headers.Count; c++)
                    {
                        rowDict.TryGetValue(tblData.Headers[c], out var cellVal);
                        tbl.GetRow(rIdx + 1).GetCell(c).SetText(cellVal ?? string.Empty);
                    }
                }
            }
        }

        using var ms = new MemoryStream();
        doc.Write(ms);
        return ms.ToArray();
    }

    public static IReadOnlyList<DocumentTaxonomyNode> GetDefaultTaxonomyNodes(Guid tenantId) => new List<DocumentTaxonomyNode>
    {
        new() { TenantId = tenantId, NodeCode = "DOMAIN", DisplayName = "1. Mảng Nghiệp vụ", ParentNodeCode = "", AllowedChildCodesJson = "[\"CUSTOMER\"]", DefaultPolicyCode = "DOMAIN_ROOT", DisplayOrder = 1 },
        new() { TenantId = tenantId, NodeCode = "CUSTOMER", DisplayName = "2. Khách hàng (NFC CCCD)", ParentNodeCode = "DOMAIN", AllowedChildCodesJson = "[\"PROFILE\"]", DefaultPolicyCode = "CUSTOMER_PROFILE", DefaultInspectionCode = "CHK_KYC_PROFILE", DisplayOrder = 2 },
        new() { TenantId = tenantId, NodeCode = "PROFILE", DisplayName = "3. Bộ Hồ sơ (Profiles)", ParentNodeCode = "CUSTOMER", AllowedChildCodesJson = "[\"CONTRACT\"]", DefaultPolicyCode = "CUSTOMER_PROFILE", DefaultInspectionCode = "CHK_KYC_PROFILE", DisplayOrder = 3 },
        new() { TenantId = tenantId, NodeCode = "CONTRACT", DisplayName = "4. Hợp đồng Chính", ParentNodeCode = "PROFILE", AllowedChildCodesJson = "[\"SUB_CONTRACT\",\"VOUCHER\",\"REPORT\"]", DefaultPolicyCode = "CONTRACT", DefaultInspectionCode = "CHK_CONTRACT", DisplayOrder = 4 },
        new() { TenantId = tenantId, NodeCode = "SUB_CONTRACT", DisplayName = "5. Tiểu hợp đồng & Phụ lục", ParentNodeCode = "CONTRACT", AllowedChildCodesJson = "[\"VOUCHER\"]", DefaultPolicyCode = "CONTRACT", DefaultInspectionCode = "CHK_CONTRACT", DisplayOrder = 5 },
        new() { TenantId = tenantId, NodeCode = "VOUCHER", DisplayName = "6. Chứng từ Thực hiện Nghiệp vụ", ParentNodeCode = "CONTRACT", AllowedChildCodesJson = "[\"REPORT\"]", DefaultPolicyCode = "VOUCHER", DefaultInspectionCode = "CHK_VOUCHER", DisplayOrder = 6 },
        new() { TenantId = tenantId, NodeCode = "REPORT", DisplayName = "7. Báo cáo & Biên bản Kiểm tra", ParentNodeCode = "VOUCHER", AllowedChildCodesJson = "[]", DefaultPolicyCode = "INSPECTION_REPORT", DefaultInspectionCode = "CHK_REPORT", DisplayOrder = 7 },
    };

    public static IReadOnlyList<InspectionChecklistTemplate> GetDefaultInspectionChecklists(Guid tenantId) => new List<InspectionChecklistTemplate>
    {
        new()
        {
            TenantId = tenantId,
            ChecklistCode = "CHK_CONTRACT",
            DocSubType = "CONTRACT",
            Title = "Biểu Kiểm Tra Hợp Đồng & Tài Sản Bảo Đảm",
            CriteriaJson = JsonSerializer.Serialize(new InspectionCriterionDef[]
            {
                new("KYC_CCCD_MATCH", "Khớp thông tin CCCD/NFC với Khách hàng", "CRITICAL", true),
                new("COLLATERAL_TABLE_COMPLETE", "Bảng danh sách Tài sản bảo đảm đầy đủ giá trị & mã tài sản", "CRITICAL", true),
                new("DUAL_SIGNATURE", "Đầy đủ chữ ký Khách hàng & Người có thẩm quyền ORG", "MAJOR", true),
                new("ARCHIVE_SCAN_QUALITY", "Bản scan số hóa rõ nét, không mất góc", "MINOR", false),
            }, JsonOpts)
        },
        new()
        {
            TenantId = tenantId,
            ChecklistCode = "CHK_KYC_PROFILE",
            DocSubType = "CUSTOMER_PROFILE",
            Title = "Biểu Kiểm Tra Hồ Sơ Định Danh Khách Hàng (KYC / NFC)",
            CriteriaJson = JsonSerializer.Serialize(new InspectionCriterionDef[]
            {
                new("NFC_OR_QR_VERIFIED", "Đã quét xác thực CCCD gắn chip (NFC/QR)", "CRITICAL", true),
                new("ADDRESS_MATCH", "Địa chỉ thường trú khớp tờ khai", "MAJOR", true),
            }, JsonOpts)
        }
    };

    public static IReadOnlyList<SmartFormTemplate> GetDefaultSmartFormTemplates(Guid tenantId) => new List<SmartFormTemplate>
    {
        new()
        {
            TenantId = tenantId,
            TemplateCode = "HD_TIN_DUNG_DYNAMIC",
            DocSubType = "CONTRACT",
            Name = "Hợp đồng Tín dụng & Bảng Tài sản Động (NFC CCCD)",
            OutputFormat = "HTML",
            DefaultApprovalMode = "MAKER_CHECKER_PUBLISHER",
            DefaultPolicyCode = "CONTRACT",
            BodyTemplate = "<div class='p-4 font-sans space-y-3'><h2 class='text-lg font-bold text-center'>HỢP ĐỒNG GIAO DỊCH / CẤP TÍN DỤNG ({{Org.BranchName}})</h2><p><b>Khách hàng:</b> {{Customer.FullName}} — <b>CCCD:</b> {{Customer.CccdNumber}} (Cấp ngày: {{Customer.IssueDate}})</p><p><b>Địa chỉ:</b> {{Customer.PermanentAddress}} — <b>Đơn vị quản lý:</b> {{Org.Name}} ({{Org.Tier}})</p><p><b>Đối tác liên kết:</b> {{Partner.Name}}</p><table border='1' style='width:100%;border-collapse:collapse'><thead><tr><th>STT</th><th>Mã Tài sản</th><th>Tên Tài sản / Thiết bị</th><th>Giá trị / Trạng thái</th></tr></thead><tbody>{{#table:Assets}}<tr><td>{{row._index}}</td><td>{{row.code}}</td><td>{{row.name}}</td><td>{{row.value}}</td></tr>{{/table}}</tbody></table></div>"
        }
    };

    /// <summary>
    /// Evaluates document inspection checklist items, produces defects for failed criteria,
    /// and determines whether PUBLISH_LOCK is blocked by any CRITICAL defect.
    /// </summary>
    public static (bool PassedAllCritical, List<DocumentDefectRecord> Defects) EvaluateInspection(
        Guid tenantId,
        Guid documentAssetId,
        string checklistCode,
        IEnumerable<InspectionCriterionDef> criteria,
        IEnumerable<InspectionSubmissionItem> submissions,
        string reportedBy,
        string assignedOuOrGroup)
    {
        var subMap = submissions.ToDictionary(s => s.CriterionKey, s => s, StringComparer.OrdinalIgnoreCase);
        var defects = new List<DocumentDefectRecord>();

        foreach (var c in criteria)
        {
            if (subMap.TryGetValue(c.Key, out var sub) && sub.Passed)
                continue;
            if (!subMap.ContainsKey(c.Key) && !c.Required)
                continue;

            defects.Add(new DocumentDefectRecord
            {
                TenantId = tenantId,
                DefectCode = $"DEF-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
                DocumentAssetId = documentAssetId,
                ChecklistCode = checklistCode,
                CriterionKey = c.Key,
                Severity = c.Severity,
                Title = c.Label,
                Description = sub?.Note ?? "Chưa đạt tiêu chí kiểm tra",
                AssignedOuOrGroup = assignedOuOrGroup,
                Status = "OPEN",
                ReportedBy = reportedBy
            });
        }

        var blocked = defects.Any(d => string.Equals(d.Severity, "CRITICAL", StringComparison.OrdinalIgnoreCase));
        return (!blocked, defects);
    }

    /// <summary>
    /// Resolves 8-bit CRUDAPIE permissions for OU / Group / Role / User on a Document SubType.
    /// Automatically strips Update | Delete | Import when the document is approved & locked.
    /// </summary>
    public static CrudapPermission ResolveDocumentOuGroupCrudapie(
        IDictionary<string, string> policyMap,
        string? callerOu,
        IEnumerable<string>? callerGroups,
        string? callerRole,
        string? callerUserId,
        bool isApprovedLocked)
    {
        var effective = CrudapPermission.None;

        void UnionIfPresent(string key)
        {
            if (policyMap.TryGetValue(key, out var flags))
                effective |= ParseCrudapieFlags(flags);
        }

        if (!string.IsNullOrWhiteSpace(callerRole)) UnionIfPresent($"role:{callerRole.Trim().ToUpperInvariant()}");
        if (!string.IsNullOrWhiteSpace(callerOu)) UnionIfPresent($"ou:{callerOu.Trim().ToUpperInvariant()}");
        if (callerGroups != null)
        {
            foreach (var g in callerGroups.Where(x => !string.IsNullOrWhiteSpace(x)))
                UnionIfPresent($"group:{g.Trim().ToUpperInvariant()}");
        }
        if (!string.IsNullOrWhiteSpace(callerUserId)) UnionIfPresent($"user:{callerUserId.Trim()}");

        if (isApprovedLocked)
            effective &= ~(CrudapPermission.Update | CrudapPermission.Delete | CrudapPermission.Import);

        return effective;
    }

    public static CrudapPermission ParseCrudapieFlags(string? flags)
    {
        if (string.IsNullOrWhiteSpace(flags)) return CrudapPermission.None;
        var p = CrudapPermission.None;
        foreach (var ch in flags.Trim().ToUpperInvariant())
        {
            p |= ch switch
            {
                'C' => CrudapPermission.Create,
                'R' => CrudapPermission.Read,
                'U' => CrudapPermission.Update,
                'D' => CrudapPermission.Delete,
                'A' => CrudapPermission.Approve,
                'P' => CrudapPermission.Publish,
                'I' => CrudapPermission.Import,
                'E' => CrudapPermission.Export,
                _ => CrudapPermission.None
            };
        }
        return p;
    }

    public static string ToCrudapieFlagString(CrudapPermission p)
    {
        var sb = new StringBuilder();
        if (p.HasFlag(CrudapPermission.Create)) sb.Append('C');
        if (p.HasFlag(CrudapPermission.Read)) sb.Append('R');
        if (p.HasFlag(CrudapPermission.Update)) sb.Append('U');
        if (p.HasFlag(CrudapPermission.Delete)) sb.Append('D');
        if (p.HasFlag(CrudapPermission.Approve)) sb.Append('A');
        if (p.HasFlag(CrudapPermission.Publish)) sb.Append('P');
        if (p.HasFlag(CrudapPermission.Import)) sb.Append('I');
        if (p.HasFlag(CrudapPermission.Export)) sb.Append('E');
        return sb.ToString();
    }
}
