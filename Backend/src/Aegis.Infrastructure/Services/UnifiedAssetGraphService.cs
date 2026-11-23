using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Aegis.Domain.Entities;
using Aegis.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Aegis.Infrastructure.Services
{
    public record SchemaFieldDto(
        string FieldKey,
        string Label,
        string DataType,
        List<string> Options,
        string ExcelHeader,
        bool ShowInTable,
        int DisplayOrder,
        bool IsCustom);

    public record LinkedDispatchRefDto(
        string Id,
        string DispatchNumber,
        string Title,
        string Status,
        string Urgency,
        string DueDate);

    public record LinkedVaultRefDto(
        string Id,
        string AppCode,
        string AppName,
        string Username,
        string Environment,
        int RotationDays,
        bool Has2Fa);

    public record RelatedAssetRefDto(
        Guid Id,
        string AssetCode,
        string Name,
        string AssetType,
        string SubType,
        string RelationType,
        string Classification);

    public class UnifiedAssetGraphService
    {
        private readonly AegisDbContext _db;
        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
        private static volatile bool _tablesEnsured;

        public UnifiedAssetGraphService(AegisDbContext db) => _db = db;

        public async Task EnsureTablesAsync(CancellationToken ct = default)
        {
            if (_tablesEnsured || !_db.Database.IsNpgsql()) return;
            const string sql = @"
                CREATE TABLE IF NOT EXISTS ""IsmsAssets"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""OrgTier"" text NOT NULL DEFAULT 'ORG',
                    ""AssetCode"" text NOT NULL,
                    ""AssetType"" text NOT NULL DEFAULT 'INFORMATION',
                    ""SubType"" text NOT NULL DEFAULT 'DATA_RECORD',
                    ""ParentSystemId"" uuid NULL,
                    ""MaterializedPath"" text NOT NULL DEFAULT '/',
                    ""Name"" text NOT NULL,
                    ""Classification"" text NOT NULL DEFAULT 'INTERNAL',
                    ""Status"" text NOT NULL DEFAULT 'ACTIVE',
                    ""OwnerUnit"" text NOT NULL DEFAULT '',
                    ""Custodian"" text NOT NULL DEFAULT '',
                    ""Location"" text NOT NULL DEFAULT '',
                    ""AcquiredDate"" text NOT NULL DEFAULT '',
                    ""ControlNote"" text NOT NULL DEFAULT '',
                    ""AttributesJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""LifecycleHistoryJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""AuditSeal"" text NOT NULL DEFAULT '',
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE INDEX IF NOT EXISTS ""IX_IsmsAssets_Tenant_Type"" ON ""IsmsAssets"" (""TenantId"", ""AssetType"", ""SubType"");
                CREATE INDEX IF NOT EXISTS ""IX_IsmsAssets_Tenant_Code"" ON ""IsmsAssets"" (""TenantId"", ""AssetCode"");
                CREATE INDEX IF NOT EXISTS ""IX_IsmsAssets_Attrs_GIN"" ON ""IsmsAssets"" USING gin (""AttributesJson"");

                CREATE TABLE IF NOT EXISTS ""IsmsAssetRelations"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""SourceAssetId"" uuid NOT NULL,
                    ""TargetAssetId"" uuid NULL,
                    ""RelationType"" text NOT NULL DEFAULT 'GOVERNED_BY',
                    ""ExternalTargetId"" text NOT NULL DEFAULT '',
                    ""ExternalTargetLabel"" text NOT NULL DEFAULT '',
                    ""Note"" text NOT NULL DEFAULT '',
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE INDEX IF NOT EXISTS ""IX_IsmsAssetRelations_Source"" ON ""IsmsAssetRelations"" (""TenantId"", ""SourceAssetId"");

                CREATE TABLE IF NOT EXISTS ""AssetAttributeSchemas"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""SubType"" text NOT NULL,
                    ""FieldKey"" text NOT NULL,
                    ""Label"" text NOT NULL,
                    ""DataType"" text NOT NULL DEFAULT 'text',
                    ""OptionsJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""ExcelHeader"" text NOT NULL DEFAULT '',
                    ""ShowInTable"" boolean NOT NULL DEFAULT false,
                    ""DisplayOrder"" integer NOT NULL DEFAULT 0
                );
                CREATE INDEX IF NOT EXISTS ""IX_AssetAttributeSchemas_Tenant_SubType"" ON ""AssetAttributeSchemas"" (""TenantId"", ""SubType"");";
            await _db.Database.ExecuteSqlRawAsync(sql, ct);
            _tablesEnsured = true;
        }

        public static List<SchemaFieldDto> GetBuiltInSchemaFields(string subType) => subType.ToUpperInvariant() switch
        {
            "INFO_SYSTEM" => new()
            {
                new("securityLevel", "Cấp độ ATTT (NĐ 85)", "select", new() { "1", "2", "3", "4", "5" }, "Cấp độ", true, 1, false),
                new("classificationBasis", "Căn cứ phân loại", "text", new(), "Căn cứ phân loại", false, 2, false),
                new("rtoHours", "RTO mục tiêu (Giờ)", "number", new(), "RTO", false, 3, false),
                new("rpoMinutes", "RPO mục tiêu (Phút)", "number", new(), "RPO", false, 4, false)
            },
            "INTERNAL_SW" or "APP_CATALOG" => new()
            {
                new("version", "Phiên bản", "text", new(), "Phiên bản", true, 1, false),
                new("licenseInfo", "Thông tin bản quyền", "text", new(), "Thông tin về bản quyền", false, 2, false),
                new("uri", "Địa chỉ truy cập (URI)", "url", new(), "uri", true, 3, false),
                new("executablePath", "Đường dẫn thực thi (EXE)", "text", new(), "appnm", false, 4, false),
                new("deployYear", "Năm triển khai", "number", new(), "Năm Triển khai", false, 5, false),
                new("governanceDocRef", "Căn cứ / Quy trình quản trị", "text", new(), "Căn cứ triển khai", false, 6, false),
                new("rotationDays", "Chu kỳ đổi mật khẩu (Ngày)", "number", new(), "Chu kỳ xoay", false, 7, false)
            },
            "WORKSTATION_PC" => new()
            {
                new("ipAddress", "IP máy đang sử dụng", "text", new(), "IP máy đang sử dụng", true, 1, false),
                new("domainName", "Tên máy Domain", "text", new(), "Tên máy domain", true, 2, false),
                new("osVersion", "Hệ điều hành Windows", "select", new() { "Windows 11", "Windows 10", "Windows Server 2019", "Linux" }, "Hệ điều hành Windows đang sử dụng", true, 3, false),
                new("antivirusVersion", "Kaspersky Version", "text", new(), "Đã cài đặt Kaspersky/ Version", false, 4, false),
                new("adUser", "User Mail AD", "text", new(), "User Mail AD sử dụng đăng nhập máy", false, 5, false),
                new("needsWin11Upgrade", "Cần nâng cấp Windows 11", "boolean", new(), "Upgrade 11", true, 6, false),
                new("yearsUsed", "Số năm sử dụng", "number", new(), "Số năm sử dụng", false, 7, false)
            },
            "SERVER_NET" => new()
            {
                new("inServerRoom", "Đặt trong Phòng Máy chủ (PMC)", "boolean", new(), "Vị trí lắp đặt", true, 1, false),
                new("monitoringProfile", "Chế độ Giám sát Hàng ngày", "select", new() { "NONE", "PMC_02", "PMC_02_AND_AD_06" }, "Giám sát PMC/AD", true, 2, false),
                new("warrantyStatus", "Tình trạng bảo hành/bảo trì", "text", new(), "Tình trạng bảo hành/bảo trì", true, 3, false),
                new("ipAddress", "Địa chỉ IP quản trị", "text", new(), "IP", false, 4, false),
                new("osVersion", "Hệ điều hành / Firmware", "text", new(), "Ghi chú", false, 5, false)
            },
            "DATA_RECORD" => new()
            {
                new("infoCategory", "Phân loại thông tin", "select", new() { "Thông tin công khai", "Thông tin nội bộ", "Thông tin cá nhân", "Thông tin bí mật" }, "Phân loại thông tin (*)", true, 1, false),
                new("storageDevice", "Nơi lưu trữ (Tên thiết bị)", "text", new(), "Nơi lưu trữ (tên thiết bị)", true, 2, false),
                new("authorizedAudience", "Đối tượng được truy cập", "text", new(), "Đối tượng được truy cập", false, 3, false),
                new("containsPii", "Chứa dữ liệu cá nhân (PII)", "boolean", new(), "PII", false, 4, false)
            },
            "LEGAL_DOC" => new()
            {
                new("docType", "Phân loại văn bản", "select", new() { "Luật", "Nghị định", "Thông tư", "Quy chế", "Quy trình" }, "Phân loại", true, 1, false),
                new("hierarchyTier", "Cấp thẩm quyền", "select", new() { "GLOBAL", "NATIONAL", "SECTOR", "ORG", "AREA", "BR_L1", "BR_L2", "TRAN_OFFICE" }, "Cấp ban hành", true, 2, false),
                new("issuer", "Cơ quan ban hành", "text", new(), "Cơ quan ban hành", true, 3, false),
                new("electronicDocUrl", "Đường dẫn văn bản điện tử", "url", new(), "URL", false, 4, false),
                new("replacesDocNumber", "Thay thế văn bản số", "text", new(), "Thay thế", false, 5, false)
            },
            _ => new()
        };

        public async Task<List<SchemaFieldDto>> GetMergedSchemasAsync(Guid tenantId, string subType, CancellationToken ct)
        {
            await EnsureTablesAsync(ct);
            var builtIn = GetBuiltInSchemaFields(subType);
            var customRows = await _db.AssetAttributeSchemas
                .AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.SubType == subType)
                .OrderBy(s => s.DisplayOrder)
                .ToListAsync(ct);

            var map = builtIn.ToDictionary(x => x.FieldKey, StringComparer.OrdinalIgnoreCase);
            foreach (var c in customRows)
            {
                List<string> opts = new();
                try { opts = JsonSerializer.Deserialize<List<string>>(c.OptionsJson, JsonOpts) ?? new(); } catch { }
                map[c.FieldKey] = new SchemaFieldDto(c.FieldKey, c.Label, c.DataType, opts, c.ExcelHeader, c.ShowInTable, c.DisplayOrder, true);
            }
            return map.Values.OrderBy(v => v.DisplayOrder).ToList();
        }

        public async Task<(int SyncedAssets, int BuiltRelations)> SyncUnifiedGraphAsync(Guid tenantId, CancellationToken ct)
        {
            await EnsureTablesAsync(ct);
            var presetRows = await _db.TenantCoordinatePresets
                .AsNoTracking()
                .Where(p => p.TenantId == tenantId && (
                    p.CoordinateType == "AEGIS_ISMS_ASSET" ||
                    p.CoordinateType == "AEGIS_ISMS_LEGAL_DOC" ||
                    p.CoordinateType == "AEGIS_APP_CATALOG" ||
                    p.CoordinateType == "AEGIS_APP_CREDENTIAL" ||
                    p.CoordinateType == "AEGIS_OFFICIAL_DISPATCH"))
                .ToListAsync(ct);

            var existingAssets = await _db.IsmsAssets
                .Where(a => a.TenantId == tenantId)
                .ToDictionaryAsync(a => a.AssetCode, StringComparer.OrdinalIgnoreCase, ct);

            int synced = 0;
            void UpsertUnified(string code, string assetType, string subType, string name, string classification,
                string status, string ownerUnit, string custodian, string location, string acquiredDate,
                string note, string orgTier, Dictionary<string, object?> attrs)
            {
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) return;
                if (!existingAssets.TryGetValue(code, out var entity))
                {
                    entity = new IsmsUnifiedAsset { Id = Guid.NewGuid(), TenantId = tenantId, AssetCode = code, CreatedAt = DateTimeOffset.UtcNow };
                    _db.IsmsAssets.Add(entity);
                    existingAssets[code] = entity;
                }
                entity.OrgTier = orgTier;
                entity.AssetType = assetType;
                entity.SubType = subType;
                entity.Name = name;
                entity.Classification = classification;
                entity.Status = status;
                entity.OwnerUnit = ownerUnit;
                entity.Custodian = custodian;
                entity.Location = location;
                entity.AcquiredDate = acquiredDate;
                entity.ControlNote = note;
                entity.AttributesJson = JsonSerializer.Serialize(attrs);
                entity.UpdatedAt = DateTimeOffset.UtcNow;
                synced++;
            }

            // 1. Sync AEGIS_ISMS_ASSET
            foreach (var r in presetRows.Where(x => x.CoordinateType == "AEGIS_ISMS_ASSET"))
            {
                try
                {
                    using var doc = JsonDocument.Parse(r.SynonymsJson);
                    var el = doc.RootElement;
                    string cat = el.TryGetProperty("category", out var cProp) ? cProp.GetString() ?? "DATA" : "DATA";
                    string idStr = el.TryGetProperty("id", out var idProp) ? idProp.GetString() ?? r.PresetCode : r.PresetCode;
                    string code = el.TryGetProperty("assetCode", out var acProp) && !string.IsNullOrWhiteSpace(acProp.GetString())
                        ? acProp.GetString()! : idStr;
                    string name = el.TryGetProperty("name", out var nProp) ? nProp.GetString() ?? r.PresetLabel : r.PresetLabel;
                    string cls = el.TryGetProperty("classification", out var clProp) ? clProp.GetString() ?? "INTERNAL" : "INTERNAL";
                    string loc = el.TryGetProperty("location", out var lProp) ? lProp.GetString() ?? "" : "";
                    string owner = el.TryGetProperty("owner", out var oProp) ? oProp.GetString() ?? "" : "";
                    string sysName = el.TryGetProperty("systemName", out var sProp) ? sProp.GetString() ?? "" : "";
                    string warranty = el.TryGetProperty("warrantyStatus", out var wProp) ? wProp.GetString() ?? "" : "";
                    string note = el.TryGetProperty("controlNote", out var cnProp) ? cnProp.GetString() ?? "" : "";

                    string assetType = cat == "DATA" ? "INFORMATION" : cat;
                    string subType = cat switch
                    {
                        "SYSTEM" => "INFO_SYSTEM",
                        "SOFTWARE" => "INTERNAL_SW",
                        "PHYSICAL" => idStr.StartsWith("ast-pc-", StringComparison.OrdinalIgnoreCase) ? "WORKSTATION_PC" : "SERVER_NET",
                        _ => "DATA_RECORD"
                    };
                    string status = warranty.Contains("Hết bảo hành", StringComparison.OrdinalIgnoreCase) || warranty.Contains("Cần nâng cấp", StringComparison.OrdinalIgnoreCase)
                        ? "EOL_RISK" : "ACTIVE";
                    var attrs = new Dictionary<string, object?>
                    {
                        ["systemName"] = sysName,
                        ["warrantyStatus"] = warranty,
                        ["legacyId"] = idStr
                    };
                    UpsertUnified(code, assetType, subType, name, cls, status, owner, owner, loc, "", note, "ORG", attrs);
                }
                catch { }
            }

            // 2. Sync AEGIS_ISMS_LEGAL_DOC -> INFORMATION / LEGAL_DOC
            foreach (var r in presetRows.Where(x => x.CoordinateType == "AEGIS_ISMS_LEGAL_DOC"))
            {
                try
                {
                    var d = JsonSerializer.Deserialize<ParsedLegalDocItem>(r.SynonymsJson, JsonOpts);
                    if (d == null) continue;
                    var attrs = new Dictionary<string, object?>
                    {
                        ["docType"] = d.Category,
                        ["hierarchyTier"] = d.HierarchyTier,
                        ["issuer"] = d.Issuer,
                        ["systemScope"] = d.SystemScope,
                        ["electronicDocUrl"] = d.ElectronicDocUrl,
                        ["linkedDispatchId"] = d.LinkedDispatchId,
                        ["legacyId"] = d.Id
                    };
                    UpsertUnified(d.DocNumber, "INFORMATION", "LEGAL_DOC", d.Title, d.HierarchyTier,
                        d.IsApprovedLocked ? "APPROVED_LOCKED" : "ACTIVE", d.Issuer, d.SystemScope,
                        d.ElectronicDocUrl, d.IssuedDate, d.Summary, d.HierarchyTier, attrs);
                }
                catch { }
            }

            // 3. Sync AEGIS_APP_CATALOG -> SOFTWARE / APP_CATALOG
            foreach (var r in presetRows.Where(x => x.CoordinateType == "AEGIS_APP_CATALOG"))
            {
                try
                {
                    using var doc = JsonDocument.Parse(r.SynonymsJson);
                    var el = doc.RootElement;
                    string code = el.TryGetProperty("code", out var cp) ? cp.GetString() ?? r.PresetCode : r.PresetCode;
                    string name = el.TryGetProperty("name", out var np) ? np.GetString() ?? r.PresetLabel : r.PresetLabel;
                    string uri = el.TryGetProperty("uri", out var up) ? up.GetString() ?? "" : "";
                    string exe = el.TryGetProperty("executablePath", out var ep) ? ep.GetString() ?? "" : "";
                    string gov = el.TryGetProperty("governanceDocRef", out var gp) ? gp.GetString() ?? "" : "";
                    string year = el.TryGetProperty("deployYear", out var yp) ? yp.GetString() ?? "" : "";
                    string policy = el.TryGetProperty("governancePolicy", out var pp) ? pp.GetString() ?? "" : "";

                    var attrs = new Dictionary<string, object?>
                    {
                        ["uri"] = uri,
                        ["executablePath"] = exe,
                        ["deployYear"] = year,
                        ["governanceDocRef"] = gov,
                        ["appCode"] = code
                    };
                    UpsertUnified($"APP-{code}", "SOFTWARE", "APP_CATALOG", name, "INTERNAL", "ACTIVE",
                        "Phòng CNTT", "Quản trị Ứng dụng", !string.IsNullOrWhiteSpace(uri) ? uri : exe,
                        year, policy, "ORG", attrs);
                }
                catch { }
            }

            await _db.SaveChangesAsync(ct);

            // 4. Rebuild ParentSystemId + Knowledge Graph Relations (GOVERNED_BY, LINKED_DISPATCH, LINKED_APP_VAULT)
            var oldRels = await _db.IsmsAssetRelations.Where(x => x.TenantId == tenantId).ToListAsync(ct);
            if (oldRels.Count > 0) _db.IsmsAssetRelations.RemoveRange(oldRels);

            var systems = existingAssets.Values.Where(a => a.AssetType == "SYSTEM").ToList();
            var legalAssets = existingAssets.Values.Where(a => a.SubType == "LEGAL_DOC").ToList();
            var dispatches = ParseDispatches(presetRows.Where(x => x.CoordinateType == "AEGIS_OFFICIAL_DISPATCH"));
            var vaultEntries = ParseVaultEntries(presetRows.Where(x => x.CoordinateType == "AEGIS_APP_CREDENTIAL"));

            int relCount = 0;
            foreach (var asset in existingAssets.Values)
            {
                string sysHint = ExtractJsonStr(asset.AttributesJson, "systemName");
                if (string.IsNullOrWhiteSpace(sysHint)) sysHint = ExtractJsonStr(asset.AttributesJson, "systemScope");

                if (asset.AssetType != "SYSTEM" && !string.IsNullOrWhiteSpace(sysHint))
                {
                    var parent = systems.FirstOrDefault(s =>
                        s.Name.Contains(sysHint, StringComparison.OrdinalIgnoreCase) ||
                        sysHint.Contains(s.Name, StringComparison.OrdinalIgnoreCase));
                    if (parent != null)
                    {
                        asset.ParentSystemId = parent.Id;
                        asset.MaterializedPath = $"/{parent.AssetCode}/{asset.AssetCode}";
                    }
                }
                else if (asset.AssetType == "SYSTEM")
                {
                    asset.MaterializedPath = $"/{asset.AssetCode}";
                }

                // Link LEGAL_DOC -> /dispatches
                if (asset.SubType == "LEGAL_DOC")
                {
                    string linkedDispId = ExtractJsonStr(asset.AttributesJson, "linkedDispatchId");
                    var matchedDisp = dispatches.FirstOrDefault(dp =>
                        (!string.IsNullOrWhiteSpace(linkedDispId) && dp.Id == linkedDispId) ||
                        (!string.IsNullOrWhiteSpace(dp.DispatchNumber) && dp.DispatchNumber.Equals(asset.AssetCode, StringComparison.OrdinalIgnoreCase)));
                    if (matchedDisp != null)
                    {
                        _db.IsmsAssetRelations.Add(new IsmsAssetRelation
                        {
                            Id = Guid.NewGuid(),
                            TenantId = tenantId,
                            SourceAssetId = asset.Id,
                            RelationType = "LINKED_DISPATCH",
                            ExternalTargetId = matchedDisp.Id,
                            ExternalTargetLabel = $"[{matchedDisp.DispatchNumber}] {matchedDisp.Title}",
                            Note = $"Trạng thái công văn: {matchedDisp.Status}"
                        });
                        relCount++;
                    }
                }

                // Link SOFTWARE / SYSTEM -> /app-vault + LEGAL_DOC
                if (asset.AssetType is "SOFTWARE" or "SYSTEM")
                {
                    string appCode = ExtractJsonStr(asset.AttributesJson, "appCode");
                    if (string.IsNullOrWhiteSpace(appCode)) appCode = asset.AssetCode.Replace("APP-", "", StringComparison.OrdinalIgnoreCase);

                    foreach (var v in vaultEntries.Where(ve =>
                        ve.AppCode.Equals(appCode, StringComparison.OrdinalIgnoreCase) ||
                        asset.Name.Contains(ve.AppCode, StringComparison.OrdinalIgnoreCase)))
                    {
                        _db.IsmsAssetRelations.Add(new IsmsAssetRelation
                        {
                            Id = Guid.NewGuid(),
                            TenantId = tenantId,
                            SourceAssetId = asset.Id,
                            RelationType = "LINKED_APP_VAULT",
                            ExternalTargetId = v.Id,
                            ExternalTargetLabel = $"{v.AppCode} ({v.Username} • {v.Environment})",
                            Note = $"Xoay mật khẩu {v.RotationDays} ngày"
                        });
                        relCount++;
                    }

                    foreach (var ld in legalAssets.Where(l =>
                        asset.Name.Contains(l.Custodian, StringComparison.OrdinalIgnoreCase) ||
                        (!string.IsNullOrWhiteSpace(l.Custodian) && l.Custodian.Contains(appCode, StringComparison.OrdinalIgnoreCase))).Take(5))
                    {
                        _db.IsmsAssetRelations.Add(new IsmsAssetRelation
                        {
                            Id = Guid.NewGuid(),
                            TenantId = tenantId,
                            SourceAssetId = asset.Id,
                            TargetAssetId = ld.Id,
                            RelationType = "GOVERNED_BY",
                            ExternalTargetLabel = $"{ld.AssetCode} — {ld.Name}"
                        });
                        relCount++;
                    }
                }
            }

            await _db.SaveChangesAsync(ct);
            return (synced, relCount);
        }

        public async Task<object?> GetAssetGraphDetailAsync(Guid tenantId, string idOrCode, CancellationToken ct)
        {
            await EnsureTablesAsync(ct);
            IsmsUnifiedAsset? asset = Guid.TryParse(idOrCode, out var gid)
                ? await _db.IsmsAssets.AsNoTracking().FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == gid, ct)
                : await _db.IsmsAssets.AsNoTracking().FirstOrDefaultAsync(a => a.TenantId == tenantId && a.AssetCode == idOrCode, ct);

            if (asset == null && !Guid.TryParse(idOrCode, out _))
            {
                var candidates = await _db.IsmsAssets.AsNoTracking().Where(a => a.TenantId == tenantId).ToListAsync(ct);
                asset = candidates.FirstOrDefault(a => a.AttributesJson.Contains($"\"{idOrCode}\"", StringComparison.OrdinalIgnoreCase));
            }

            if (asset == null) return null;

            var schemas = await GetMergedSchemasAsync(tenantId, asset.SubType, ct);
            var rels = await _db.IsmsAssetRelations
                .AsNoTracking()
                .Where(r => r.TenantId == tenantId && (r.SourceAssetId == asset.Id || r.TargetAssetId == asset.Id))
                .ToListAsync(ct);

            var presetRows = await _db.TenantCoordinatePresets
                .AsNoTracking()
                .Where(p => p.TenantId == tenantId && (p.CoordinateType == "AEGIS_OFFICIAL_DISPATCH" || p.CoordinateType == "AEGIS_APP_CREDENTIAL"))
                .ToListAsync(ct);
            var dispatches = ParseDispatches(presetRows.Where(x => x.CoordinateType == "AEGIS_OFFICIAL_DISPATCH"));
            var vaults = ParseVaultEntries(presetRows.Where(x => x.CoordinateType == "AEGIS_APP_CREDENTIAL"));

            var linkedDispatches = rels
                .Where(r => r.RelationType == "LINKED_DISPATCH")
                .Select(r => dispatches.FirstOrDefault(d => d.Id == r.ExternalTargetId))
                .Where(d => d != null)
                .ToList();

            var linkedVaults = rels
                .Where(r => r.RelationType == "LINKED_APP_VAULT")
                .Select(r => vaults.FirstOrDefault(v => v.Id == r.ExternalTargetId))
                .Where(v => v != null)
                .ToList();

            var targetIds = rels
                .SelectMany(r => new[] { r.SourceAssetId, r.TargetAssetId ?? Guid.Empty })
                .Where(id => id != Guid.Empty && id != asset.Id)
                .Distinct()
                .ToList();

            var relatedAssets = await _db.IsmsAssets
                .AsNoTracking()
                .Where(a => a.TenantId == tenantId && (targetIds.Contains(a.Id) || a.ParentSystemId == asset.Id || (asset.ParentSystemId != null && a.Id == asset.ParentSystemId)))
                .Select(a => new RelatedAssetRefDto(a.Id, a.AssetCode, a.Name, a.AssetType, a.SubType,
                    a.ParentSystemId == asset.Id ? "CHILD_ASSET" : (a.Id == asset.ParentSystemId ? "PARENT_SYSTEM" : "GRAPH_LINK"),
                    a.Classification))
                .Take(20)
                .ToListAsync(ct);

            return new { asset, schemas, linkedDispatches, linkedVaults, relatedAssets };
        }

        private static string ExtractJsonStr(string json, string key)
        {
            try
            {
                using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
                return doc.RootElement.TryGetProperty(key, out var p) ? p.ToString() : string.Empty;
            }
            catch { return string.Empty; }
        }

        private static List<LinkedDispatchRefDto> ParseDispatches(IEnumerable<TenantCoordinatePreset> rows)
        {
            var list = new List<LinkedDispatchRefDto>();
            foreach (var r in rows)
            {
                try
                {
                    using var doc = JsonDocument.Parse(r.SynonymsJson);
                    var el = doc.RootElement;
                    list.Add(new LinkedDispatchRefDto(
                        el.TryGetProperty("id", out var p1) ? p1.GetString() ?? r.PresetCode : r.PresetCode,
                        el.TryGetProperty("dispatchNumber", out var p2) ? p2.GetString() ?? "" : "",
                        el.TryGetProperty("title", out var p3) ? p3.GetString() ?? r.PresetLabel : r.PresetLabel,
                        el.TryGetProperty("status", out var p4) ? p4.GetString() ?? "" : "",
                        el.TryGetProperty("urgency", out var p5) ? p5.GetString() ?? "" : "",
                        el.TryGetProperty("dueDate", out var p6) ? p6.GetString() ?? "" : ""));
                }
                catch { }
            }
            return list;
        }

        private static List<LinkedVaultRefDto> ParseVaultEntries(IEnumerable<TenantCoordinatePreset> rows)
        {
            var list = new List<LinkedVaultRefDto>();
            foreach (var r in rows)
            {
                try
                {
                    using var doc = JsonDocument.Parse(r.SynonymsJson);
                    var el = doc.RootElement;
                    list.Add(new LinkedVaultRefDto(
                        el.TryGetProperty("id", out var p1) ? p1.GetString() ?? r.PresetCode : r.PresetCode,
                        el.TryGetProperty("appCode", out var p2) ? p2.GetString() ?? "" : "",
                        el.TryGetProperty("appName", out var p3) ? p3.GetString() ?? r.PresetLabel : r.PresetLabel,
                        el.TryGetProperty("username", out var p4) ? p4.GetString() ?? "" : "",
                        el.TryGetProperty("environment", out var p5) ? p5.GetString() ?? "PROD" : "PROD",
                        el.TryGetProperty("rotationDays", out var p6) && p6.TryGetInt32(out var rd) ? rd : 90,
                        true));
                }
                catch { }
            }
            return list;
        }
    }
}
