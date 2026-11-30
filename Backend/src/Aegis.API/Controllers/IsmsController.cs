using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Aegis.Application.Interfaces;
using Aegis.Domain.Entities;
using Aegis.Domain.Security;
using Aegis.Infrastructure.Data;
using Aegis.Infrastructure.Security;
using Aegis.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aegis.API.Controllers
{
    public class IsmsAssetDto
    {
        public string Id { get; set; } = string.Empty;
        public string AssetCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = "DATA"; // SYSTEM, SOFTWARE, PHYSICAL, DATA
        public string Classification { get; set; } = "INTERNAL"; // PUBLIC, INTERNAL, CONFIDENTIAL, RESTRICTED, CAP_DO_1..5
        public string Location { get; set; } = string.Empty;
        public string WarrantyStatus { get; set; } = string.Empty;
        public string SystemName { get; set; } = string.Empty;
        public string Owner { get; set; } = string.Empty;
        public string ControlNote { get; set; } = string.Empty;
        public bool InServerRoom { get; set; }
        public string MonitoringProfile { get; set; } = "NONE";
        public List<string> LifecycleHistory { get; set; } = new();
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    public class AssetLifecycleEventRequestDto
    {
        public string EventType { get; set; } = "HANDOVER_INSTALL"; // HANDOVER_INSTALL, MAINTENANCE, GATE_OUT, DISPOSE
        public string? NewLocation { get; set; }
        public string? NewOwner { get; set; }
        public string? PerformedBy { get; set; }
        public string? Mode { get; set; } // Tại chỗ | Mang ra ngoài
        public string? Note { get; set; }
        public string? TotpCode { get; set; }
    }

    public class IsmsRiskDto
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public int Likelihood { get; set; } = 3;
        public int Impact { get; set; } = 3;
        public double ControlEffectiveness { get; set; } = 0.5;
        public int RawScore { get; set; }
        public double ResidualScore { get; set; }
        public string RiskLevel { get; set; } = "MEDIUM";
        public bool RequiresRtp { get; set; }
        public string TreatmentOwner { get; set; } = string.Empty;
        public string DueDate { get; set; } = string.Empty;
        public string Status { get; set; } = "OPEN"; // OPEN, TREATING, APPROVED_LOCKED
        public string AuditSeal { get; set; } = string.Empty;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    public class IsmsIncidentDto
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Severity { get; set; } = "P3"; // P1 (Rất cao), P2 (Cao), P3 (Trung bình), P4 (Thấp)
        public string AffectedAppCode { get; set; } = string.Empty;
        public string EscalationLevel { get; set; } = "NONE"; // NONE, TECHNICAL, MANAGEMENT
        public List<string> ImpactedSystems { get; set; } = new();
        public List<string> ApplicableLegalDocs { get; set; } = new();
        public int ImpactedAccountsCount { get; set; }
        public string Assignee { get; set; } = string.Empty;
        public string DueDate { get; set; } = string.Empty;
        public List<string> MappedControls { get; set; } = new();
        public string ContainmentAction { get; set; } = string.Empty;
        public List<string> CapaChecklist { get; set; } = new();
        public string Status { get; set; } = "OPEN"; // OPEN, INVESTIGATING, CLOSED_VERIFIED
        public string AuditSeal { get; set; } = string.Empty;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    public class IsmsSoaToggleDto
    {
        public string ControlId { get; set; } = string.Empty;
        public string Status { get; set; } = "IMPLEMENTED";
        public bool Applicable { get; set; } = true;
        public string EvidenceSource { get; set; } = string.Empty;
    }

    public class IsmsTotpApproveDto
    {
        public string? TotpCode { get; set; }
        public string? Note { get; set; }
    }

    public class IsmsCopilotRequestDto
    {
        public string Description { get; set; } = string.Empty;
    }

    [ApiController]
    [Route("api/isms")]
    public class IsmsController : ControllerBase
    {
        private const string AssetType = "AEGIS_ISMS_ASSET";
        private const string RiskType = "AEGIS_ISMS_RISK";
        private const string IncidentType = "AEGIS_ISMS_INCIDENT";
        private const string SoaType = "AEGIS_ISMS_SOA";
        private const string LegalDocType = "AEGIS_ISMS_LEGAL_DOC";
        private const string TotpType = "AEGIS_WORKFLOW_TOTP";
        private const string TotpMasterSecret = "Aegis-Dispatch-Workflow-TOTP-2026-Key";
        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

        private readonly AegisDbContext _db;
        private readonly ICrudapAccessControlService _crudap;
        private readonly ISmartLedgerService _ledger;
        private readonly ITenantContext _tenant;

        public IsmsController(
            AegisDbContext db,
            ICrudapAccessControlService crudap,
            ISmartLedgerService ledger,
            ITenantContext tenant)
        {
            _db = db;
            _crudap = crudap;
            _ledger = ledger;
            _tenant = tenant;
        }

        [HttpGet("overview")]
        [AllowAnonymous]
        public async Task<IActionResult> GetOverview([FromQuery] string? scopeTier = "TRAN_OFFICE", CancellationToken ct = default)
        {
            Guid tenantId = _tenant.CurrentTenantId;
            var rows = await _db.TenantCoordinatePresets
                .AsNoTracking()
                .Where(p => p.TenantId == tenantId && (
                    p.CoordinateType == AssetType ||
                    p.CoordinateType == RiskType ||
                    p.CoordinateType == IncidentType ||
                    p.CoordinateType == SoaType ||
                    p.CoordinateType == LegalDocType ||
                    p.CoordinateType == TotpType ||
                    p.CoordinateType == "AEGIS_APP_CATALOG" ||
                    p.CoordinateType == "AEGIS_APP_CREDENTIAL" ||
                    p.CoordinateType == "AEGIS_OFFICIAL_DISPATCH" ||
                    p.CoordinateType == "AEGIS_SMART_LEDGER"))
                .ToListAsync(ct);

            int totpCount = rows.Count(r => r.CoordinateType == TotpType && r.SynonymsJson.Contains("\"Enabled\":true", StringComparison.OrdinalIgnoreCase));
            int dispatchCount = rows.Count(r => r.CoordinateType == "AEGIS_OFFICIAL_DISPATCH");
            var ledgerRows = rows.Where(r => r.CoordinateType == "AEGIS_SMART_LEDGER").ToList();
            var allLegalDocs = DeserializeList<ParsedLegalDocItem>(rows.Where(r => r.CoordinateType == LegalDocType));
            if (!allLegalDocs.Any(d => d.HierarchyTier == "GLOBAL"))
            {
                allLegalDocs.Insert(0, new ParsedLegalDocItem
                {
                    Id = "legal-global-iso27001",
                    Category = "GLOBAL_STANDARD",
                    DocNumber = "ISO/IEC 27001:2022",
                    Title = "Hệ thống Quản lý An toàn Thông tin Quốc tế (Clauses 4-10 & 93 Controls)",
                    SystemScope = "Toàn cầu (Kế thừa mọi cấp)",
                    IssuedDate = "2022-10-25",
                    Issuer = "ISO / IEC",
                    HierarchyTier = "GLOBAL"
                });
            }
            var tierOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["GLOBAL"] = 0, ["NATIONAL"] = 1, ["SECTOR"] = 2, ["ORG"] = 3, ["AREA"] = 4, ["BR_L1"] = 5, ["BR_L2"] = 6, ["TRAN_OFFICE"] = 7,
                ["BRANCH"] = 5, ["PGD"] = 7
            };
            int maxRank = tierOrder.TryGetValue(scopeTier ?? "TRAN_OFFICE", out var rk) ? rk : 7;
            var dispatches = DeserializeList<OfficialDispatchDto>(rows.Where(r => r.CoordinateType == "AEGIS_OFFICIAL_DISPATCH"));
            var legalDocs = allLegalDocs
                .Where(d => (tierOrder.TryGetValue(d.HierarchyTier ?? "ORG", out var dr) ? dr : 3) <= maxRank)
                .Select(d =>
                {
                    if (string.IsNullOrWhiteSpace(d.LinkedDispatchId) && !string.IsNullOrWhiteSpace(d.DocNumber))
                    {
                        var matched = dispatches.FirstOrDefault(dp =>
                            (!string.IsNullOrWhiteSpace(dp.DispatchNumber) && dp.DispatchNumber.Equals(d.DocNumber, StringComparison.OrdinalIgnoreCase)) ||
                            (!string.IsNullOrWhiteSpace(dp.Title) && dp.Title.Contains(d.DocNumber, StringComparison.OrdinalIgnoreCase)));
                        if (matched != null) d.LinkedDispatchId = matched.Id;
                    }
                    return d;
                })
                .ToList();
            bool hasAppCatalog = rows.Any(r => r.CoordinateType == "AEGIS_APP_CATALOG");
            bool hasAppVault = rows.Any(r => r.CoordinateType == "AEGIS_APP_CREDENTIAL");
            var itKinds = new[] { "PMC_SERVER_ROOM", "MPD_GENERATOR", "IT_DEVICE_GATE", "IT_MAINTENANCE", "DOC_VAULT_LOG" }
                .Where(k => ledgerRows.Any(r => r.SynonymsJson.Contains(k, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var assets = DeserializeList<IsmsAssetDto>(rows.Where(r => r.CoordinateType == AssetType))
                .Select(a =>
                {
                    if (string.IsNullOrWhiteSpace(a.MonitoringProfile) || a.MonitoringProfile == "NONE")
                    {
                        var (inPmc, profile) = ItAssetExcelParser.InferMonitoringProfile(
                            a.Category, a.Name, a.Location, a.SystemName, a.ControlNote, a.Id);
                        if (inPmc)
                        {
                            a.InServerRoom = true;
                            a.MonitoringProfile = profile;
                        }
                    }
                    return a;
                })
                .ToList();
            var risks = DeserializeList<IsmsRiskDto>(rows.Where(r => r.CoordinateType == RiskType));
            var incidents = DeserializeList<IsmsIncidentDto>(rows.Where(r => r.CoordinateType == IncidentType));

            var controls = IsmsGovernanceHelper.GetDefaultIso27001Controls(
                totpCount,
                dispatchCount,
                ledgerRows.Count,
                itKinds,
                hasAssets: assets.Count > 0,
                hasPiiAssets: assets.Any(a => a.Category == "DATA" || a.Classification == "CONFIDENTIAL"),
                hasLegalDocs: legalDocs.Count > 0,
                hasAppCatalog: hasAppCatalog,
                hasAppVault: hasAppVault);
            foreach (var r in rows.Where(x => x.CoordinateType == SoaType))
            {
                var ov = JsonSerializer.Deserialize<IsmsSoaToggleDto>(r.SynonymsJson, JsonOpts);
                var match = controls.FirstOrDefault(c => c.ControlId == ov?.ControlId);
                if (match != null && ov != null)
                {
                    match.Applicable = ov.Applicable;
                    match.Status = ov.Status;
                    if (!string.IsNullOrWhiteSpace(ov.EvidenceSource)) match.EvidenceSource = ov.EvidenceSource;
                }
            }

            string callerRole = User?.FindFirstValue(ClaimTypes.Role) ?? "IT_ADMIN";
            bool isPriv = callerRole.Equals("ADMIN", StringComparison.OrdinalIgnoreCase)
                || callerRole.Equals("IT_ADMIN", StringComparison.OrdinalIgnoreCase)
                || callerRole.Equals("DIRECTOR", StringComparison.OrdinalIgnoreCase)
                || callerRole.Equals("MANAGER", StringComparison.OrdinalIgnoreCase);

            double compliance = IsmsGovernanceHelper.ComputeCompliancePercent(controls);
            return Ok(new
            {
                standard = "ISO/IEC 27001:2022",
                compliancePercent = compliance,
                totpEnabledCount = totpCount,
                highRiskCount = risks.Count(r => r.RiskLevel is "HIGH" or "CRITICAL" && r.Status != "APPROVED_LOCKED"),
                openIncidentCount = incidents.Count(i => i.Status != "CLOSED_VERIFIED"),
                callerCrudap = new
                {
                    role = callerRole,
                    canCreate = isPriv,
                    canRead = true,
                    canUpdate = isPriv,
                    canDelete = callerRole.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) || callerRole.Equals("IT_ADMIN", StringComparison.OrdinalIgnoreCase),
                    canApprove = isPriv
                },
                controls,
                assets,
                risks,
                incidents,
                legalDocs
            });
        }

        [HttpPost("assets")]
        [AllowAnonymous]
        public async Task<IActionResult> UpsertAsset([FromBody] IsmsAssetDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.Name)) return BadRequest(new { error = "Tên tài sản thông tin là bắt buộc." });
            if (string.IsNullOrWhiteSpace(dto.Id)) dto.Id = $"asset-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
            dto.UpdatedAt = DateTimeOffset.UtcNow;

            await UpsertPresetAsync(AssetType, "ISMS_ASSET", dto.Id, dto.Name, dto, ct);
            return Ok(dto);
        }

        [HttpPost("assets/import-excel")]
        [AllowAnonymous]
        public async Task<IActionResult> ImportAssetsExcel(Microsoft.AspNetCore.Http.IFormFile file, CancellationToken ct)
        {
            if (file == null || file.Length == 0) return BadRequest(new { error = "Vui lòng chọn file DanhMucTaiSanCNTT.xlsx." });

            await using var ms = new System.IO.MemoryStream();
            await file.CopyToAsync(ms, ct);
            ms.Position = 0;
            var parsed = ItAssetExcelParser.ParseDanhMucTaiSan(ms);
            if (parsed.Count == 0) return BadRequest(new { error = "Không đọc được dữ liệu từ các sheet Mau01_DMHTTT / Mau02_TSPM / Mau 03_TSVL / Mau 04_TSTT." });

            foreach (var p in parsed)
            {
                var dto = new IsmsAssetDto
                {
                    Id = p.Id,
                    AssetCode = p.AssetCode,
                    Name = p.Name,
                    Category = p.Category,
                    Classification = p.Classification,
                    Location = p.Location,
                    WarrantyStatus = p.WarrantyStatus,
                    SystemName = p.SystemName,
                    Owner = p.Owner,
                    ControlNote = p.ControlNote,
                    InServerRoom = p.InServerRoom,
                    MonitoringProfile = p.MonitoringProfile,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                await UpsertPresetAsync(AssetType, "ISMS_ASSET", dto.Id, dto.Name, dto, ct);
            }

            int outOfWarranty = parsed.Count(p => p.Category == "PHYSICAL" && p.WarrantyStatus.Contains("Hết bảo hành", StringComparison.OrdinalIgnoreCase));
            if (outOfWarranty > 0)
            {
                var (raw, residual, level, requiresRtp) = IsmsGovernanceHelper.ComputeRiskScore(4, 4, 0.4);
                var autoRisk = new IsmsRiskDto
                {
                    Id = "risk-asset-warranty",
                    Title = $"[Auto-Asset] {outOfWarranty} thiết bị vật lý hết bảo hành (A.7.13)",
                    AssetName = "Danh mục Thiết bị Vật lý (Mẫu 03)",
                    Likelihood = 4,
                    Impact = 4,
                    ControlEffectiveness = 0.4,
                    RawScore = raw,
                    ResidualScore = residual,
                    RiskLevel = level,
                    RequiresRtp = requiresRtp,
                    TreatmentOwner = "Bộ phận QLVH CNTT",
                    DueDate = DispatchWorkflowHelper.ComputeSmartDueDate("KHAN"),
                    Status = "TREATING",
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                await UpsertPresetAsync(RiskType, "ISMS_RISK", autoRisk.Id, autoRisk.Title, autoRisk, ct);
                await SyncIsmsTaskToLedgerAsync("isms-rtp-warranty", $"[ISO 27001 A.7.13] Rà soát {outOfWarranty} thiết bị hết bảo hành", "Bộ phận QLVH CNTT", autoRisk.DueDate, "Lập kế hoạch bảo trì / thay thế thiết bị hết bảo hành", ct);
            }

            return Ok(new
            {
                importedCount = parsed.Count,
                systemsCount = parsed.Count(p => p.Category == "SYSTEM"),
                softwareCount = parsed.Count(p => p.Category == "SOFTWARE"),
                physicalCount = parsed.Count(p => p.Category == "PHYSICAL"),
                pcCount = parsed.Count(p => p.Id.StartsWith("ast-pc-")),
                dataCount = parsed.Count(p => p.Category == "DATA"),
                outOfWarrantyCount = outOfWarranty
            });
        }

        [HttpGet("assets/export-excel")]
        [AllowAnonymous]
        public async Task<IActionResult> ExportAssetsExcel(CancellationToken ct)
        {
            var rows = await _db.TenantCoordinatePresets
                .AsNoTracking()
                .Where(p => p.TenantId == _tenant.CurrentTenantId && p.CoordinateType == AssetType)
                .ToListAsync(ct);

            var assets = DeserializeList<IsmsAssetDto>(rows).Select(a => new ParsedItAssetItem
            {
                Id = a.Id,
                AssetCode = a.AssetCode,
                Name = a.Name,
                Category = a.Category,
                Classification = a.Classification,
                Location = a.Location,
                WarrantyStatus = a.WarrantyStatus,
                SystemName = a.SystemName,
                Owner = a.Owner,
                ControlNote = a.ControlNote
            });

            var bytes = ItAssetExcelParser.ExportDanhMucTaiSan(assets);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"DanhMucTaiSanCNTT_{DateTime.UtcNow:yyyyMMdd}.xlsx");
        }

        [HttpPost("risks")]
        [AllowAnonymous]
        public async Task<IActionResult> UpsertRisk([FromBody] IsmsRiskDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.Title)) return BadRequest(new { error = "Tên rủi ro là bắt buộc." });
            if (string.IsNullOrWhiteSpace(dto.Id)) dto.Id = $"risk-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";

            var (raw, residual, level, requiresRtp) = IsmsGovernanceHelper.ComputeRiskScore(dto.Likelihood, dto.Impact, dto.ControlEffectiveness);
            dto.RawScore = raw;
            dto.ResidualScore = residual;
            dto.RiskLevel = level;
            dto.RequiresRtp = requiresRtp;
            if (string.IsNullOrWhiteSpace(dto.DueDate)) dto.DueDate = DispatchWorkflowHelper.ComputeSmartDueDate(requiresRtp ? "KHAN" : "THUONG");
            if (requiresRtp && dto.Status == "OPEN") dto.Status = "TREATING";
            dto.UpdatedAt = DateTimeOffset.UtcNow;

            await UpsertPresetAsync(RiskType, "ISMS_RISK", dto.Id, dto.Title, dto, ct);
            if (requiresRtp)
            {
                await SyncIsmsTaskToLedgerAsync($"isms-rtp-{dto.Id}", $"[ISO 27001 RTP] {dto.Title}", dto.TreatmentOwner, dto.DueDate, $"Mức {dto.RiskLevel} ({dto.RawScore}/25)", ct);
            }
            return Ok(dto);
        }

        [HttpPost("risks/{id}/approve")]
        [AllowAnonymous]
        public async Task<IActionResult> ApproveRisk(string id, [FromBody] IsmsTotpApproveDto req, CancellationToken ct)
        {
            var row = await FindPresetAsync(RiskType, id, ct);
            if (row == null) return NotFound(new { error = "Không tìm thấy hồ sơ rủi ro." });
            var dto = JsonSerializer.Deserialize<IsmsRiskDto>(row.SynonymsJson, JsonOpts);
            if (dto == null) return BadRequest();

            var totpError = await ValidateCallerTotpIfEnabledAsync(req?.TotpCode, ct);
            if (totpError != null) return totpError;

            dto.Status = "APPROVED_LOCKED";
            dto.UpdatedAt = DateTimeOffset.UtcNow;
            dto.AuditSeal = IsmsGovernanceHelper.ComputeSha256Seal($"{dto.Id}|{dto.RawScore}|{dto.UpdatedAt:O}");
            row.SynonymsJson = JsonSerializer.Serialize(dto, JsonOpts);
            await _db.SaveChangesAsync(ct);
            return Ok(dto);
        }

        [HttpPost("soa/toggle")]
        [AllowAnonymous]
        public async Task<IActionResult> ToggleSoa([FromBody] IsmsSoaToggleDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.ControlId)) return BadRequest(new { error = "Thiếu ControlId." });
            await UpsertPresetAsync(SoaType, "ISMS_SOA", dto.ControlId, dto.ControlId, dto, ct);
            return Ok(dto);
        }

        [HttpPost("incidents")]
        [AllowAnonymous]
        public async Task<IActionResult> UpsertIncident([FromBody] IsmsIncidentDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.Title)) return BadRequest(new { error = "Tiêu đề sự cố là bắt buộc." });
            if (string.IsNullOrWhiteSpace(dto.Id)) dto.Id = $"inc-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";

            var ai = IsmsGovernanceHelper.AnalyzeIncidentOrRisk($"{dto.Title} {dto.Description}");
            if (dto.MappedControls.Count == 0) dto.MappedControls = ai.MappedControls;
            if (string.IsNullOrWhiteSpace(dto.ContainmentAction)) dto.ContainmentAction = ai.ContainmentAction;
            if (dto.CapaChecklist.Count == 0) dto.CapaChecklist = ai.CapaChecklist;
            if (string.IsNullOrWhiteSpace(dto.DueDate)) dto.DueDate = ai.SuggestedDueDate;
            if (string.IsNullOrWhiteSpace(dto.Severity)) dto.Severity = ai.Severity == "HIGH" ? "P2" : "P3";

            // Cross-graph impact resolution: App Catalog + Legal Docs + AppVault Accounts
            if (!string.IsNullOrWhiteSpace(dto.AffectedAppCode))
            {
                string code = dto.AffectedAppCode.Trim().ToUpperInvariant();
                dto.AffectedAppCode = code;
                var appRow = await FindPresetAsync("AEGIS_APP_CATALOG", $"app-{code.ToLowerInvariant()}", ct);
                if (appRow != null)
                {
                    var app = JsonSerializer.Deserialize<AppCatalogDto>(appRow.SynonymsJson, JsonOpts);
                    if (app != null) dto.ImpactedSystems = app.RelatedAppCodes;
                }

                var legalRows = await _db.TenantCoordinatePresets.AsNoTracking()
                    .Where(p => p.TenantId == _tenant.CurrentTenantId && p.CoordinateType == LegalDocType)
                    .ToListAsync(ct);
                dto.ApplicableLegalDocs = DeserializeList<ParsedLegalDocItem>(legalRows)
                    .Where(l => l.SystemScope.Contains(code, StringComparison.OrdinalIgnoreCase) || l.DocNumber.Contains("09/2020") || l.DocNumber.Contains("3896") || l.DocNumber.Contains("3133"))
                    .Select(l => $"{l.DocNumber}: {l.Title}")
                    .Take(5)
                    .ToList();

                var credRows = await _db.TenantCoordinatePresets.AsNoTracking()
                    .Where(p => p.TenantId == _tenant.CurrentTenantId && p.CoordinateType == "AEGIS_APP_CREDENTIAL")
                    .ToListAsync(ct);
                dto.ImpactedAccountsCount = credRows.Count(r => r.SynonymsJson.Contains($"\"{code}\"", StringComparison.OrdinalIgnoreCase));
            }

            // Auto-escalation for P1/P2 critical incidents -> Dispatch HOA_TOC
            if (dto.Severity is "P1" or "P2" or "HIGH" && dto.EscalationLevel == "NONE")
            {
                dto.EscalationLevel = "MANAGEMENT";
                string dispId = $"doc-inc-{dto.Id}";
                await UpsertPresetAsync("AEGIS_OFFICIAL_DISPATCH", "DISPATCH", dispId, $"[Báo cáo Sự cố {dto.Severity}] {dto.Title}", new OfficialDispatchDto
                {
                    Id = dispId,
                    DispatchNumber = $"SC-{dto.Severity}-{DateTimeOffset.UtcNow:MMdd}",
                    Direction = "INTERNAL_DOC",
                    Urgency = "HOA_TOC",
                    Title = $"[Leo thang Ban XLSC - {dto.Severity}] {dto.Title}",
                    ContentMarkdown = $"Hệ thống ảnh hưởng: {dto.AffectedAppCode} (Liên đới: {string.Join(", ", dto.ImpactedSystems)}). Số TK cần rà soát: {dto.ImpactedAccountsCount}.",
                    Status = "SUBMITTED_TRIAGE",
                    DueDate = dto.DueDate,
                    UpdatedAt = DateTimeOffset.UtcNow
                }, ct);
            }

            dto.UpdatedAt = DateTimeOffset.UtcNow;

            await UpsertPresetAsync(IncidentType, "ISMS_INCIDENT", dto.Id, dto.Title, dto, ct);
            await SyncIsmsTaskToLedgerAsync($"isms-capa-{dto.Id}", $"[ISO 27001 CAPA {dto.Severity}] {dto.Title}", dto.Assignee, dto.DueDate, dto.ContainmentAction, ct);
            return Ok(dto);
        }

        [HttpPost("legal-docs/import-docx")]
        [AllowAnonymous]
        public async Task<IActionResult> ImportLegalDocsDocx(Microsoft.AspNetCore.Http.IFormFile file, CancellationToken ct)
        {
            if (file == null || file.Length == 0) return BadRequest(new { error = "Vui lòng chọn file TheoDoiQuytrinhquydinh_CNTT.docx." });
            await using var ms = new System.IO.MemoryStream();
            await file.CopyToAsync(ms, ct);
            ms.Position = 0;
            var parsed = LegalAndAppImportHelper.ParseLegalRegulationsDocx(ms);
            if (parsed.Count == 0) return BadRequest(new { error = "Không đọc được bảng văn bản quy định từ file Word." });

            foreach (var p in parsed)
            {
                await UpsertPresetAsync(LegalDocType, "ISMS_LEGAL", p.Id, p.Title, p, ct);
            }
            return Ok(new
            {
                importedCount = parsed.Count,
                externalLawsCount = parsed.Count(x => x.Category == "EXTERNAL_LAW"),
                internalProcessCount = parsed.Count(x => x.Category == "INTERNAL_PROCESS")
            });
        }

        [HttpPost("legal-docs/{id}/link-apps")]
        [AllowAnonymous]
        public async Task<IActionResult> LinkLegalDocToApps(string id, [FromBody] List<string> appCodes, CancellationToken ct)
        {
            var row = await FindPresetAsync(LegalDocType, id, ct);
            if (row == null) return NotFound(new { error = "Không tìm thấy văn bản quy định." });
            var doc = JsonSerializer.Deserialize<ParsedLegalDocItem>(row.SynonymsJson, JsonOpts);
            if (doc == null) return BadRequest();
            doc.LinkedAppCodes = (appCodes ?? new List<string>())
                .Select(c => c.Trim().ToUpperInvariant())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct()
                .ToList();
            row.SynonymsJson = JsonSerializer.Serialize(doc, JsonOpts);
            await _db.SaveChangesAsync(ct);
            return Ok(doc);
        }

        [HttpPost("legal-docs")]
        [AllowAnonymous]
        public async Task<IActionResult> UpsertLegalDoc([FromBody] ParsedLegalDocItem dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.DocNumber) && string.IsNullOrWhiteSpace(dto.Title))
                return BadRequest(new { error = "Số hiệu hoặc Tên văn bản là bắt buộc." });

            if (string.IsNullOrWhiteSpace(dto.Id)) dto.Id = $"legal-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
            var existing = await FindPresetAsync(LegalDocType, dto.Id, ct);
            if (existing != null)
            {
                var prev = JsonSerializer.Deserialize<ParsedLegalDocItem>(existing.SynonymsJson, JsonOpts);
                if (prev?.IsApprovedLocked == true)
                    return StatusCode(403, new { error = "Văn bản đã được phê duyệt khóa (Approve Locked), không thể sửa đổi." });
            }

            if (string.IsNullOrWhiteSpace(dto.HierarchyTier)) dto.HierarchyTier = "ORG";
            await UpsertPresetAsync(LegalDocType, "ISMS_LEGAL", dto.Id, dto.Title, dto, ct);
            return Ok(dto);
        }

        [HttpDelete("legal-docs/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> DeleteLegalDoc(string id, CancellationToken ct)
        {
            var row = await FindPresetAsync(LegalDocType, id, ct);
            if (row == null) return NotFound();
            var doc = JsonSerializer.Deserialize<ParsedLegalDocItem>(row.SynonymsJson, JsonOpts);
            if (doc?.IsApprovedLocked == true)
                return StatusCode(403, new { error = "Văn bản đã phê duyệt khóa bất biến, không thể xóa." });

            _db.TenantCoordinatePresets.Remove(row);
            await _db.SaveChangesAsync(ct);
            return Ok(new { deleted = id });
        }

        [HttpPost("legal-docs/{id}/approve")]
        [AllowAnonymous]
        public async Task<IActionResult> ApproveLegalDoc(string id, [FromBody] IsmsTotpApproveDto req, CancellationToken ct)
        {
            var row = await FindPresetAsync(LegalDocType, id, ct);
            if (row == null) return NotFound(new { error = "Không tìm thấy văn bản." });
            var doc = JsonSerializer.Deserialize<ParsedLegalDocItem>(row.SynonymsJson, JsonOpts);
            if (doc == null) return BadRequest();

            var totpError = await ValidateCallerTotpIfEnabledAsync(req?.TotpCode, ct);
            if (totpError != null) return totpError;

            doc.IsApprovedLocked = true;
            doc.AuditSeal = IsmsGovernanceHelper.ComputeSha256Seal($"{doc.Id}|{doc.DocNumber}|{doc.HierarchyTier}|{DateTimeOffset.UtcNow:O}");
            row.SynonymsJson = JsonSerializer.Serialize(doc, JsonOpts);
            await _db.SaveChangesAsync(ct);
            return Ok(doc);
        }

        [HttpPost("legal-docs/{id}/link-dispatch")]
        [AllowAnonymous]
        public async Task<IActionResult> SyncLegalDocToDispatch(string id, CancellationToken ct)
        {
            var row = await FindPresetAsync(LegalDocType, id, ct);
            if (row == null) return NotFound(new { error = "Không tìm thấy văn bản." });
            var doc = JsonSerializer.Deserialize<ParsedLegalDocItem>(row.SynonymsJson, JsonOpts);
            if (doc == null) return BadRequest();

            string dispId = string.IsNullOrWhiteSpace(doc.LinkedDispatchId) ? $"doc-leg-{doc.Id}" : doc.LinkedDispatchId;
            await UpsertPresetAsync("AEGIS_OFFICIAL_DISPATCH", "DISPATCH", dispId, $"[{doc.DocNumber}] {doc.Title}", new OfficialDispatchDto
            {
                Id = dispId,
                DispatchNumber = doc.DocNumber,
                Direction = "INTERNAL_DOC",
                Urgency = "THUONG",
                Title = doc.Title,
                ContentMarkdown = $"## {doc.DocNumber} — {doc.Title}\n- Cấp phân tầng: {doc.HierarchyTier}\n- Phạm vi hệ thống: {doc.SystemScope}\n- Đơn vị ban hành: {doc.Issuer}\n- Trích yếu: {doc.Summary}",
                Status = "SUBMITTED_TRIAGE",
                DueDate = DispatchWorkflowHelper.ComputeSmartDueDate("THUONG"),
                UpdatedAt = DateTimeOffset.UtcNow
            }, ct);

            doc.LinkedDispatchId = dispId;
            row.SynonymsJson = JsonSerializer.Serialize(doc, JsonOpts);
            await _db.SaveChangesAsync(ct);
            return Ok(doc);
        }

        [HttpPost("import-phap-ly-app")]
        [AllowAnonymous]
        public async Task<IActionResult> ImportPhapLyAppExcel(
            Microsoft.AspNetCore.Http.IFormFile file,
            [FromQuery] bool replaceLegalDocs = true,
            CancellationToken ct = default)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "Vui lòng chọn file Pháp lý- App.xlsx." });

            await using var ms = new System.IO.MemoryStream();
            await file.CopyToAsync(ms, ct);
            ms.Position = 0;
            var (legalDocs, apps) = LegalAndAppImportHelper.ParsePhapLyAppWorkbook(ms);
            if (legalDocs.Count == 0 && apps.Count == 0)
                return BadRequest(new { error = "Không đọc được sheet 1.VBPhapLy hoặc 3.App." });

            int deletedLegalDocsCount = 0;
            if (replaceLegalDocs && legalDocs.Count > 0)
            {
                var existingLegalRows = await _db.TenantCoordinatePresets
                    .Where(t => t.TenantId == _tenant.CurrentTenantId && t.CoordinateType == LegalDocType)
                    .ToListAsync(ct);
                deletedLegalDocsCount = existingLegalRows.Count;
                if (deletedLegalDocsCount > 0)
                {
                    _db.TenantCoordinatePresets.RemoveRange(existingLegalRows);
                    await _db.SaveChangesAsync(ct);
                }
            }

            foreach (var d in legalDocs)
            {
                await UpsertPresetAsync(LegalDocType, "ISMS_LEGAL", d.Id, d.Title, d, ct);
            }

            // Extract IT Systems from 1.VBPhapLy and add missing ones to ISMS Asset Inventory
            var extractedSystems = LegalAndAppImportHelper.ExtractItSystemsFromLegalDocs(legalDocs);
            var existingAssetRows = await _db.TenantCoordinatePresets
                .AsNoTracking()
                .Where(t => t.TenantId == _tenant.CurrentTenantId && t.CoordinateType == AssetType)
                .ToListAsync(ct);
            var existingAssetNames = DeserializeList<IsmsAssetDto>(existingAssetRows)
                .SelectMany(a => new[] { a.Name?.Trim(), a.SystemName?.Trim() })
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            int systemsAddedCount = 0;
            foreach (var sys in extractedSystems)
            {
                if (existingAssetNames.Contains(sys.Name)) continue;
                var assetDto = new IsmsAssetDto
                {
                    Id = sys.Id,
                    AssetCode = sys.AssetCode,
                    Name = sys.Name,
                    Category = "SYSTEM",
                    Classification = "INTERNAL",
                    Location = "Hệ thống CNTT (Trích xuất từ Pháp lý- App.xlsx)",
                    SystemName = sys.Name,
                    Owner = "Phòng CNTT",
                    ControlNote = $"Tự động bổ sung từ sheet 1.VBPhapLy ({sys.DocCount} văn bản pháp lý liên quan)",
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                await UpsertPresetAsync(AssetType, "ISMS_ASSET", assetDto.Id, assetDto.Name, assetDto, ct);
                existingAssetNames.Add(sys.Name);
                systemsAddedCount++;
            }

            foreach (var a in apps)
            {
                var dto = new AppCatalogDto
                {
                    Id = a.Id,
                    Code = a.Code,
                    Name = a.Name,
                    Uri = a.Uri,
                    ExecutablePath = a.ExecutablePath,
                    GovernanceDocRef = a.GovernanceDocRef,
                    DeployYear = a.DeployYear,
                    IsInternal = a.IsInternal,
                    IsActive = a.IsActive,
                    GovernancePolicy = string.IsNullOrWhiteSpace(a.GovernanceDocRef) ? a.Remark : $"{a.GovernanceDocRef} — {a.Remark}".Trim(' ', '—'),
                    RotationDays = 90,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                await UpsertPresetAsync("AEGIS_APP_CATALOG", "APP_CATALOG", dto.Id, dto.Name, dto, ct);
            }

            return Ok(new
            {
                deletedLegalDocsCount,
                legalDocsCount = legalDocs.Count,
                appsCount = apps.Count,
                systemsAddedCount,
                nationalCount = legalDocs.Count(d => d.HierarchyTier == "NATIONAL"),
                sectorCount = legalDocs.Count(d => d.HierarchyTier == "SECTOR"),
                orgCount = legalDocs.Count(d => d.HierarchyTier == "ORG")
            });
        }

        [HttpPost("incidents/{id}/close")]
        [AllowAnonymous]
        public async Task<IActionResult> CloseIncident(string id, [FromBody] IsmsTotpApproveDto req, CancellationToken ct)
        {
            var row = await FindPresetAsync(IncidentType, id, ct);
            if (row == null) return NotFound(new { error = "Không tìm thấy sự cố." });
            var dto = JsonSerializer.Deserialize<IsmsIncidentDto>(row.SynonymsJson, JsonOpts);
            if (dto == null) return BadRequest();

            var totpError = await ValidateCallerTotpIfEnabledAsync(req?.TotpCode, ct);
            if (totpError != null) return totpError;

            dto.Status = "CLOSED_VERIFIED";
            dto.UpdatedAt = DateTimeOffset.UtcNow;
            dto.AuditSeal = IsmsGovernanceHelper.ComputeSha256Seal($"{dto.Id}|{dto.Severity}|{dto.UpdatedAt:O}");
            row.SynonymsJson = JsonSerializer.Serialize(dto, JsonOpts);
            await _db.SaveChangesAsync(ct);
            return Ok(dto);
        }

        [HttpPost("copilot")]
        [AllowAnonymous]
        public IActionResult Copilot([FromBody] IsmsCopilotRequestDto req)
            => Ok(IsmsGovernanceHelper.AnalyzeIncidentOrRisk(req?.Description ?? string.Empty));

        [HttpPost("publish-policy")]
        [AllowAnonymous]
        public async Task<IActionResult> PublishPolicyToDispatch(CancellationToken ct)
        {
            string id = $"doc-isms-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
            string due = DispatchWorkflowHelper.ComputeSmartDueDate("KHAN");
            var dispatchPayload = new OfficialDispatchDto
            {
                Id = id,
                DispatchNumber = $"ISMS-{DateTimeOffset.UtcNow:yyyyMMdd}",
                Direction = "INTERNAL_DOC",
                Urgency = "KHAN",
                Title = "Ban hành Chính sách An toàn Thông tin theo chuẩn ISO/IEC 27001:2022 (Clause 5 / A.5.1)",
                ContentMarkdown = "## Chính sách An toàn Thông tin AegisGlobal\n- Áp dụng cho toàn bộ nhân sự, hệ thống và dữ liệu.\n- Bắt buộc xác thực 2FA (RFC 6238) khi phê duyệt và tuân thủ kiểm soát truy cập CRUDAP.",
                Status = "SUBMITTED_TRIAGE",
                DueDate = due,
                AuditHistory = new List<string> { $"[{DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm}] Tự động khởi tạo từ ISMS (Clause 5 / A.5.1)" },
                UpdatedAt = DateTimeOffset.UtcNow
            };
            await UpsertPresetAsync("AEGIS_OFFICIAL_DISPATCH", "DISPATCH", id, dispatchPayload.Title, dispatchPayload, ct);
            await SyncIsmsTaskToLedgerAsync($"isms-policy-{id}", "[ISO 27001 A.5.1] Phổ biến & xác nhận Chính sách ATTT", "Toàn thể nhân sự", due, "Đọc & ký xác nhận Chính sách ATTT", ct);
            return Ok(new { dispatchId = id, dueDate = due, message = "Đã phát hành dự thảo Chính sách ATTT sang /dispatches & tạo đầu việc /work-ledger." });
        }

        [HttpPost("it-events/operation")]
        [AllowAnonymous]
        public async Task<IActionResult> TriggerUnifiedItOperation(
            [FromBody] ItLedgerAutomationHelper.ItDailyOperationRequest req,
            CancellationToken ct)
        {
            var totpError = await ValidateCallerTotpIfEnabledAsync(req?.TotpCode, ct);
            if (totpError != null) return totpError;

            var cascade = ItLedgerAutomationHelper.BuildUnifiedItOperationCascade(req ?? new());
            foreach (var entry in cascade.Entries)
            {
                object[] cols = entry.LedgerKind switch
                {
                    "PMC_SERVER_ROOM" => new object[]
                    {
                        new { key = "dueDate", label = "Ngày/Giờ", type = "text" },
                        new { key = "assignee", label = "Cán bộ IT", type = "text" },
                        new { key = "task", label = "Mục đích / Tác vụ (Auto PMC-01)", type = "text" },
                        new { key = "temp", label = "Nhiệt độ / Độ ẩm", type = "text" },
                        new { key = "status", label = "Trạng thái", type = "status", options = new[] { "Bình thường", "Cảnh báo nhẹ", "Đang xử lý", "Hoàn thành" } }
                    },
                    "PMC_DEVICE_CHECK" => new object[]
                    {
                        new { key = "dueDate", label = "Ngày/Giờ", type = "text" },
                        new { key = "assignee", label = "Cán bộ kiểm tra", type = "text" },
                        new { key = "task", label = "Nhóm thiết bị PMC", type = "text" },
                        new { key = "detail", label = "Chi tiết kiểm tra", type = "text" },
                        new { key = "status", label = "Tình trạng", type = "status", options = new[] { "Bình thường", "Cảnh báo nhẹ", "Lỗi phần cứng" } }
                    },
                    "PMC_BACKUP_03" => new object[]
                    {
                        new { key = "dueDate", label = "Ngày/Giờ", type = "text" },
                        new { key = "assignee", label = "Người thực hiện", type = "text" },
                        new { key = "task", label = "Hệ thống / CSDL sao lưu", type = "text" },
                        new { key = "backupType", label = "Loại sao lưu", type = "text" },
                        new { key = "status", label = "Kết quả", type = "status", options = new[] { "Thành công", "Cảnh báo", "Lỗi" } }
                    },
                    "PMC_CHANGE_04" => new object[]
                    {
                        new { key = "dueDate", label = "Ngày/Giờ", type = "text" },
                        new { key = "assignee", label = "Người thực hiện", type = "text" },
                        new { key = "task", label = "Thiết bị / Hệ thống", type = "text" },
                        new { key = "detail", label = "Cài đặt / Lắp đặt / Sửa chữa / Thay thế", type = "text" },
                        new { key = "status", label = "Trạng thái", type = "status", options = new[] { "Hoàn thành", "Đang xử lý" } }
                    },
                    "AD_OPERATIONS_06" => new object[]
                    {
                        new { key = "dueDate", label = "Ngày/Giờ", type = "text" },
                        new { key = "assignee", label = "Quản trị viên", type = "text" },
                        new { key = "task", label = "Nội dung vận hành / quản trị AD", type = "text" },
                        new { key = "target", label = "Đối tượng (Server / User AD)", type = "text" },
                        new { key = "status", label = "Trạng thái", type = "status", options = new[] { "Bình thường", "Hoàn thành", "Cảnh báo" } }
                    },
                    _ => new object[]
                    {
                        new { key = "task", label = "Thiết bị / Hệ thống", type = "text" },
                        new { key = "mode", label = "Hình thức", type = "text" },
                        new { key = "dueDate", label = "Ngày thực hiện", type = "text" },
                        new { key = "assignee", label = "Cán bộ IT", type = "text" },
                        new { key = "status", label = "Trạng thái", type = "status", options = new[] { "Đang thực hiện", "Hoàn thành" } }
                    }
                };
                await AppendItLedgerRowAsync(entry.LedgerId, entry.LedgerKind, entry.LedgerTitle, cols, entry.Cells, ct);
            }

            if (!string.IsNullOrWhiteSpace(req?.AssetId))
            {
                var row = await FindPresetAsync(AssetType, req.AssetId, ct);
                var asset = row != null ? JsonSerializer.Deserialize<IsmsAssetDto>(row.SynonymsJson, JsonOpts) : null;
                if (row != null && asset != null)
                {
                    asset.LifecycleHistory.Insert(0, $"[{cascade.Timestamp}] {req.OperationType}: {req.ActionDetail} ({req.OperatorName})");
                    asset.UpdatedAt = DateTimeOffset.UtcNow;
                    row.SynonymsJson = JsonSerializer.Serialize(asset, JsonOpts);
                    await _db.SaveChangesAsync(ct);
                }
            }

            var faultyServers = req?.ServerChecks?.Where(s => s.Status != "Bình thường").ToList() ?? new();
            var faultyPmc = req?.Pmc02Checks?.Where(c => c.Status != "OK" && c.Status != "Bình thường").ToList() ?? new();
            var faultyAd = req?.Ad06Checks?.Where(c => c.Status != "OK" && c.Status != "Bình thường").ToList() ?? new();
            bool hasProblem = !string.IsNullOrWhiteSpace(req?.IssueNote)
                || faultyServers.Count > 0 || faultyPmc.Count > 0 || faultyAd.Count > 0
                || (req?.EquipmentHealth?.Contains("Bình thường", StringComparison.OrdinalIgnoreCase) == false && !string.IsNullOrWhiteSpace(req?.EquipmentHealth))
                || (req?.AdHealth?.Contains("Bình thường", StringComparison.OrdinalIgnoreCase) == false && !string.IsNullOrWhiteSpace(req?.AdHealth));
            if (hasProblem && req != null)
            {
                string incId = $"inc-it-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
                string sev = (req.EquipmentHealth?.Contains("Lỗi", StringComparison.OrdinalIgnoreCase) == true
                    || faultyServers.Any(s => s.Status.Contains("Lỗi", StringComparison.OrdinalIgnoreCase))
                    || faultyPmc.Any(c => c.Status.Contains("Error", StringComparison.OrdinalIgnoreCase) || c.Status.Contains("Lỗi", StringComparison.OrdinalIgnoreCase))
                    || faultyAd.Any(c => c.Status.Contains("Error", StringComparison.OrdinalIgnoreCase) || c.Status.Contains("Lỗi", StringComparison.OrdinalIgnoreCase)))
                    ? "P2" : "P3";
                string serverSummary = faultyAd.Count > 0
                    ? string.Join("; ", faultyAd.Select(c => $"[{c.AssetCode}] {c.CheckContent}: {c.EvidenceSummary} | Kiến nghị: {c.Recommendation}".Trim()))
                    : faultyPmc.Count > 0
                        ? string.Join("; ", faultyPmc.Select(c => $"[{c.AssetCode}] {c.DeviceName}: {c.Status} {c.EvidenceSummary}".Trim()))
                        : faultyServers.Count > 0
                            ? string.Join("; ", faultyServers.Select(s => $"[{s.AssetCode}] {s.AssetName}: {string.Join(", ", s.IssueTags ?? new())} {s.Note}".Trim()))
                            : req.TargetName;
                var inc = new IsmsIncidentDto
                {
                    Id = incId,
                    Title = $"[Auto-PMC/AD] {serverSummary}",
                    Description = string.IsNullOrWhiteSpace(req.IssueNote) ? $"Phát hiện bất thường khi kiểm tra PMC/AD ({cascade.CorrelationId}): {serverSummary}" : req.IssueNote.Trim(),
                    Severity = sev,
                    AffectedAppCode = faultyAd.FirstOrDefault()?.AssetCode ?? faultyPmc.FirstOrDefault()?.AssetCode ?? faultyServers.FirstOrDefault()?.AssetCode ?? req.TargetName,
                    MappedControls = new List<string> { "A.7.5", "A.7.13", "A.8.15" },
                    ContainmentAction = "Đã ghi nhận ảnh/bằng chứng PMC & phân tích xử lý",
                    Status = "OPEN_CAPA",
                    UpdatedAt = DateTimeOffset.UtcNow,
                    AuditSeal = cascade.AuditSeal
                };
                await UpsertPresetAsync(IncidentType, "ISMS_INCIDENT", inc.Id, inc.Title, inc, ct);
            }

            return Ok(cascade);
        }

        public class Ad06ChecklistConfigDto
        {
            public string AssetCode { get; set; } = string.Empty;
            public List<string> Items { get; set; } = new();
        }

        [HttpGet("ad06-checklists")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAd06Checklists(CancellationToken ct)
        {
            var rows = await _db.TenantCoordinatePresets
                .AsNoTracking()
                .Where(p => p.TenantId == _tenant.CurrentTenantId && p.CoordinateType == "AEGIS_AD06_CHECKLIST")
                .ToListAsync(ct);

            var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in rows)
            {
                try
                {
                    var items = JsonSerializer.Deserialize<List<string>>(r.SynonymsJson, JsonOpts);
                    if (items != null) map[r.PresetCode] = items;
                }
                catch { }
            }
            return Ok(map);
        }

        [HttpPost("ad06-checklists")]
        [AllowAnonymous]
        public async Task<IActionResult> SaveAd06Checklist([FromBody] Ad06ChecklistConfigDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.AssetCode))
                return BadRequest(new { error = "AssetCode là bắt buộc." });
            var cleanItems = dto.Items.Where(i => !string.IsNullOrWhiteSpace(i)).Select(i => i.Trim()).Distinct().ToList();
            await UpsertPresetAsync("AEGIS_AD06_CHECKLIST", "ISMS_AD06", dto.AssetCode.Trim(), dto.AssetCode.Trim(), cleanItems, ct);
            return Ok(new { assetCode = dto.AssetCode.Trim(), items = cleanItems });
        }

        [HttpGet("it-schedules")]
        [AllowAnonymous]
        public async Task<IActionResult> GetItSchedules(CancellationToken ct)
        {
            var tenantId = _tenant.CurrentTenantId;
            var presetRows = await _db.TenantCoordinatePresets
                .AsNoTracking()
                .Where(p => p.TenantId == tenantId && (p.CoordinateType == "AEGIS_IT_CADENCE" || p.CoordinateType == "AEGIS_SMART_LEDGER"))
                .ToListAsync(ct);

            var cadenceOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in presetRows.Where(x => x.CoordinateType == "AEGIS_IT_CADENCE"))
            {
                cadenceOverrides[r.PresetCode] = r.SynonymsJson.Trim('"');
            }

            var lastRunByLedger = new Dictionary<string, DateTimeOffset>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in presetRows.Where(x => x.CoordinateType == "AEGIS_SMART_LEDGER"))
            {
                try
                {
                    using var doc = JsonDocument.Parse(r.SynonymsJson);
                    if (!doc.RootElement.TryGetProperty("rows", out var rowsEl) || rowsEl.ValueKind != JsonValueKind.Array) continue;
                    DateTimeOffset? latest = null;
                    foreach (var rowEl in rowsEl.EnumerateArray())
                    {
                        if (rowEl.TryGetProperty("cells", out var cells) && cells.TryGetProperty("dueDate", out var dd))
                        {
                            if (DateTimeOffset.TryParse(dd.GetString(), out var dt) && (!latest.HasValue || dt > latest.Value))
                                latest = dt;
                        }
                    }
                    if (latest.HasValue) lastRunByLedger[r.PresetCode] = latest.Value;
                }
                catch { }
            }

            var result = ItLedgerAutomationHelper.GetDefaultItSchedules()
                .Select(cfg =>
                {
                    var effCfg = cadenceOverrides.TryGetValue(cfg.LedgerId, out var ov) ? cfg with { Cadence = ov } : cfg;
                    lastRunByLedger.TryGetValue(cfg.LedgerId, out var lastRun);
                    return ItLedgerAutomationHelper.ComputeCadenceStatus(effCfg, lastRun == default ? null : lastRun);
                })
                .ToList();

            return Ok(result);
        }

        public class UpdateItCadenceDto
        {
            public string LedgerId { get; set; } = string.Empty;
            public string Cadence { get; set; } = "DAILY";
        }

        [HttpPost("it-schedules")]
        [AllowAnonymous]
        public async Task<IActionResult> SaveItSchedule([FromBody] UpdateItCadenceDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.LedgerId)) return BadRequest(new { error = "LedgerId là bắt buộc." });
            string cadence = ItLedgerAutomationHelper.CadenceDefs.ContainsKey(dto.Cadence ?? "") ? dto.Cadence!.ToUpperInvariant() : "AD_HOC";
            await UpsertPresetAsync("AEGIS_IT_CADENCE", "ISMS_SCHEDULE", dto.LedgerId.Trim(), dto.LedgerId.Trim(), cadence, ct);
            return Ok(new { ledgerId = dto.LedgerId.Trim(), cadence });
        }

        [HttpPost("it-events/analyze-photo")]
        [AllowAnonymous]
        public IActionResult AnalyzeHardwarePhoto([FromBody] ItLedgerAutomationHelper.PhotoAnalyzeRequest req)
        {
            var result = ItLedgerAutomationHelper.AnalyzeHardwarePhotoTelemetry(req ?? new());
            return Ok(result);
        }

        [HttpPost("it-events/server-room-visit")]
        [AllowAnonymous]
        public async Task<IActionResult> TriggerServerRoomVisit([FromBody] ServerRoomVisitRequest req, CancellationToken ct)
        {
            var totpError = await ValidateCallerTotpIfEnabledAsync(req?.TotpCode, ct);
            if (totpError != null) return totpError;

            var cascade = ItLedgerAutomationHelper.BuildServerRoomVisitCascade(req ?? new ServerRoomVisitRequest());

            await AppendItLedgerRowAsync(
                "it-pmc-server-room",
                "PMC_SERVER_ROOM",
                "IT: Nhật Ký Phòng Máy Chủ (PMC-01)",
                new object[]
                {
                    new { key = "dueDate", label = "Ngày/Giờ kiểm tra", type = "text" },
                    new { key = "assignee", label = "Cán bộ vào/kiểm tra", type = "text" },
                    new { key = "task", label = "Mục đích / Nội dung", type = "text" },
                    new { key = "temp", label = "Nhiệt độ / Độ ẩm", type = "text" },
                    new { key = "status", label = "Trạng thái hệ thống", type = "status", options = new[] { "Bình thường", "Cảnh báo nhẹ", "Đang xử lý", "Hoàn thành" } }
                },
                cascade.PmcCells,
                ct);

            if (cascade.DeviceGateCells != null)
            {
                await AppendItLedgerRowAsync(
                    "it-device-gate",
                    "IT_DEVICE_GATE",
                    "IT: Mang Thiết Bị Vào/Ra (Mẫu 01/04)",
                    new object[]
                    {
                        new { key = "dueDate", label = "Ngày, giờ", type = "text" },
                        new { key = "assignee", label = "Người yêu cầu & Đơn vị", type = "text" },
                        new { key = "task", label = "Tên thiết bị & Serial", type = "text" },
                        new { key = "reason", label = "Lý do mang vào/ra", type = "text" },
                        new { key = "guard", label = "Xác nhận bảo vệ / IT", type = "text" },
                        new { key = "status", label = "Trạng thái", type = "status", options = new[] { "Chờ duyệt", "Đã cho phép", "Đã thu hồi/trả", "Hoàn thành" } }
                    },
                    cascade.DeviceGateCells,
                    ct);
            }

            if (cascade.MaintenanceCells != null)
            {
                await AppendItLedgerRowAsync(
                    "it-maintenance",
                    "IT_MAINTENANCE",
                    "IT: Bảo Trì, Bảo Hành (BTBH01/02)",
                    new object[]
                    {
                        new { key = "task", label = "Tên hệ thống / Thiết bị", type = "text" },
                        new { key = "mode", label = "Hình thức & Phương thức", type = "text" },
                        new { key = "dueDate", label = "Thời gian thực hiện", type = "date" },
                        new { key = "assignee", label = "Người thực hiện", type = "text" },
                        new { key = "status", label = "Kết quả", type = "status", options = new[] { "Đang thực hiện", "Chờ nghiệm thu", "Hoàn thành" } }
                    },
                    cascade.MaintenanceCells,
                    ct);
            }

            return Ok(cascade);
        }

        [HttpPost("assets/{id}/lifecycle-event")]
        [AllowAnonymous]
        public async Task<IActionResult> TriggerAssetLifecycleEvent(string id, [FromBody] AssetLifecycleEventRequestDto req, CancellationToken ct)
        {
            var row = await FindPresetAsync(AssetType, id, ct);
            if (row == null) return NotFound(new { error = "Không tìm thấy tài sản CNTT." });
            var asset = JsonSerializer.Deserialize<IsmsAssetDto>(row.SynonymsJson, JsonOpts);
            if (asset == null) return BadRequest();

            var totpError = await ValidateCallerTotpIfEnabledAsync(req?.TotpCode, ct);
            if (totpError != null) return totpError;

            var cascade = ItLedgerAutomationHelper.BuildAssetLifecycleCascade(
                asset.AssetCode,
                asset.Name,
                asset.Location,
                req?.EventType ?? "HANDOVER_INSTALL",
                req?.NewLocation,
                req?.NewOwner,
                req?.PerformedBy,
                req?.Mode,
                req?.Note);

            if (!string.IsNullOrWhiteSpace(req?.NewLocation)) asset.Location = req.NewLocation.Trim();
            if (!string.IsNullOrWhiteSpace(req?.NewOwner)) asset.Owner = req.NewOwner.Trim();
            if (req?.EventType == "DISPOSE") asset.WarrantyStatus = "Đã thu hồi / Hủy an toàn (A.7.14)";
            asset.LifecycleHistory.Insert(0, $"[{cascade.Timestamp}] {req?.EventType} → {string.Join(" + ", cascade.TriggeredLedgers)} ({req?.Note ?? req?.PerformedBy ?? "IT"})");
            asset.UpdatedAt = DateTimeOffset.UtcNow;
            row.SynonymsJson = JsonSerializer.Serialize(asset, JsonOpts);
            await _db.SaveChangesAsync(ct);

            if (cascade.TriggeredLedgers.Contains("IT_HANDOVER_INSTALL") && cascade.PmcCells.Count > 0)
            {
                await AppendItLedgerRowAsync(
                    "it-handover-install",
                    "IT_HANDOVER_INSTALL",
                    "IT: Giao Nhận, Xuất Nhập & Lắp Đặt (Mẫu 02)",
                    new object[]
                    {
                        new { key = "dueDate", label = "Ngày thực hiện", type = "date" },
                        new { key = "task", label = "Nội dung & Tài sản", type = "text" },
                        new { key = "assignee", label = "Đơn vị / Người nhận", type = "text" },
                        new { key = "location", label = "Vị trí lắp đặt", type = "text" },
                        new { key = "note", label = "Ghi chú / Người giao", type = "text" },
                        new { key = "status", label = "Trạng thái", type = "status", options = new[] { "Chờ duyệt", "Hoàn thành" } }
                    },
                    cascade.PmcCells,
                    ct);
            }

            if (cascade.MaintenanceCells != null)
            {
                await AppendItLedgerRowAsync(
                    "it-maintenance",
                    "IT_MAINTENANCE",
                    "IT: Bảo Trì, Bảo Hành (BTBH01/02)",
                    new object[]
                    {
                        new { key = "task", label = "Tên hệ thống / Thiết bị", type = "text" },
                        new { key = "mode", label = "Hình thức & Phương thức", type = "text" },
                        new { key = "dueDate", label = "Thời gian thực hiện", type = "date" },
                        new { key = "assignee", label = "Người thực hiện", type = "text" },
                        new { key = "status", label = "Kết quả", type = "status", options = new[] { "Đang thực hiện", "Chờ nghiệm thu", "Hoàn thành" } }
                    },
                    cascade.MaintenanceCells,
                    ct);
            }

            if (cascade.DeviceGateCells != null)
            {
                await AppendItLedgerRowAsync(
                    "it-device-gate",
                    "IT_DEVICE_GATE",
                    "IT: Mang Thiết Bị Vào/Ra (Mẫu 01/04)",
                    new object[]
                    {
                        new { key = "dueDate", label = "Ngày, giờ", type = "text" },
                        new { key = "assignee", label = "Người yêu cầu & Đơn vị", type = "text" },
                        new { key = "task", label = "Tên thiết bị & Serial", type = "text" },
                        new { key = "reason", label = "Lý do mang vào/ra", type = "text" },
                        new { key = "guard", label = "Xác nhận bảo vệ / IT", type = "text" },
                        new { key = "status", label = "Trạng thái", type = "status", options = new[] { "Chờ duyệt", "Đã cho phép", "Đã thu hồi/trả", "Hoàn thành" } }
                    },
                    cascade.DeviceGateCells,
                    ct);
            }

            if (cascade.TriggeredLedgers.Contains("PMC_SERVER_ROOM"))
            {
                await AppendItLedgerRowAsync(
                    "it-pmc-server-room",
                    "PMC_SERVER_ROOM",
                    "IT: Nhật Ký Phòng Máy Chủ (PMC-01)",
                    new object[]
                    {
                        new { key = "dueDate", label = "Ngày/Giờ kiểm tra", type = "text" },
                        new { key = "assignee", label = "Cán bộ vào/kiểm tra", type = "text" },
                        new { key = "task", label = "Mục đích / Nội dung", type = "text" },
                        new { key = "temp", label = "Nhiệt độ / Độ ẩm", type = "text" },
                        new { key = "status", label = "Trạng thái hệ thống", type = "status", options = new[] { "Bình thường", "Cảnh báo nhẹ", "Đang xử lý", "Hoàn thành" } }
                    },
                    new Dictionary<string, string>
                    {
                        ["dueDate"] = cascade.Timestamp,
                        ["assignee"] = req?.PerformedBy ?? "Cán bộ QLVH CNTT",
                        ["task"] = $"[{cascade.CorrelationId}] {req?.EventType}: {asset.AssetCode} {asset.Name}",
                        ["temp"] = "21°C / 50%",
                        ["status"] = "Bình thường"
                    },
                    ct);
            }

            return Ok(new { asset, cascade });
        }

        private async Task AppendItLedgerRowAsync(
            string ledgerId,
            string kind,
            string title,
            object[] columns,
            Dictionary<string, string> cells,
            CancellationToken ct)
        {
            var existing = await FindPresetAsync("AEGIS_SMART_LEDGER", ledgerId, ct);
            var rows = new List<object>();
            if (existing != null)
            {
                try
                {
                    using var doc = JsonDocument.Parse(existing.SynonymsJson);
                    if (doc.RootElement.TryGetProperty("rows", out var existingRows) && existingRows.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var r in existingRows.EnumerateArray())
                        {
                            rows.Add(JsonSerializer.Deserialize<object>(r.GetRawText(), JsonOpts)!);
                        }
                    }
                }
                catch { /* start fresh if malformed */ }
            }

            rows.Insert(0, new { id = $"row-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}", cells });
            var payload = new
            {
                id = ledgerId,
                kind,
                title,
                groupName = "Vận hành IT & ISO 27001",
                columns,
                rows,
                updatedAt = DateTimeOffset.UtcNow.ToString("O")
            };
            await _ledger.SaveLedgerJsonAsync(_tenant.CurrentTenantId, ledgerId, title, JsonSerializer.Serialize(payload), ct);
        }

        [HttpGet("audit-export")]
        [AllowAnonymous]
        public async Task<IActionResult> ExportAuditPackage(CancellationToken ct)
        {
            var overviewResult = await GetOverview("PGD", ct) as OkObjectResult;
            string json = JsonSerializer.Serialize(overviewResult?.Value, JsonOpts);
            string seal = IsmsGovernanceHelper.ComputeSha256Seal(json);
            return Ok(new { exportedAt = DateTimeOffset.UtcNow, sha256Seal = seal, package = overviewResult?.Value });
        }

        private async Task<IActionResult?> ValidateCallerTotpIfEnabledAsync(string? totpCode, CancellationToken ct)
        {
            string email = User?.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
            string userId = User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? User?.FindFirstValue("sub") ?? string.Empty;
            string key = !string.IsNullOrWhiteSpace(email) ? email.ToLowerInvariant()
                : (!string.IsNullOrWhiteSpace(userId) ? userId : $"tenant-{_tenant.CurrentTenantId}");

            var totpRow = await _db.TenantCoordinatePresets.FirstOrDefaultAsync(
                p => p.TenantId == _tenant.CurrentTenantId && p.CoordinateType == TotpType && p.PresetCode == key, ct);
            if (totpRow == null) return null;

            bool enabled = totpRow.SynonymsJson.Contains("\"Enabled\":true", StringComparison.OrdinalIgnoreCase);
            if (!enabled) return null;

            using var doc = JsonDocument.Parse(totpRow.SynonymsJson);
            string enc = doc.RootElement.TryGetProperty("EncryptedSecret", out var p) ? p.GetString() ?? "" : "";
            string secret = ApiKeyEncryptionHelper.Decrypt(enc, TotpMasterSecret);
            if (string.IsNullOrWhiteSpace(totpCode) || !TotpSecurityHelper.ValidateTotpCode(secret, totpCode.Trim()))
            {
                return StatusCode(403, new { requiresTotp = true, error = "Phê duyệt ISMS yêu cầu mã Authenticator (2FA) 6 chữ số hợp lệ." });
            }
            return null;
        }

        private Task<TenantCoordinatePreset?> FindPresetAsync(string coordType, string code, CancellationToken ct)
            => _db.TenantCoordinatePresets.FirstOrDefaultAsync(
                p => p.TenantId == _tenant.CurrentTenantId && p.CoordinateType == coordType && p.PresetCode == code, ct);

        private async Task UpsertPresetAsync<T>(string coordType, string domain, string code, string label, T data, CancellationToken ct)
        {
            var existing = await FindPresetAsync(coordType, code, ct);
            string json = JsonSerializer.Serialize(data, JsonOpts);
            if (existing != null)
            {
                existing.PresetLabel = label;
                existing.SynonymsJson = json;
            }
            else
            {
                _db.TenantCoordinatePresets.Add(new TenantCoordinatePreset
                {
                    TenantId = _tenant.CurrentTenantId,
                    DomainCode = domain,
                    CoordinateType = coordType,
                    PresetCode = code,
                    PresetLabel = label,
                    SynonymsJson = json,
                    DisplayOrder = 1
                });
            }
            await _db.SaveChangesAsync(ct);
        }

        private async Task SyncIsmsTaskToLedgerAsync(string ledgerId, string title, string owner, string dueDate, string note, CancellationToken ct)
        {
            var payload = new
            {
                id = ledgerId,
                kind = "WORK_KPI",
                title,
                groupName = "ISMS ISO 27001:2022",
                columns = new object[]
                {
                    new { key = "task", label = "Đầu việc / Nhiệm vụ", type = "text" },
                    new { key = "assignee", label = "Người phụ trách", type = "text" },
                    new { key = "dueDate", label = "Hạn chót", type = "date" },
                    new { key = "status", label = "Trạng thái", type = "status", options = new[] { "Chờ làm", "Đang làm", "Chờ duyệt", "Hoàn thành" } },
                    new { key = "progress", label = "Tiến độ (%)", type = "percent" }
                },
                rows = new[]
                {
                    new
                    {
                        id = "r1",
                        cells = new Dictionary<string, string>
                        {
                            ["task"] = note,
                            ["assignee"] = string.IsNullOrWhiteSpace(owner) ? "CISO / Quản trị ATTT" : owner,
                            ["dueDate"] = dueDate,
                            ["status"] = "Đang làm",
                            ["progress"] = "25"
                        }
                    }
                },
                updatedAt = DateTimeOffset.UtcNow.ToString("O")
            };
            await _ledger.SaveLedgerJsonAsync(_tenant.CurrentTenantId, ledgerId, title, JsonSerializer.Serialize(payload), ct);
        }

        private static List<T> DeserializeList<T>(IEnumerable<TenantCoordinatePreset> rows)
        {
            var list = new List<T>();
            foreach (var r in rows)
            {
                try
                {
                    var item = JsonSerializer.Deserialize<T>(r.SynonymsJson, JsonOpts);
                    if (item != null) list.Add(item);
                }
                catch { /* skip invalid */ }
            }
            return list;
        }

        // ── 100% DB-Driven Dynamic Ledger Template Registry (Camera, PCCC, ATM/POS...) ──

        [HttpGet("ledger-templates")]
        [AllowAnonymous]
        public async Task<IActionResult> ListDynamicLedgerTemplates(CancellationToken ct)
        {
            var rows = await _db.DynamicLedgerTemplates
                .AsNoTracking()
                .Where(t => t.IsActive && (t.TenantId == Guid.Empty || t.TenantId == _tenant.CurrentTenantId))
                .OrderBy(t => t.CategoryGroup)
                .ThenBy(t => t.TemplateCode)
                .ToListAsync(ct);

            if (rows.Count == 0)
            {
                return Ok(DynamicLedgerRegistryHelper.GetBuiltInOperationsLedgerTemplates(_tenant.CurrentTenantId));
            }
            return Ok(rows);
        }

        [HttpPost("ledger-templates")]
        [AllowAnonymous]
        public async Task<IActionResult> UpsertDynamicLedgerTemplate([FromBody] Aegis.Domain.Entities.DynamicLedgerTemplate input, CancellationToken ct)
        {
            var normalized = DynamicLedgerRegistryHelper.NormalizeCustomTemplate(_tenant.CurrentTenantId, input);
            var existing = await _db.DynamicLedgerTemplates
                .FirstOrDefaultAsync(t => t.TenantId == _tenant.CurrentTenantId && t.TemplateCode == normalized.TemplateCode, ct);

            if (existing == null)
            {
                _db.DynamicLedgerTemplates.Add(normalized);
                await _db.SaveChangesAsync(ct);
                return Ok(normalized);
            }

            existing.CategoryGroup = normalized.CategoryGroup;
            existing.Title = normalized.Title;
            existing.Emoji = normalized.Emoji;
            existing.IsItOrIsoIsolated = normalized.IsItOrIsoIsolated;
            existing.DefaultCadence = normalized.DefaultCadence;
            existing.ColumnsJson = normalized.ColumnsJson;
            existing.SampleRowsJson = normalized.SampleRowsJson;
            existing.AutoIncidentOnError = normalized.AutoIncidentOnError;
            existing.IsActive = true;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
            return Ok(existing);
        }

        [HttpPost("ledger-templates/seed-ops")]
        [AllowAnonymous]
        public async Task<IActionResult> SeedOperationsLedgerTemplates(CancellationToken ct)
        {
            var builtIns = DynamicLedgerRegistryHelper.GetBuiltInOperationsLedgerTemplates(_tenant.CurrentTenantId);
            var existingCodes = await _db.DynamicLedgerTemplates
                .Where(t => t.TenantId == _tenant.CurrentTenantId)
                .Select(t => t.TemplateCode)
                .ToListAsync(ct);

            var added = 0;
            foreach (var tpl in builtIns)
            {
                if (!existingCodes.Contains(tpl.TemplateCode))
                {
                    _db.DynamicLedgerTemplates.Add(tpl);
                    added++;
                }
            }
            if (added > 0) await _db.SaveChangesAsync(ct);

            // Also materialize each template as a Unified Information Asset (SubType = DYNAMIC_LEDGER)
            var existingAssetCodes = await _db.IsmsAssets
                .Where(a => a.TenantId == _tenant.CurrentTenantId && a.SubType == "DYNAMIC_LEDGER")
                .Select(a => a.AssetCode)
                .ToListAsync(ct);
            var assetsAdded = 0;
            foreach (var tpl in builtIns)
            {
                if (!existingAssetCodes.Contains(tpl.TemplateCode))
                {
                    var asset = DynamicLedgerRegistryHelper.BuildDynamicLedgerInformationAsset(_tenant.CurrentTenantId,
                        new DynamicLedgerRegistryHelper.LedgerAssetRegistrationInput(
                            tpl.TemplateCode, tpl.Title, tpl.CategoryGroup, "ORG",
                            tpl.IsItOrIsoIsolated ? "CONFIDENTIAL" : "INTERNAL",
                            "Phòng CNTT & Vận hành", "Cán bộ trực", "KSV / Trưởng phòng",
                            "MAKER_CHECKER_PUBLISHER", tpl.TemplateCode, tpl.DefaultCadence, tpl.ColumnsJson, tpl.SampleRowsJson));
                    _db.IsmsAssets.Add(asset);
                    assetsAdded++;
                }
            }
            if (assetsAdded > 0) await _db.SaveChangesAsync(ct);

            return Ok(new { addedCount = added, assetsRegistered = assetsAdded, totalTemplates = builtIns.Count });
        }

        [HttpGet("ledger-assets")]
        [AllowAnonymous]
        public async Task<IActionResult> ListDynamicLedgerInformationAssets(CancellationToken ct)
        {
            var rows = await _db.IsmsAssets
                .AsNoTracking()
                .Where(a => a.TenantId == _tenant.CurrentTenantId && a.AssetType == "INFORMATION" && a.SubType == "DYNAMIC_LEDGER")
                .OrderBy(a => a.AssetCode)
                .ToListAsync(ct);
            return Ok(rows);
        }

        [HttpPost("ledger-assets/register")]
        [AllowAnonymous]
        public async Task<IActionResult> RegisterDynamicLedgerAsInformationAsset([FromBody] DynamicLedgerRegistryHelper.LedgerAssetRegistrationInput input, CancellationToken ct)
        {
            var built = DynamicLedgerRegistryHelper.BuildDynamicLedgerInformationAsset(_tenant.CurrentTenantId, input);
            var existing = await _db.IsmsAssets
                .FirstOrDefaultAsync(a => a.TenantId == _tenant.CurrentTenantId && a.AssetCode == built.AssetCode && a.SubType == "DYNAMIC_LEDGER", ct);

            if (existing == null)
            {
                _db.IsmsAssets.Add(built);
                await _db.SaveChangesAsync(ct);
                return Ok(built);
            }

            existing.OrgTier = built.OrgTier;
            existing.Name = built.Name;
            existing.Classification = built.Classification;
            existing.OwnerUnit = built.OwnerUnit;
            existing.Custodian = built.Custodian;
            existing.ControlNote = built.ControlNote;
            existing.AttributesJson = built.AttributesJson;
            existing.AuditSeal = built.AuditSeal;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
            return Ok(existing);
        }
    }
}
