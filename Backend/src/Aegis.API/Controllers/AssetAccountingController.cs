using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Aegis.Application.Interfaces;
using Aegis.Domain.Entities;
using Aegis.Infrastructure.Data;
using Aegis.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aegis.API.Controllers;

[ApiController]
[Route("api/asset-accounting")]
[AllowAnonymous]
public class AssetAccountingController : ControllerBase
{
    private readonly AegisDbContext _db;
    private readonly ITenantContext _tenant;

    public AssetAccountingController(AegisDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public sealed record UpsertAssetFinancialRequest(
        string AssetCode,
        string? AssetName,
        string? UnitOfMeasure,
        decimal Quantity,
        string? CurrencyCode,
        decimal ExchangeRate,
        decimal OriginalCost,
        decimal FairMarketValue,
        decimal SalvageValue,
        string? DepreciationMethod,
        int UsefulLifeMonths,
        decimal TotalExpectedUnits,
        string? AccountingClass,
        string? GlAssetAccount,
        string? GlDeprAccount,
        string? GlExpenseAccount,
        string? CostCenterCode,
        string? SourceDocumentCode);

    [HttpGet("profiles")]
    public async Task<IActionResult> ListProfiles(CancellationToken ct)
    {
        var tid = _tenant.CurrentTenantId;
        var list = await _db.AssetFinancialProfiles.AsNoTracking()
            .Where(p => p.TenantId == tid)
            .OrderByDescending(p => p.UpdatedAt)
            .Take(100)
            .ToListAsync(ct);
        return Ok(list);
    }

    [HttpPost("profiles")]
    public async Task<IActionResult> UpsertProfile([FromBody] UpsertAssetFinancialRequest req, CancellationToken ct)
    {
        var tid = _tenant.CurrentTenantId;
        var code = req.AssetCode.Trim().ToUpperInvariant();
        var asset = await _db.IsmsAssets.FirstOrDefaultAsync(a => a.TenantId == tid && a.AssetCode == code, ct);
        if (asset == null)
        {
            asset = new IsmsUnifiedAsset
            {
                TenantId = tid,
                AssetCode = code,
                Name = req.AssetName ?? code,
                AssetType = "HARDWARE",
                SubType = req.AccountingClass ?? "FIXED_ASSET_TANGIBLE",
                OrgTier = req.CostCenterCode ?? "HO",
                OwnerUnit = req.CostCenterCode ?? "HO",
                Status = "ACTIVE"
            };
            _db.IsmsAssets.Add(asset);
        }

        var profile = await _db.AssetFinancialProfiles.FirstOrDefaultAsync(p => p.TenantId == tid && p.AssetCode == code, ct);
        var isNew = profile == null;
        if (profile == null)
        {
            profile = new AssetFinancialProfile
            {
                TenantId = tid,
                AssetId = asset.Id,
                AssetCode = code
            };
            _db.AssetFinancialProfiles.Add(profile);
        }

        profile.UnitOfMeasure = string.IsNullOrWhiteSpace(req.UnitOfMeasure) ? "Cái" : req.UnitOfMeasure;
        profile.Quantity = req.Quantity <= 0 ? 1m : req.Quantity;
        profile.AvailableQuantity = profile.Quantity;
        profile.CurrencyCode = string.IsNullOrWhiteSpace(req.CurrencyCode) ? "VND" : req.CurrencyCode.ToUpperInvariant();
        profile.ExchangeRate = req.ExchangeRate <= 0 ? 1m : req.ExchangeRate;
        profile.OriginalCost = req.OriginalCost;
        profile.NetBookValue = Math.Max(0m, req.OriginalCost - profile.AccumulatedDepreciation);
        profile.FairMarketValue = req.FairMarketValue > 0 ? req.FairMarketValue : req.OriginalCost;
        profile.SalvageValue = req.SalvageValue;
        profile.DepreciationMethod = string.IsNullOrWhiteSpace(req.DepreciationMethod) ? "STRAIGHT_LINE" : req.DepreciationMethod;
        profile.UsefulLifeMonths = req.UsefulLifeMonths <= 0 ? 60 : req.UsefulLifeMonths;
        profile.TotalExpectedUnits = req.TotalExpectedUnits;
        profile.AccountingClass = string.IsNullOrWhiteSpace(req.AccountingClass) ? "FIXED_ASSET_TANGIBLE" : req.AccountingClass;
        profile.GlAssetAccount = string.IsNullOrWhiteSpace(req.GlAssetAccount) ? "2113" : req.GlAssetAccount;
        profile.GlDeprAccount = string.IsNullOrWhiteSpace(req.GlDeprAccount) ? "2141" : req.GlDeprAccount;
        profile.GlExpenseAccount = string.IsNullOrWhiteSpace(req.GlExpenseAccount) ? "6424" : req.GlExpenseAccount;
        profile.CostCenterCode = string.IsNullOrWhiteSpace(req.CostCenterCode) ? "HO" : req.CostCenterCode;
        profile.UpdatedAt = DateTimeOffset.UtcNow;

        if (isNew && profile.OriginalCost > 0m)
        {
            var journals = AssetValuationAccountingEngine.GenerateJournalEntries(
                profile,
                "ASSET_ACQUIRED",
                profile.OriginalCost,
                req.SourceDocumentCode ?? $"ACQ-{code}");
            _db.AccountingJournalEntries.AddRange(journals);
        }

        await _db.SaveChangesAsync(ct);
        var smartFormVars = AssetValuationAccountingEngine.BuildAssetSmartFormVariables(asset, profile);
        return Ok(new { profile, smartFormVariables = smartFormVars });
    }

    public sealed record DepreciateRequest(decimal UnitsUsed, string? SourceDocumentCode);

    [HttpPost("profiles/{assetCode}/depreciate")]
    public async Task<IActionResult> DepreciateAsset(string assetCode, [FromBody] DepreciateRequest? req, CancellationToken ct)
    {
        var tid = _tenant.CurrentTenantId;
        var code = assetCode.Trim().ToUpperInvariant();
        var profile = await _db.AssetFinancialProfiles.FirstOrDefaultAsync(p => p.TenantId == tid && p.AssetCode == code, ct);
        if (profile == null) return NotFound(new { message = "AssetFinancialProfile not found." });

        var (periodDepr, newAcc, newNbv) = AssetValuationAccountingEngine.ApplyMonthlyDepreciation(profile, req?.UnitsUsed ?? 0m);
        var journals = AssetValuationAccountingEngine.GenerateJournalEntries(
            profile,
            "MONTHLY_DEPRECIATION",
            periodDepr,
            req?.SourceDocumentCode ?? $"DEPR-{DateTime.UtcNow:yyyyMM}");
        if (journals.Count > 0)
            _db.AccountingJournalEntries.AddRange(journals);

        await _db.SaveChangesAsync(ct);
        return Ok(new { assetCode = code, periodDepreciation = periodDepr, accumulatedDepreciation = newAcc, netBookValue = newNbv, journalsPosted = journals.Count });
    }

    public sealed record DisposeRequest(decimal DisposalProceeds, string? SourceDocumentCode);

    [HttpPost("profiles/{assetCode}/dispose")]
    public async Task<IActionResult> DisposeAsset(string assetCode, [FromBody] DisposeRequest? req, CancellationToken ct)
    {
        var tid = _tenant.CurrentTenantId;
        var code = assetCode.Trim().ToUpperInvariant();
        var profile = await _db.AssetFinancialProfiles.FirstOrDefaultAsync(p => p.TenantId == tid && p.AssetCode == code, ct);
        if (profile == null) return NotFound(new { message = "AssetFinancialProfile not found." });

        var journals = AssetValuationAccountingEngine.GenerateJournalEntries(
            profile,
            "ASSET_DISPOSAL",
            profile.OriginalCost,
            req?.SourceDocumentCode ?? $"DISP-{code}",
            disposalProceeds: req?.DisposalProceeds ?? 0m);
        _db.AccountingJournalEntries.AddRange(journals);

        profile.Quantity = 0m;
        profile.AvailableQuantity = 0m;
        profile.NetBookValue = 0m;
        profile.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(new { assetCode = code, journalsPosted = journals.Count, journals });
    }

    [HttpGet("journals")]
    public async Task<IActionResult> ListJournals(CancellationToken ct)
    {
        var tid = _tenant.CurrentTenantId;
        var list = await _db.AccountingJournalEntries.AsNoTracking()
            .Where(j => j.TenantId == tid)
            .OrderByDescending(j => j.PostedAt)
            .Take(200)
            .ToListAsync(ct);
        return Ok(list);
    }

    [HttpGet("journals/export-csv")]
    public async Task<IActionResult> ExportJournalsCsv(CancellationToken ct)
    {
        var tid = _tenant.CurrentTenantId;
        var list = await _db.AccountingJournalEntries.AsNoTracking()
            .Where(j => j.TenantId == tid)
            .OrderByDescending(j => j.PostedAt)
            .Take(1000)
            .ToListAsync(ct);
        var csv = AssetValuationAccountingEngine.ExportJournalCsv(list);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"aegis-accounting-journals-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpGet("smartform-summary")]
    public async Task<IActionResult> GetSmartFormSummary(CancellationToken ct)
    {
        var tid = _tenant.CurrentTenantId;
        var profiles = await _db.AssetFinancialProfiles.AsNoTracking()
            .Where(p => p.TenantId == tid)
            .ToListAsync(ct);
        var rows = AssetValuationAccountingEngine.BuildSmartFormSummaryTable(profiles);
        return Ok(new
        {
            totalAssets = profiles.Count,
            totalOriginalCost = profiles.Sum(p => p.OriginalCost),
            totalNetBookValue = profiles.Sum(p => p.NetBookValue),
            totalFairMarketValue = profiles.Sum(p => p.FairMarketValue),
            rows
        });
    }
}
