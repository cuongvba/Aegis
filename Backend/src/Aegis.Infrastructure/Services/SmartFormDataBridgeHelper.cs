using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Aegis.Domain.Entities;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace Aegis.Infrastructure.Services;

public sealed record ColumnMappingSuggestion(
    string SourceColumn,
    string CanonicalKey,
    string Pipes,
    string SourceDomain,
    bool IsKey);

public sealed record CsvProfileResult(
    string HeaderSignatureHash,
    List<string> Headers,
    List<ColumnMappingSuggestion> Suggestions,
    List<Dictionary<string, string>> SampleRows);

public static class SmartFormDataBridgeHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Resolves Unified 4-Source Context (OrganizationUnit + PartnerAgreement + Customer Asset + Staff/UserAccount)
    /// into canonical {{Entity.Field}} dictionary for SmartForm HTML5/DOCX/XLSX rendering.
    /// </summary>
    public static Dictionary<string, string> BuildFourSourceContext(
        OrganizationUnit? org,
        PartnerAgreement? partner,
        IsmsUnifiedAsset? customerAsset,
        UserAccount? maker,
        UserAccount? checker,
        UserAccount? relationshipManager = null)
    {
        var ctx = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (org != null)
        {
            ctx["Org.Code"] = org.Code;
            ctx["Org.Name"] = org.Name;
            ctx["Org.Address"] = org.Address ?? string.Empty;
            ctx["Org.Email"] = org.Email ?? string.Empty;
            ctx["Org.Phone"] = org.PhoneNumber ?? string.Empty;
            ctx["Org.HierarchyPath"] = org.HierarchyPath;
        }

        if (partner != null)
        {
            ctx["Partner.Code"] = partner.AgreementCode;
            ctx["Partner.Name"] = partner.PartnerName;
            ctx["Partner.TenantCode"] = partner.PartnerTenantCode;
            ctx["Partner.Scope"] = partner.SharedCustomerScope;
            ctx["Partner.SlaHours"] = partner.CrossOrgSlaHours.ToString();
        }

        if (customerAsset != null)
        {
            ctx["Customer.AssetCode"] = customerAsset.AssetCode;
            ctx["Customer.FullName"] = customerAsset.Name;
            ctx["Customer.Address"] = customerAsset.Location;
            if (!string.IsNullOrWhiteSpace(customerAsset.AttributesJson))
            {
                try
                {
                    using var doc = JsonDocument.Parse(customerAsset.AttributesJson);
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        var key = char.ToUpperInvariant(prop.Name[0]) + prop.Name[1..];
                        ctx[$"Customer.{key}"] = prop.Value.ToString();
                    }
                }
                catch { /* ignore malformed legacy json */ }
            }
        }

        if (maker != null)
        {
            ctx["Staff.MakerName"] = maker.FullName;
            ctx["Staff.MakerEmail"] = maker.Email;
            ctx["Staff.MakerRole"] = maker.Role;
        }
        if (checker != null)
        {
            ctx["Staff.CheckerName"] = checker.FullName;
            ctx["Staff.CheckerEmail"] = checker.Email;
        }
        if (relationshipManager != null)
        {
            ctx["Staff.RmName"] = relationshipManager.FullName;
            ctx["Staff.RmEmail"] = relationshipManager.Email;
        }

        return ctx;
    }

    /// <summary>
    /// Profiles CSV content, computes HeaderSignatureHash, and auto-suggests mappings against VariableAliasCatalog.
    /// </summary>
    public static CsvProfileResult ProfileCsvContent(string csvContent, IEnumerable<VariableAliasMapping>? aliasCatalog = null)
    {
        var lines = (csvContent ?? string.Empty)
            .Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length == 0)
            return new CsvProfileResult(string.Empty, new(), new(), new());

        var headers = SplitCsvLine(lines[0]);
        var sigHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|", headers)))).ToLowerInvariant();

        var aliases = (aliasCatalog ?? SmartFormHtml5Transpiler.GetDefaultAliasCatalog(Guid.Empty))
            .Where(a => a.IsActive)
            .ToList();

        var suggestions = new List<ColumnMappingSuggestion>();
        foreach (var h in headers)
        {
            var match = aliases.FirstOrDefault(a => string.Equals(a.AliasName, h, StringComparison.OrdinalIgnoreCase))
                        ?? aliases.FirstOrDefault(a => string.Equals(a.CanonicalKey, h, StringComparison.OrdinalIgnoreCase));
            var canonical = match?.CanonicalKey ?? h;
            var pipes = match?.DefaultPipes ?? string.Empty;
            var domain = match?.SourceDomain ?? "TABLE";
            var isKey = canonical.EndsWith("CccdNumber", StringComparison.OrdinalIgnoreCase)
                        || canonical.EndsWith("Code", StringComparison.OrdinalIgnoreCase);
            suggestions.Add(new ColumnMappingSuggestion(h, canonical, pipes, domain, isKey));
        }

        var rows = new List<Dictionary<string, string>>();
        for (int i = 1; i < lines.Length; i++)
        {
            var cols = SplitCsvLine(lines[i]);
            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int c = 0; c < headers.Count; c++)
                row[headers[c]] = c < cols.Count ? cols[c] : string.Empty;
            rows.Add(row);
        }

        return new CsvProfileResult(sigHash, headers, suggestions, rows);
    }

    /// <summary>
    /// Maps ingested CSV/XLSX rows into both IsmsUnifiedAsset records (reusable Master Data)
    /// and canonical DynamicTable rows.
    /// </summary>
    public static (List<IsmsUnifiedAsset> Assets, List<Dictionary<string, string>> TableRows) MaterializeMappedData(
        Guid tenantId,
        string targetSubType,
        string orgTier,
        IReadOnlyList<ColumnMappingSuggestion> mappings,
        IReadOnlyList<Dictionary<string, string>> rawRows)
    {
        var assets = new List<IsmsUnifiedAsset>();
        var tableRows = new List<Dictionary<string, string>>();

        foreach (var raw in rawRows)
        {
            var canonicalRow = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var map in mappings)
            {
                if (raw.TryGetValue(map.SourceColumn, out var val))
                    canonicalRow[map.CanonicalKey] = val;
            }
            tableRows.Add(canonicalRow);

            var keyCol = mappings.FirstOrDefault(m => m.IsKey)?.CanonicalKey;
            var nameCol = mappings.FirstOrDefault(m => m.CanonicalKey.Contains("Name", StringComparison.OrdinalIgnoreCase))?.CanonicalKey;
            if (!string.IsNullOrWhiteSpace(keyCol) && canonicalRow.TryGetValue(keyCol, out var keyVal) && !string.IsNullOrWhiteSpace(keyVal))
            {
                var displayName = !string.IsNullOrWhiteSpace(nameCol) && canonicalRow.TryGetValue(nameCol, out var nv) ? nv : keyVal;
                var seal = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{tenantId:N}|{targetSubType}|{keyVal}"))).ToLowerInvariant();
                assets.Add(new IsmsUnifiedAsset
                {
                    TenantId = tenantId,
                    OrgTier = orgTier.ToUpperInvariant(),
                    AssetCode = $"{targetSubType[..Math.Min(4, targetSubType.Length)].ToUpperInvariant()}-{keyVal}",
                    AssetType = "INFORMATION",
                    SubType = targetSubType.ToUpperInvariant(),
                    MaterializedPath = $"/{orgTier.ToUpperInvariant()}/{targetSubType.ToUpperInvariant()}/{keyVal}",
                    Name = displayName,
                    Classification = "RESTRICTED",
                    Status = "ACTIVE",
                    OwnerUnit = orgTier.ToUpperInvariant(),
                    Custodian = "DataBridge Ingestion",
                    AttributesJson = JsonSerializer.Serialize(canonicalRow, JsonOpts),
                    AuditSeal = seal,
                    UpdatedAt = DateTimeOffset.UtcNow
                });
            }
        }

        return (assets, tableRows);
    }

    /// <summary>
    /// 4-Branch OCP Taxonomy covering External Customers, Partners, Internal Ops Forms, and HR/Party Profiles.
    /// </summary>
    public static IReadOnlyList<DocumentTaxonomyNode> GetMultiBranchTaxonomyNodes(Guid tenantId) => new List<DocumentTaxonomyNode>
    {
        // Branch 1: External Customer & Service
        new() { TenantId = tenantId, NodeCode = "EXT_CUSTOMER", DisplayName = "1. Khách hàng & Dịch vụ Ngoài", ParentNodeCode = "", AllowedChildCodesJson = "[\"CUSTOMER_PROFILE\",\"CONTRACT\"]", DefaultPolicyCode = "CUSTOMER_PROFILE", DisplayOrder = 10 },
        // Branch 2: Partner & Vendor Co-Service
        new() { TenantId = tenantId, NodeCode = "PARTNER_VENDOR", DisplayName = "2. Đối tác & Hợp đồng Hợp tác", ParentNodeCode = "", AllowedChildCodesJson = "[\"PARTNER_CONTRACT\",\"CO_SERVICE_APPENDIX\"]", DefaultPolicyCode = "CONTRACT", DisplayOrder = 20 },
        // Branch 3: Internal Operations (Proposals, Requests, Decisions)
        new() { TenantId = tenantId, NodeCode = "INTERNAL_OPS", DisplayName = "3. Tài liệu Nội bộ (Tờ trình, Phiếu yêu cầu)", ParentNodeCode = "", AllowedChildCodesJson = "[\"PROPOSAL_FORM\",\"REQUEST_FORM\",\"DECISION\"]", DefaultPolicyCode = "INTERNAL_OPS", DisplayOrder = 30 },
        // Branch 4: HR & Party Member Profiles
        new() { TenantId = tenantId, NodeCode = "HR_PARTY_MEMBER", DisplayName = "4. Hồ sơ Nhân sự & Đảng viên", ParentNodeCode = "", AllowedChildCodesJson = "[\"EMPLOYEE_PROFILE\",\"PARTY_MEMBER_PROFILE\"]", DefaultPolicyCode = "HR_RESTRICTED", DisplayOrder = 40 },
    };

    /// <summary>
    /// Executes Document Lifecycle transitions including Approved Lock, Archival, and Sealed Destruction/Disposal.
    /// </summary>
    public static (bool Allowed, string NewStatus, string AuditSeal, string Note) ApplyLifecycleTransition(
        IsmsUnifiedAsset docAsset,
        string action,
        string actor,
        string? reason = null)
    {
        var act = (action ?? string.Empty).Trim().ToUpperInvariant();
        var nextStatus = act switch
        {
            "SUBMIT_REVIEW" => "IN_REVIEW",
            "APPROVE_LOCK" => "APPROVED_LOCKED",
            "ARCHIVE" => "ARCHIVED",
            "REQUEST_DISPOSAL" => "DISPOSAL_REQUESTED",
            "DESTROY_SEALED" => "DESTROYED_SEALED",
            _ => docAsset.Status
        };

        if (act == "DESTROY_SEALED" && docAsset.Status != "DISPOSAL_REQUESTED" && docAsset.Status != "ARCHIVED")
            return (false, docAsset.Status, docAsset.AuditSeal, "Document must be ARCHIVED or DISPOSAL_REQUESTED before sealed destruction.");

        docAsset.Status = nextStatus;
        docAsset.UpdatedAt = DateTimeOffset.UtcNow;
        var sealPayload = $"{docAsset.Id:N}|{docAsset.AssetCode}|{nextStatus}|{actor}|{DateTime.UtcNow:O}|{reason}";
        docAsset.AuditSeal = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sealPayload))).ToLowerInvariant();
        docAsset.ControlNote = $"Lifecycle={nextStatus} by {actor}" + (string.IsNullOrWhiteSpace(reason) ? "" : $" | {reason}");

        return (true, nextStatus, docAsset.AuditSeal, docAsset.ControlNote);
    }

    private static List<string> SplitCsvLine(string line) =>
        line.Split(',').Select(s => s.Trim().Trim('"')).ToList();

    /// <summary>
    /// Reads an uploaded .xlsx or .csv stream into a standardized CsvProfileResult via NPOI XSSFWorkbook.
    /// </summary>
    public static CsvProfileResult ProfileUploadedFile(
        Stream fileStream,
        string fileName,
        IEnumerable<VariableAliasMapping>? aliasCatalog = null)
    {
        if (fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            using var wb = new XSSFWorkbook(fileStream);
            var sheet = wb.GetSheetAt(0);
            if (sheet == null || sheet.PhysicalNumberOfRows == 0)
                return new CsvProfileResult(string.Empty, new(), new(), new());

            var headerRow = sheet.GetRow(0);
            var headers = new List<string>();
            for (int c = 0; c < headerRow.LastCellNum; c++)
                headers.Add(headerRow.GetCell(c)?.ToString()?.Trim() ?? $"Col{c + 1}");

            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", headers));
            for (int r = 1; r <= sheet.LastRowNum; r++)
            {
                var row = sheet.GetRow(r);
                if (row == null) continue;
                var vals = new List<string>();
                for (int c = 0; c < headers.Count; c++)
                    vals.Add((row.GetCell(c)?.ToString() ?? string.Empty).Replace(",", " "));
                sb.AppendLine(string.Join(",", vals));
            }
            return ProfileCsvContent(sb.ToString(), aliasCatalog);
        }

        using var reader = new StreamReader(fileStream, Encoding.UTF8, leaveOpen: true);
        return ProfileCsvContent(reader.ReadToEnd(), aliasCatalog);
    }

    public static IsmsUnifiedAsset BuildDatasetSnapshotAsset(
        Guid tenantId,
        string profileCode,
        string orgTier,
        IReadOnlyList<Dictionary<string, string>> tableRows)
    {
        var json = JsonSerializer.Serialize(tableRows, JsonOpts);
        var seal = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{tenantId:N}|{profileCode}|{json}"))).ToLowerInvariant();
        return new IsmsUnifiedAsset
        {
            TenantId = tenantId,
            OrgTier = orgTier.ToUpperInvariant(),
            AssetCode = $"DATA-{profileCode.ToUpperInvariant()}-{DateTime.UtcNow:yyyyMMddHHmm}",
            AssetType = "INFORMATION",
            SubType = "DATASET_SNAPSHOT",
            MaterializedPath = $"/{orgTier.ToUpperInvariant()}/DATASET/{profileCode.ToUpperInvariant()}",
            Name = $"Dataset Snapshot: {profileCode} ({tableRows.Count} rows)",
            Classification = "INTERNAL",
            Status = "ACTIVE",
            OwnerUnit = orgTier.ToUpperInvariant(),
            Custodian = "DataBridge Ingestion",
            AttributesJson = json,
            AuditSeal = seal,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }
}
