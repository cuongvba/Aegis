using System;

namespace Aegis.Domain.Entities;

/// <summary>
/// Quantitative, Monetary Valuation & Accounting Profile linked 1-to-1 with IsmsUnifiedAsset.
/// Uses decimal(18,2)/(18,4) for zero-rounding financial precision and OCP GL Account mapping.
/// </summary>
public class AssetFinancialProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public Guid AssetId { get; set; }
    public string AssetCode { get; set; } = string.Empty;

    // Quantitative dimensions
    public string UnitOfMeasure { get; set; } = "Cái";
    public decimal Quantity { get; set; } = 1m;
    public decimal AvailableQuantity { get; set; } = 1m;
    public decimal ReservedQuantity { get; set; } = 0m;
    public string UnitConversionJson { get; set; } = "{}";

    // Monetary & Valuation dimensions (VAS / IFRS)
    public string CurrencyCode { get; set; } = "VND";
    public decimal ExchangeRate { get; set; } = 1m;
    public decimal OriginalCost { get; set; }
    public decimal AccumulatedDepreciation { get; set; }
    public decimal NetBookValue { get; set; }
    public decimal FairMarketValue { get; set; }
    public decimal SalvageValue { get; set; }

    // Depreciation / Amortization OCP Config
    public string DepreciationMethod { get; set; } = "STRAIGHT_LINE"; // STRAIGHT_LINE | DECLINING_BALANCE | UNITS_OF_PRODUCTION | NO_DEPRECIATION
    public int UsefulLifeMonths { get; set; } = 60;
    public decimal TotalExpectedUnits { get; set; } = 0m;
    public string InServiceDate { get; set; } = string.Empty;

    // Accounting & Cost Center Mapping
    public string AccountingClass { get; set; } = "FIXED_ASSET_TANGIBLE"; // FIXED_ASSET_TANGIBLE | FIXED_ASSET_INTANGIBLE | TOOLS_AND_SUPPLIES | INVENTORY | COLLATERAL_OFF_BALANCE
    public string GlAssetAccount { get; set; } = "2113";
    public string GlDeprAccount { get; set; } = "2141";
    public string GlExpenseAccount { get; set; } = "6424";
    public string CostCenterCode { get; set; } = "HO";
    public decimal VatRate { get; set; } = 0.10m;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Immutable Double-Entry Accounting Journal Event bridged from Asset Lifecycle & SmartForm Documents.
/// </summary>
public class AccountingJournalEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public string JournalCode { get; set; } = string.Empty;
    public string EventType { get; set; } = "ASSET_ACQUIRED"; // ASSET_ACQUIRED | MONTHLY_DEPRECIATION | ASSET_TRANSFER | ASSET_DISPOSAL
    public Guid AssetId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string DebitAccount { get; set; } = string.Empty;
    public string CreditAccount { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "VND";
    public decimal BaseCurrencyAmount { get; set; }
    public string CostCenterCode { get; set; } = "HO";
    public string SourceDocumentCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string AuditSeal { get; set; } = string.Empty;
    public DateTimeOffset PostedAt { get; set; } = DateTimeOffset.UtcNow;
}
