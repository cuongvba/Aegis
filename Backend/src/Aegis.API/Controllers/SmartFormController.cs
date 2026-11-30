using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Aegis.Application.Interfaces;
using Aegis.Domain.Entities;
using Aegis.Domain.Security;
using Aegis.Infrastructure.Data;
using Aegis.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aegis.API.Controllers;

/// <summary>
/// Aegis SmartForm OS Controller:
/// Dynamic DOCX/XLSX/HTML templates, 1-Tap NFC/QR CCCD Customer Intake,
/// Flexible Document Taxonomy Tree (Information Assets), Inspection Checklists -> Defects,
/// and OU / Group / Role 8-bit CRUDAPIE Governance.
/// </summary>
[ApiController]
[Route("api/smart-form")]
[AllowAnonymous]
public class SmartFormController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private readonly AegisDbContext _db;
    private readonly ITenantContext _tenant;

    public SmartFormController(AegisDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    [HttpPost("seed-defaults")]
    public async Task<IActionResult> SeedDefaults(CancellationToken ct)
    {
        var tid = _tenant.CurrentTenantId;
        var added = 0;

        var allNodes = SmartFormEngineHelper.GetDefaultTaxonomyNodes(tid)
            .Concat(SmartFormDataBridgeHelper.GetMultiBranchTaxonomyNodes(tid));
        foreach (var node in allNodes)
        {
            if (!await _db.DocumentTaxonomyNodes.AnyAsync(n => n.TenantId == tid && n.NodeCode == node.NodeCode, ct))
            {
                _db.DocumentTaxonomyNodes.Add(node);
                added++;
            }
        }
        foreach (var alias in SmartFormHtml5Transpiler.GetDefaultAliasCatalog(tid))
        {
            if (!await _db.VariableAliasMappings.AnyAsync(a => a.TenantId == tid && a.AliasName == alias.AliasName, ct))
            {
                _db.VariableAliasMappings.Add(alias);
                added++;
            }
        }
        foreach (var chk in SmartFormEngineHelper.GetDefaultInspectionChecklists(tid))
        {
            if (!await _db.InspectionChecklistTemplates.AnyAsync(c => c.TenantId == tid && c.ChecklistCode == chk.ChecklistCode, ct))
            {
                _db.InspectionChecklistTemplates.Add(chk);
                added++;
            }
        }
        foreach (var tpl in SmartFormEngineHelper.GetDefaultSmartFormTemplates(tid))
        {
            if (!await _db.SmartFormTemplates.AnyAsync(t => t.TenantId == tid && t.TemplateCode == tpl.TemplateCode, ct))
            {
                _db.SmartFormTemplates.Add(tpl);
                added++;
            }
        }
        if (added > 0) await _db.SaveChangesAsync(ct);

        return Ok(new { addedCount = added });
    }

    [HttpGet("templates")]
    public async Task<IActionResult> ListTemplates(CancellationToken ct)
    {
        var rows = await _db.SmartFormTemplates
            .AsNoTracking()
            .Where(t => t.IsActive && (t.TenantId == Guid.Empty || t.TenantId == _tenant.CurrentTenantId))
            .OrderBy(t => t.DocSubType)
            .ToListAsync(ct);
        if (rows.Count == 0)
            return Ok(SmartFormEngineHelper.GetDefaultSmartFormTemplates(_tenant.CurrentTenantId));
        return Ok(rows);
    }

    [HttpPost("templates")]
    public async Task<IActionResult> UpsertTemplate([FromBody] SmartFormTemplate input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.TemplateCode))
            return BadRequest(new { message = "TemplateCode is required." });

        var tid = _tenant.CurrentTenantId;
        var code = input.TemplateCode.Trim().ToUpperInvariant();
        var existing = await _db.SmartFormTemplates.FirstOrDefaultAsync(t => t.TenantId == tid && t.TemplateCode == code, ct);
        if (existing == null)
        {
            input.Id = Guid.NewGuid();
            input.TenantId = tid;
            input.TemplateCode = code;
            _db.SmartFormTemplates.Add(input);
            await _db.SaveChangesAsync(ct);
            return Ok(input);
        }

        existing.DocSubType = input.DocSubType;
        existing.Name = input.Name;
        existing.OutputFormat = input.OutputFormat;
        existing.BodyTemplate = input.BodyTemplate;
        existing.BindingSchemaJson = input.BindingSchemaJson;
        existing.DynamicTablesJson = input.DynamicTablesJson;
        existing.DefaultApprovalMode = input.DefaultApprovalMode;
        existing.DefaultPolicyCode = input.DefaultPolicyCode;
        existing.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(existing);
    }

    [HttpGet("taxonomy")]
    public async Task<IActionResult> ListTaxonomy(CancellationToken ct)
    {
        var rows = await _db.DocumentTaxonomyNodes
            .AsNoTracking()
            .Where(n => n.TenantId == Guid.Empty || n.TenantId == _tenant.CurrentTenantId)
            .OrderBy(n => n.DisplayOrder)
            .ToListAsync(ct);
        if (rows.Count == 0)
            return Ok(SmartFormEngineHelper.GetDefaultTaxonomyNodes(_tenant.CurrentTenantId));
        return Ok(rows);
    }

    [HttpPost("taxonomy")]
    public async Task<IActionResult> SaveTaxonomyNode([FromBody] DocumentTaxonomyNode node, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(node.NodeCode))
            return BadRequest(new { message = "NodeCode is required." });
        var tid = _tenant.CurrentTenantId;
        var code = node.NodeCode.Trim().ToUpperInvariant();
        var existing = await _db.DocumentTaxonomyNodes.FirstOrDefaultAsync(n => n.TenantId == tid && n.NodeCode == code, ct);
        if (existing == null)
        {
            node.Id = Guid.NewGuid();
            node.TenantId = tid;
            node.NodeCode = code;
            _db.DocumentTaxonomyNodes.Add(node);
            await _db.SaveChangesAsync(ct);
            return Ok(node);
        }
        existing.DisplayName = node.DisplayName;
        existing.ParentNodeCode = node.ParentNodeCode;
        existing.AllowedChildCodesJson = node.AllowedChildCodesJson;
        existing.DefaultPolicyCode = node.DefaultPolicyCode;
        existing.DefaultInspectionCode = node.DefaultInspectionCode;
        existing.OrgTierScope = node.OrgTierScope;
        existing.DisplayOrder = node.DisplayOrder;
        await _db.SaveChangesAsync(ct);
        return Ok(existing);
    }

    public sealed record NfcParseRequest(string RawPayload, string? OrgTier);

    [HttpPost("nfc-cccd/parse")]
    public async Task<IActionResult> ParseNfcCccd([FromBody] NfcParseRequest req, CancellationToken ct)
    {
        try
        {
            var profile = SmartFormEngineHelper.ParseCccdNfcOrQr(req.RawPayload);
            var asset = SmartFormEngineHelper.BuildCustomerInformationAsset(_tenant.CurrentTenantId, profile, req.OrgTier ?? "TRAN_OFFICE");
            var existing = await _db.IsmsAssets.FirstOrDefaultAsync(a => a.TenantId == _tenant.CurrentTenantId && a.AssetCode == asset.AssetCode, ct);
            if (existing == null)
            {
                _db.IsmsAssets.Add(asset);
                await _db.SaveChangesAsync(ct);
                return Ok(new { profile, asset });
            }
            existing.Name = asset.Name;
            existing.Location = asset.Location;
            existing.AttributesJson = asset.AttributesJson;
            existing.AuditSeal = asset.AuditSeal;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
            return Ok(new { profile, asset = existing });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    public sealed record RenderRequest(
        string TemplateCode,
        string? OutputFormat,
        Dictionary<string, string>? Variables,
        Dictionary<string, List<Dictionary<string, string>>>? Tables,
        bool SaveAuditTrail = false,
        string? CustomerAssetCode = null);

    [HttpPost("render")]
    public async Task<IActionResult> RenderDocument([FromBody] RenderRequest req, CancellationToken ct)
    {
        var tpl = await _db.SmartFormTemplates.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TemplateCode == req.TemplateCode && (t.TenantId == Guid.Empty || t.TenantId == _tenant.CurrentTenantId), ct)
            ?? SmartFormEngineHelper.GetDefaultSmartFormTemplates(_tenant.CurrentTenantId).First();

        var html = SmartFormEngineHelper.RenderHtml(tpl.BodyTemplate, req.Variables ?? new(), req.Tables);

        if (req.SaveAuditTrail || !string.IsNullOrWhiteSpace(req.CustomerAssetCode))
        {
            var tid = _tenant.CurrentTenantId;
            var rndCode = $"DOC-RND-{DateTime.UtcNow:yyyyMMddHHmm}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
            var docAsset = new IsmsUnifiedAsset
            {
                TenantId = tid,
                AssetCode = rndCode,
                Name = $"{tpl.Name} ({req.OutputFormat ?? "HTML"})",
                AssetType = "INFORMATION",
                SubType = tpl.DocSubType,
                OrgTier = "BR_L1",
                MaterializedPath = $"/SMARTFORM/RENDER/{tpl.TemplateCode}/{rndCode}",
                Status = "ACTIVE",
                AttributesJson = JsonSerializer.Serialize(new { tpl.TemplateCode, req.OutputFormat, req.Variables, req.Tables }, JsonOpts),
                UpdatedAt = DateTimeOffset.UtcNow
            };
            _db.IsmsAssets.Add(docAsset);

            if (!string.IsNullOrWhiteSpace(req.CustomerAssetCode))
            {
                var cust = await _db.IsmsAssets.AsNoTracking().FirstOrDefaultAsync(a => a.TenantId == tid && a.AssetCode == req.CustomerAssetCode, ct);
                if (cust != null)
                {
                    _db.IsmsAssetRelations.Add(new IsmsAssetRelation
                    {
                        TenantId = tid,
                        SourceAssetId = docAsset.Id,
                        TargetAssetId = cust.Id,
                        RelationType = "GENERATED_FOR_CUSTOMER"
                    });
                }
            }
            await _db.SaveChangesAsync(ct);
        }

        if (string.Equals(req.OutputFormat, "DOCX", StringComparison.OrdinalIgnoreCase))
        {
            var docxTables = (req.Tables ?? new()).Select(kv => new DynamicTableData(
                kv.Key,
                kv.Value.FirstOrDefault()?.Keys.ToList() ?? new List<string>(),
                kv.Value)).ToList();
            var bytes = SmartFormEngineHelper.RenderDocxBytes(tpl.Name, html, docxTables);
            return File(bytes, "application/vnd.openxmlformats-officedocument.wordprocessingml.document", $"{tpl.TemplateCode}.docx");
        }

        return Ok(new { templateCode = tpl.TemplateCode, docSubType = tpl.DocSubType, html });
    }

    public sealed record CreateDocAssetRequest(
        string Title,
        string DocSubType,
        string? ParentPath,
        string? OrgTier,
        string? Custodian,
        string? Supervisor,
        string? PolicyCode,
        string? MergedContentHtml);

    [HttpGet("documents")]
    public async Task<IActionResult> ListDocuments([FromQuery] string? pathPrefix, CancellationToken ct)
    {
        var query = _db.IsmsAssets.AsNoTracking()
            .Where(a => a.TenantId == _tenant.CurrentTenantId && a.AssetType == "INFORMATION");
        if (!string.IsNullOrWhiteSpace(pathPrefix))
            query = query.Where(a => a.MaterializedPath.StartsWith(pathPrefix));
        return Ok(await query.OrderByDescending(a => a.UpdatedAt).Take(100).ToListAsync(ct));
    }

    [HttpPost("documents")]
    public async Task<IActionResult> CreateDocumentAsAsset([FromBody] CreateDocAssetRequest req, CancellationToken ct)
    {
        var docCode = $"DOC-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var parent = string.IsNullOrWhiteSpace(req.ParentPath) ? "/DOMAIN" : req.ParentPath.TrimEnd('/');
        var asset = DynamicLedgerRegistryHelper.BuildDynamicLedgerInformationAsset(
            _tenant.CurrentTenantId,
            new DynamicLedgerRegistryHelper.LedgerAssetRegistrationInput(
                LedgerCode: docCode,
                Title: req.Title,
                CategoryGroup: req.DocSubType,
                OrgTier: req.OrgTier ?? "BR_L1",
                Classification: "CONFIDENTIAL",
                OwnerUnit: req.OrgTier ?? "BR_L1",
                Custodian: req.Custodian ?? "GDV-01",
                Supervisor: req.Supervisor ?? "KSV-01",
                ApprovalMode: "MAKER_CHECKER_PUBLISHER",
                PolicyCode: req.PolicyCode ?? req.DocSubType,
                DefaultCadence: "AD_HOC",
                ColumnsJson: "[]",
                SampleRowsJson: "[]"));
        asset.SubType = req.DocSubType.ToUpperInvariant();
        asset.MaterializedPath = $"{parent}/{docCode}";
        _db.IsmsAssets.Add(asset);
        await _db.SaveChangesAsync(ct);
        return Ok(asset);
    }

    [HttpGet("inspections")]
    public async Task<IActionResult> ListInspections(CancellationToken ct)
    {
        var checklists = await _db.InspectionChecklistTemplates.AsNoTracking()
            .Where(c => c.TenantId == Guid.Empty || c.TenantId == _tenant.CurrentTenantId)
            .ToListAsync(ct);
        if (checklists.Count == 0)
            checklists = SmartFormEngineHelper.GetDefaultInspectionChecklists(_tenant.CurrentTenantId).ToList();

        var defects = await _db.DocumentDefectRecords.AsNoTracking()
            .Where(d => d.TenantId == _tenant.CurrentTenantId)
            .OrderByDescending(d => d.CreatedAt)
            .Take(100)
            .ToListAsync(ct);

        return Ok(new { checklists, defects });
    }

    public sealed record InspectDocRequest(
        string ChecklistCode,
        List<InspectionSubmissionItem> Items,
        string? ReportedBy,
        string? AssignedOuOrGroup);

    [HttpPost("documents/{assetId:guid}/inspect")]
    public async Task<IActionResult> InspectDocument(Guid assetId, [FromBody] InspectDocRequest req, CancellationToken ct)
    {
        var chk = await _db.InspectionChecklistTemplates.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ChecklistCode == req.ChecklistCode && (c.TenantId == Guid.Empty || c.TenantId == _tenant.CurrentTenantId), ct)
            ?? SmartFormEngineHelper.GetDefaultInspectionChecklists(_tenant.CurrentTenantId).First();

        var criteria = JsonSerializer.Deserialize<List<InspectionCriterionDef>>(chk.CriteriaJson, JsonOpts) ?? new();
        var (passedCritical, defects) = SmartFormEngineHelper.EvaluateInspection(
            _tenant.CurrentTenantId,
            assetId,
            chk.ChecklistCode,
            criteria,
            req.Items ?? new(),
            req.ReportedBy ?? "KSV-01",
            req.AssignedOuOrGroup ?? "ou:PGD_01");

        if (defects.Count > 0)
        {
            _db.DocumentDefectRecords.AddRange(defects);
            await _db.SaveChangesAsync(ct);
        }

        return Ok(new { passedCritical, defectCount = defects.Count, defects });
    }

    public sealed record CheckOuGroupPermissionRequest(
        Dictionary<string, string> PolicyMap,
        string? CallerOu,
        List<string>? CallerGroups,
        string? CallerRole,
        string? CallerUserId,
        bool IsApprovedLocked);

    [HttpPost("permissions/check")]
    public IActionResult CheckOuGroupCrudapie([FromBody] CheckOuGroupPermissionRequest req)
    {
        var effective = SmartFormEngineHelper.ResolveDocumentOuGroupCrudapie(
            req.PolicyMap ?? new(),
            req.CallerOu,
            req.CallerGroups,
            req.CallerRole,
            req.CallerUserId,
            req.IsApprovedLocked);

        var mask = SmartFormEngineHelper.ToCrudapieFlagString(effective);
        var actions = mask.Select(c => c.ToString()).ToArray();
        return Ok(new
        {
            effectiveFlags = mask,
            effectiveMask = mask,
            allowedActions = actions,
            canCreate = effective.HasFlag(CrudapPermission.Create),
            canApprove = effective.HasFlag(CrudapPermission.Approve),
            canPublish = effective.HasFlag(CrudapPermission.Publish),
            isApprovedLocked = req.IsApprovedLocked
        });
    }

    // ── SmartForm OS v2.0: HTML5 Canonical IR, 4-Source Context, CSV/XLSX Bridge & Lifecycle ──

    public sealed record TranspileHtml5Request(string LegacyTemplate);

    [HttpPost("transpile-html5")]
    public async Task<IActionResult> TranspileToHtml5([FromBody] TranspileHtml5Request req, CancellationToken ct)
    {
        var aliases = await _db.VariableAliasMappings.AsNoTracking()
            .Where(a => a.IsActive && (a.TenantId == Guid.Empty || a.TenantId == _tenant.CurrentTenantId))
            .ToListAsync(ct);
        if (aliases.Count == 0)
            aliases = SmartFormHtml5Transpiler.GetDefaultAliasCatalog(_tenant.CurrentTenantId).ToList();

        var html5Ir = SmartFormHtml5Transpiler.TranspileToHtml5Ir(req.LegacyTemplate, aliases);
        return Ok(new { html5Ir, aliasCount = aliases.Count });
    }

    public sealed record RenderV2Request(
        string? Html5Ir,
        string? OutputFormat,
        Dictionary<string, string>? Variables,
        Dictionary<string, List<Dictionary<string, string>>>? Tables,
        string? SheetTitle,
        List<string>? Headers,
        List<string>? SumColumns);

    [HttpPost("render-v2")]
    public IActionResult RenderV2([FromBody] RenderV2Request req)
    {
        if (string.Equals(req.OutputFormat, "XLSX", StringComparison.OrdinalIgnoreCase))
        {
            var firstTable = req.Tables?.Values.FirstOrDefault() ?? new List<Dictionary<string, string>>();
            var headers = req.Headers != null && req.Headers.Count > 0
                ? req.Headers
                : (firstTable.FirstOrDefault()?.Keys.ToList() ?? new List<string> { "STT", "Chỉ tiêu", "Đầu năm", "Cuối năm", "Tăng/Giảm" });
            var bytes = SmartFormHtml5Transpiler.RenderXlsxBytes(
                req.SheetTitle ?? "SmartFormReport",
                headers,
                firstTable,
                req.SumColumns);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{req.SheetTitle ?? "SmartFormReport"}.xlsx");
        }

        var renderedHtml = SmartFormHtml5Transpiler.RenderHtml5Ir(
            req.Html5Ir ?? string.Empty,
            req.Variables ?? new(),
            req.Tables);
        return Ok(new { html = renderedHtml });
    }

    public sealed record ResolveContextRequest(
        Guid? OrgUnitId,
        string? PartnerCode,
        string? CustomerAssetCode,
        string? MakerEmail,
        string? CheckerEmail);

    [HttpPost("context/resolve")]
    public async Task<IActionResult> ResolveFourSourceContext([FromBody] ResolveContextRequest req, CancellationToken ct)
    {
        var tid = _tenant.CurrentTenantId;
        var org = req.OrgUnitId.HasValue
            ? await _db.OrganizationUnits.AsNoTracking().FirstOrDefaultAsync(o => o.Id == req.OrgUnitId.Value && o.TenantId == tid, ct)
            : await _db.OrganizationUnits.AsNoTracking().FirstOrDefaultAsync(o => o.TenantId == tid, ct);

        var partner = !string.IsNullOrWhiteSpace(req.PartnerCode)
            ? await _db.PartnerAgreements.AsNoTracking().FirstOrDefaultAsync(p => p.AgreementCode == req.PartnerCode && p.TenantId == tid, ct)
            : await _db.PartnerAgreements.AsNoTracking().FirstOrDefaultAsync(p => p.TenantId == tid, ct);

        var customer = !string.IsNullOrWhiteSpace(req.CustomerAssetCode)
            ? await _db.IsmsAssets.AsNoTracking().FirstOrDefaultAsync(a => a.AssetCode == req.CustomerAssetCode && a.TenantId == tid, ct)
            : null;

        var maker = !string.IsNullOrWhiteSpace(req.MakerEmail)
            ? await _db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(u => u.Email == req.MakerEmail && u.TenantId == tid, ct)
            : null;
        var checker = !string.IsNullOrWhiteSpace(req.CheckerEmail)
            ? await _db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(u => u.Email == req.CheckerEmail && u.TenantId == tid, ct)
            : null;

        var context = SmartFormDataBridgeHelper.BuildFourSourceContext(org, partner, customer, maker, checker);
        return Ok(new { fieldCount = context.Count, context });
    }

    public sealed record ProfileCsvRequest(string CsvContent);

    [HttpPost("data-bridge/profile-csv")]
    public async Task<IActionResult> ProfileCsv([FromBody] ProfileCsvRequest req, CancellationToken ct)
    {
        var aliases = await _db.VariableAliasMappings.AsNoTracking()
            .Where(a => a.IsActive && (a.TenantId == Guid.Empty || a.TenantId == _tenant.CurrentTenantId))
            .ToListAsync(ct);
        var profile = SmartFormDataBridgeHelper.ProfileCsvContent(req.CsvContent, aliases.Count > 0 ? aliases : null);
        return Ok(profile);
    }

    [HttpPost("data-bridge/upload")]
    public async Task<IActionResult> UploadXlsxOrCsv([FromForm] Microsoft.AspNetCore.Http.IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "File is empty." });

        var aliases = await _db.VariableAliasMappings.AsNoTracking()
            .Where(a => a.IsActive && (a.TenantId == Guid.Empty || a.TenantId == _tenant.CurrentTenantId))
            .ToListAsync(ct);
        using var stream = file.OpenReadStream();
        var profiled = SmartFormDataBridgeHelper.ProfileUploadedFile(stream, file.FileName, aliases.Count > 0 ? aliases : null);
        return Ok(profiled);
    }

    public sealed record IngestCsvRequest(string ProfileCode, string TargetSubType, string? OrgTier, string CsvContent);

    [HttpPost("data-bridge/ingest")]
    public async Task<IActionResult> IngestCsvData([FromBody] IngestCsvRequest req, CancellationToken ct)
    {
        var tid = _tenant.CurrentTenantId;
        var aliases = await _db.VariableAliasMappings.AsNoTracking()
            .Where(a => a.IsActive && (a.TenantId == Guid.Empty || a.TenantId == tid))
            .ToListAsync(ct);
        var profiled = SmartFormDataBridgeHelper.ProfileCsvContent(req.CsvContent, aliases.Count > 0 ? aliases : null);
        var (assets, tableRows) = SmartFormDataBridgeHelper.MaterializeMappedData(
            tid,
            req.TargetSubType ?? "CUSTOMER_PROFILE",
            req.OrgTier ?? "BR_L1",
            profiled.Suggestions,
            profiled.SampleRows);

        // 1. Intra-file deduplication by AssetCode (keep latest row in file)
        var deduped = assets
            .GroupBy(a => a.AssetCode, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.Last())
            .ToList();
        int duplicateInFileCount = assets.Count - deduped.Count;
        int insertedCount = 0;
        int updatedCount = 0;

        foreach (var asset in deduped)
        {
            var existing = await _db.IsmsAssets.FirstOrDefaultAsync(a => a.TenantId == tid && a.AssetCode == asset.AssetCode, ct);
            if (existing == null)
            {
                _db.IsmsAssets.Add(asset);
                insertedCount++;
            }
            else
            {
                existing.Name = asset.Name;
                existing.AttributesJson = asset.AttributesJson;
                existing.AuditSeal = asset.AuditSeal;
                existing.UpdatedAt = DateTimeOffset.UtcNow;
                updatedCount++;
            }
        }

        // 2. Persist reusable DATASET_SNAPSHOT for list/table rows
        string? datasetAssetCode = null;
        if (tableRows.Count > 0)
        {
            var dsAsset = SmartFormDataBridgeHelper.BuildDatasetSnapshotAsset(tid, req.ProfileCode, req.OrgTier ?? "BR_L1", tableRows);
            _db.IsmsAssets.Add(dsAsset);
            datasetAssetCode = dsAsset.AssetCode;
        }

        // 3. Upsert DataMappingProfile
        var existingProfile = await _db.DataMappingProfiles.FirstOrDefaultAsync(p => p.TenantId == tid && p.ProfileCode == req.ProfileCode, ct);
        if (existingProfile == null)
        {
            _db.DataMappingProfiles.Add(new DataMappingProfile
            {
                TenantId = tid,
                ProfileCode = req.ProfileCode,
                Name = req.ProfileCode,
                TargetSubType = req.TargetSubType ?? "CUSTOMER_PROFILE",
                HeaderSignatureHash = profiled.HeaderSignatureHash,
                ColumnMappingsJson = JsonSerializer.Serialize(profiled.Suggestions, JsonOpts)
            });
        }
        else
        {
            existingProfile.HeaderSignatureHash = profiled.HeaderSignatureHash;
            existingProfile.ColumnMappingsJson = JsonSerializer.Serialize(profiled.Suggestions, JsonOpts);
            existingProfile.UpdatedAt = DateTimeOffset.UtcNow;
        }
        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            upsertedAssets = insertedCount + updatedCount,
            insertedCount,
            updatedCount,
            duplicateInFileCount,
            datasetAssetCode,
            tableRowCount = tableRows.Count,
            tableRows,
            headerSignatureHash = profiled.HeaderSignatureHash
        });
    }

    public sealed record LifecycleRequest(string Action, string? Actor, string? Reason);

    [HttpPost("documents/{assetId:guid}/lifecycle")]
    public async Task<IActionResult> TransitionDocumentLifecycle(Guid assetId, [FromBody] LifecycleRequest req, CancellationToken ct)
    {
        var asset = await _db.IsmsAssets.FirstOrDefaultAsync(a => a.Id == assetId && a.TenantId == _tenant.CurrentTenantId, ct);
        if (asset == null) return NotFound(new { message = "Document asset not found." });

        var (allowed, newStatus, seal, note) = SmartFormDataBridgeHelper.ApplyLifecycleTransition(
            asset,
            req.Action,
            req.Actor ?? "KSV-01",
            req.Reason);
        if (!allowed) return BadRequest(new { message = note, currentStatus = newStatus });

        await _db.SaveChangesAsync(ct);
        return Ok(new { asset.Id, asset.AssetCode, status = newStatus, auditSeal = seal, note });
    }
}
