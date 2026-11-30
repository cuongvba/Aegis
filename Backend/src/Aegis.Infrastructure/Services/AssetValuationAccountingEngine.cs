using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Aegis.Domain.Entities;

namespace Aegis.Infrastructure.Services;

/// <summary>
/// OCP Depreciation / Amortization Strategy for Monetary Asset Valuation.
/// </summary>
public interface IDepreciationStrategy
{
    string MethodCode { get; }
    decimal ComputePeriodDepreciation(AssetFinancialProfile profile, decimal unitsUsed);
}

public static class AssetValuationAccountingEngine
{
    private static readonly List<IDepreciationStrategy> Strategies = new()
    {
        new StraightLineDepreciationStrategy(),
        new DecliningBalanceDepreciationStrategy(),
        new UnitsOfProductionDepreciationStrategy(),
        new NoDepreciationStrategy()
    };

    public static (decimal PeriodDepreciation, decimal NewAccumulated, decimal NewNetBookValue) ApplyMonthlyDepreciation(
        AssetFinancialProfile profile,
        decimal unitsUsed = 0m)
    {
        var strategy = Strategies.FirstOrDefault(s =>
            string.Equals(s.MethodCode, profile.DepreciationMethod, StringComparison.OrdinalIgnoreCase))
            ?? Strategies[0];

        var remainingDepreciable = Math.Max(0m, profile.OriginalCost - profile.SalvageValue - profile.AccumulatedDepreciation);
        if (remainingDepreciable <= 0m)
        {
            profile.NetBookValue = Math.Max(0m, profile.OriginalCost - profile.AccumulatedDepreciation);
            return (0m, profile.AccumulatedDepreciation, profile.NetBookValue);
        }

        var rawDepr = strategy.ComputePeriodDepreciation(profile, unitsUsed);
        var actualDepr = Math.Round(Math.Min(remainingDepreciable, Math.Max(0m, rawDepr)), 2, MidpointRounding.AwayFromZero);

        profile.AccumulatedDepreciation = Math.Round(profile.AccumulatedDepreciation + actualDepr, 2, MidpointRounding.AwayFromZero);
        profile.NetBookValue = Math.Round(Math.Max(0m, profile.OriginalCost - profile.AccumulatedDepreciation), 2, MidpointRounding.AwayFromZero);
        profile.UpdatedAt = DateTimeOffset.UtcNow;

        return (actualDepr, profile.AccumulatedDepreciation, profile.NetBookValue);
    }

    public static List<AccountingJournalEntry> GenerateJournalEntries(
        AssetFinancialProfile profile,
        string eventType,
        decimal amount,
        string sourceDocumentCode,
        string? counterpartyAccount = null,
        decimal disposalProceeds = 0m)
    {
        var evt = (eventType ?? "ASSET_ACQUIRED").Trim().ToUpperInvariant();
        var entries = new List<AccountingJournalEntry>();
        var rate = profile.ExchangeRate <= 0m ? 1m : profile.ExchangeRate;

        AccountingJournalEntry MakeEntry(string debit, string credit, decimal amt, string desc)
        {
            var rounded = Math.Round(Math.Max(0m, amt), 2, MidpointRounding.AwayFromZero);
            var baseAmt = Math.Round(rounded * rate, 2, MidpointRounding.AwayFromZero);
            var code = $"JRN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            var seal = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                $"{profile.TenantId:N}|{code}|{evt}|{profile.AssetCode}|{debit}|{credit}|{rounded:F2}"))).ToLowerInvariant();
            return new AccountingJournalEntry
            {
                TenantId = profile.TenantId,
                JournalCode = code,
                EventType = evt,
                AssetId = profile.AssetId,
                AssetCode = profile.AssetCode,
                DebitAccount = debit,
                CreditAccount = credit,
                Amount = rounded,
                CurrencyCode = profile.CurrencyCode,
                BaseCurrencyAmount = baseAmt,
                CostCenterCode = profile.CostCenterCode,
                SourceDocumentCode = sourceDocumentCode,
                Description = desc,
                AuditSeal = seal,
                PostedAt = DateTimeOffset.UtcNow
            };
        }

        switch (evt)
        {
            case "ASSET_ACQUIRED":
                entries.Add(MakeEntry(profile.GlAssetAccount, counterpartyAccount ?? "331", amount, $"Ghi tăng tài sản {profile.AssetCode}"));
                break;

            case "MONTHLY_DEPRECIATION":
                if (amount > 0m)
                    entries.Add(MakeEntry(profile.GlExpenseAccount, profile.GlDeprAccount, amount, $"Trích khấu hao kỳ {profile.AssetCode}"));
                break;

            case "ASSET_DISPOSAL":
                if (profile.AccumulatedDepreciation > 0m)
                    entries.Add(MakeEntry(profile.GlDeprAccount, profile.GlAssetAccount, profile.AccumulatedDepreciation, $"Xóa hao mòn lũy kế khi thanh lý {profile.AssetCode}"));
                if (profile.NetBookValue > 0m)
                    entries.Add(MakeEntry("811", profile.GlAssetAccount, profile.NetBookValue, $"Ghi giảm giá trị còn lại {profile.AssetCode}"));
                if (disposalProceeds > 0m)
                    entries.Add(MakeEntry("112", "711", disposalProceeds, $"Thu nhập thanh lý tài sản {profile.AssetCode}"));
                break;

            case "ASSET_TRANSFER":
                entries.Add(MakeEntry(profile.GlAssetAccount, profile.GlAssetAccount, profile.NetBookValue, $"Điều chuyển nội bộ {profile.AssetCode} -> {profile.CostCenterCode}"));
                break;
        }

        return entries;
    }

    public static Dictionary<string, string> BuildAssetSmartFormVariables(IsmsUnifiedAsset? asset, AssetFinancialProfile profile)
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Asset.Code"] = profile.AssetCode,
            ["Asset.Name"] = asset?.Name ?? profile.AssetCode,
            ["Asset.UnitOfMeasure"] = profile.UnitOfMeasure,
            ["Asset.Quantity"] = profile.Quantity.ToString("0.####", CultureInfo.InvariantCulture),
            ["Asset.Currency"] = profile.CurrencyCode,
            ["Asset.OriginalCost"] = profile.OriginalCost.ToString("0", CultureInfo.InvariantCulture),
            ["Asset.AccumulatedDepreciation"] = profile.AccumulatedDepreciation.ToString("0", CultureInfo.InvariantCulture),
            ["Asset.NetBookValue"] = profile.NetBookValue.ToString("0", CultureInfo.InvariantCulture),
            ["Asset.FairMarketValue"] = profile.FairMarketValue.ToString("0", CultureInfo.InvariantCulture),
            ["Asset.GlAssetAccount"] = profile.GlAssetAccount,
            ["Asset.CostCenterCode"] = profile.CostCenterCode,
        };
    }

    public static List<Dictionary<string, string>> BuildSmartFormSummaryTable(IEnumerable<AssetFinancialProfile> profiles)
    {
        return profiles.Select(p => new Dictionary<string, string>
        {
            ["ChiTieu"] = $"{p.AssetCode} ({p.AccountingClass})",
            ["DauNam"] = p.OriginalCost.ToString("0", CultureInfo.InvariantCulture),
            ["CuoiNam"] = p.NetBookValue.ToString("0", CultureInfo.InvariantCulture),
            ["TangGiam"] = (p.NetBookValue - p.OriginalCost).ToString("0", CultureInfo.InvariantCulture)
        }).ToList();
    }

    public static string ExportJournalCsv(IEnumerable<AccountingJournalEntry> entries)
    {
        var sb = new StringBuilder();
        sb.AppendLine("JournalCode,EventType,AssetCode,DebitAccount,CreditAccount,Amount,CurrencyCode,BaseCurrencyAmount,CostCenterCode,SourceDocumentCode,AuditSeal,PostedAt");
        foreach (var e in entries)
        {
            sb.AppendLine($"{e.JournalCode},{e.EventType},{e.AssetCode},{e.DebitAccount},{e.CreditAccount},{e.Amount:F2},{e.CurrencyCode},{e.BaseCurrencyAmount:F2},{e.CostCenterCode},{e.SourceDocumentCode},{e.AuditSeal},{e.PostedAt:O}");
        }
        return sb.ToString();
    }

    // ── OCP Depreciation Strategies ───────────────────────────────────────────
    private sealed class StraightLineDepreciationStrategy : IDepreciationStrategy
    {
        public string MethodCode => "STRAIGHT_LINE";
        public decimal ComputePeriodDepreciation(AssetFinancialProfile p, decimal unitsUsed)
        {
            if (p.UsefulLifeMonths <= 0) return 0m;
            return (p.OriginalCost - p.SalvageValue) / p.UsefulLifeMonths;
        }
    }

    private sealed class DecliningBalanceDepreciationStrategy : IDepreciationStrategy
    {
        public string MethodCode => "DECLINING_BALANCE";
        public decimal ComputePeriodDepreciation(AssetFinancialProfile p, decimal unitsUsed)
        {
            if (p.UsefulLifeMonths <= 0) return 0m;
            var nbv = Math.Max(0m, p.OriginalCost - p.AccumulatedDepreciation);
            var monthlyRate = 2m / p.UsefulLifeMonths;
            return nbv * monthlyRate;
        }
    }

    private sealed class UnitsOfProductionDepreciationStrategy : IDepreciationStrategy
    {
        public string MethodCode => "UNITS_OF_PRODUCTION";
        public decimal ComputePeriodDepreciation(AssetFinancialProfile p, decimal unitsUsed)
        {
            if (p.TotalExpectedUnits <= 0m || unitsUsed <= 0m) return 0m;
            return ((p.OriginalCost - p.SalvageValue) / p.TotalExpectedUnits) * unitsUsed;
        }
    }

    private sealed class NoDepreciationStrategy : IDepreciationStrategy
    {
        public string MethodCode => "NO_DEPRECIATION";
        public decimal ComputePeriodDepreciation(AssetFinancialProfile p, decimal unitsUsed) => 0m;
    }
}
