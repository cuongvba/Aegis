using System;
using System.IO;
using Aegis.Domain.Entities;
using Aegis.Infrastructure.Services;
using NPOI.XSSF.UserModel;
using Xunit;

namespace Aegis.UnitTests;

public class AssetValuationAccountingTests
{
    [Fact]
    public void StraightLineAndUnitsDepreciation_ComputeExactNbvAndJournals()
    {
        var profile = new AssetFinancialProfile
        {
            TenantId = Guid.NewGuid(),
            AssetId = Guid.NewGuid(),
            AssetCode = "ATM-SG-001",
            UnitOfMeasure = "Máy",
            Quantity = 1m,
            CurrencyCode = "VND",
            ExchangeRate = 1m,
            OriginalCost = 600_000_000m,
            SalvageValue = 0m,
            DepreciationMethod = "STRAIGHT_LINE",
            UsefulLifeMonths = 60,
            GlAssetAccount = "2113",
            GlDeprAccount = "2141",
            GlExpenseAccount = "6424",
            CostCenterCode = "CN_SG"
        };

        var acqJournals = AssetValuationAccountingEngine.GenerateJournalEntries(profile, "ASSET_ACQUIRED", profile.OriginalCost, "HD-001");
        Assert.Single(acqJournals);
        Assert.Equal("2113", acqJournals[0].DebitAccount);
        Assert.Equal("331", acqJournals[0].CreditAccount);
        Assert.Equal(600_000_000m, acqJournals[0].BaseCurrencyAmount);

        var (depr, acc, nbv) = AssetValuationAccountingEngine.ApplyMonthlyDepreciation(profile);
        Assert.Equal(10_000_000m, depr);
        Assert.Equal(10_000_000m, acc);
        Assert.Equal(590_000_000m, nbv);

        var deprJournals = AssetValuationAccountingEngine.GenerateJournalEntries(profile, "MONTHLY_DEPRECIATION", depr, "DEPR-202611");
        Assert.Single(deprJournals);
        Assert.Equal("6424", deprJournals[0].DebitAccount);
        Assert.Equal("2141", deprJournals[0].CreditAccount);

        var dispJournals = AssetValuationAccountingEngine.GenerateJournalEntries(profile, "ASSET_DISPOSAL", profile.OriginalCost, "DISP-001", disposalProceeds: 50_000_000m);
        Assert.Equal(3, dispJournals.Count);
        Assert.Contains(dispJournals, j => j.DebitAccount == "2141" && j.CreditAccount == "2113" && j.Amount == 10_000_000m);
        Assert.Contains(dispJournals, j => j.DebitAccount == "811" && j.CreditAccount == "2113" && j.Amount == 590_000_000m);
        Assert.Contains(dispJournals, j => j.DebitAccount == "112" && j.CreditAccount == "711" && j.Amount == 50_000_000m);
    }

    [Fact]
    public void UnitsOfProductionAndSmartFormVariables_WorkEndToEnd()
    {
        var profile = new AssetFinancialProfile
        {
            TenantId = Guid.NewGuid(),
            AssetId = Guid.NewGuid(),
            AssetCode = "CDM-HN-002",
            OriginalCost = 500_000_000m,
            DepreciationMethod = "UNITS_OF_PRODUCTION",
            TotalExpectedUnits = 100_000m
        };
        var (depr, _, nbv) = AssetValuationAccountingEngine.ApplyMonthlyDepreciation(profile, unitsUsed: 2_500m);
        Assert.Equal(12_500_000m, depr);
        Assert.Equal(487_500_000m, nbv);

        var vars = AssetValuationAccountingEngine.BuildAssetSmartFormVariables(null, profile);
        Assert.Equal("487500000", vars["Asset.NetBookValue"]);
    }

    [Fact]
    public void ProfileUploadedFile_ReadsXlsxStreamViaNpoi()
    {
        using var wb = new XSSFWorkbook();
        var sheet = wb.CreateSheet("Data");
        var h = sheet.CreateRow(0);
        h.CreateCell(0).SetCellValue("SO_CCCD");
        h.CreateCell(1).SetCellValue("HO_TEN");
        var r1 = sheet.CreateRow(1);
        r1.CreateCell(0).SetCellValue("079092008888");
        r1.CreateCell(1).SetCellValue("Le Van Cuong");

        using var ms = new MemoryStream();
        wb.Write(ms, leaveOpen: true);
        ms.Position = 0;

        var profiled = SmartFormDataBridgeHelper.ProfileUploadedFile(ms, "customers.xlsx");
        Assert.Equal(2, profiled.Headers.Count);
        Assert.Single(profiled.SampleRows);
        Assert.Equal("079092008888", profiled.SampleRows[0]["SO_CCCD"]);
    }
}
