using System;
using System.Linq;
using Aegis.Domain.Entities;
using Aegis.Infrastructure.Services;
using Xunit;

namespace Aegis.UnitTests;

public class DynamicLedgerRegistryTests
{
    [Fact]
    public void BuiltInOperationsTemplates_CoverSurveillanceSafetyAndPaymentTerminals()
    {
        var tenantId = Guid.NewGuid();
        var templates = DynamicLedgerRegistryHelper.GetBuiltInOperationsLedgerTemplates(tenantId);

        Assert.Equal(10, templates.Count);
        Assert.Contains(templates, t => t.TemplateCode == "SURV_CAMERA" && t.CategoryGroup == "SURVEILLANCE_SECURITY");
        Assert.Contains(templates, t => t.TemplateCode == "SURV_ALARM" && t.CategoryGroup == "SURVEILLANCE_SECURITY");
        Assert.Contains(templates, t => t.TemplateCode == "SAFE_PCCC" && t.CategoryGroup == "FACILITY_SAFETY");
        Assert.Contains(templates, t => t.TemplateCode == "SAFE_PUMP" && t.CategoryGroup == "FACILITY_SAFETY");
        Assert.Contains(templates, t => t.TemplateCode == "SAFE_HVAC" && t.CategoryGroup == "FACILITY_SAFETY");
        Assert.Contains(templates, t => t.TemplateCode == "SAFE_POWER" && t.CategoryGroup == "FACILITY_SAFETY");
        Assert.Contains(templates, t => t.TemplateCode == "SAFE_DISPLAY_BOARD" && t.CategoryGroup == "FACILITY_SAFETY");
        Assert.Contains(templates, t => t.TemplateCode == "PAY_QUEUE_SMARTFORM" && t.CategoryGroup == "PAYMENT_TERMINALS");
        Assert.Contains(templates, t => t.TemplateCode == "PAY_ATM_CDM" && t.CategoryGroup == "PAYMENT_TERMINALS");
        Assert.Contains(templates, t => t.TemplateCode == "PAY_POS" && t.CategoryGroup == "PAYMENT_TERMINALS");
        Assert.All(templates, t => Assert.False(string.IsNullOrWhiteSpace(t.ColumnsJson)));
    }

    [Fact]
    public void NormalizeCustomTemplate_AllowsArbitraryDbDrivenLedgerWithoutCodeChange()
    {
        var tenantId = Guid.NewGuid();
        var normalized = DynamicLedgerRegistryHelper.NormalizeCustomTemplate(tenantId, new DynamicLedgerTemplate
        {
            TemplateCode = "smart kyc kiosk",
            CategoryGroup = "payment_terminals",
            Title = "Sổ Theo Dõi Kiosk eKYC",
            Emoji = "🪪",
            ColumnsJson = "[{\"key\":\"device\",\"label\":\"Kiosk\",\"type\":\"text\"}]",
            SampleRowsJson = "[{\"device\":\"eKYC-01\"}]"
        });

        Assert.Equal("SMART_KYC_KIOSK", normalized.TemplateCode);
        Assert.Equal("PAYMENT_TERMINALS", normalized.CategoryGroup);
        Assert.True(normalized.IsActive);
    }

    [Fact]
    public void BuildDynamicLedgerInformationAsset_UnifiesLedgerAsInformationAssetWithGovernance()
    {
        var tenantId = Guid.NewGuid();
        var asset = DynamicLedgerRegistryHelper.BuildDynamicLedgerInformationAsset(tenantId,
            new DynamicLedgerRegistryHelper.LedgerAssetRegistrationInput(
                LedgerCode: "PAY_ATM_CDM",
                Title: "Sổ Vận Hành ATM / CDM Chi nhánh 1",
                CategoryGroup: "PAYMENT_TERMINALS",
                OrgTier: "BR_L1",
                Classification: "CONFIDENTIAL",
                OwnerUnit: "Phòng Ngân quỹ & IT",
                Custodian: "GDV-01",
                Supervisor: "KSV-01",
                ApprovalMode: "MAKER_CHECKER_PUBLISHER",
                PolicyCode: "PAY_ATM_CDM",
                DefaultCadence: "DAILY",
                ColumnsJson: "[]",
                SampleRowsJson: "[]"));

        Assert.Equal(tenantId, asset.TenantId);
        Assert.Equal("INFORMATION", asset.AssetType);
        Assert.Equal("DYNAMIC_LEDGER", asset.SubType);
        Assert.Equal("BR_L1", asset.OrgTier);
        Assert.Equal("/BR_L1/INFORMATION/DYNAMIC_LEDGER/PAY_ATM_CDM", asset.MaterializedPath);
        Assert.Equal("GDV-01", asset.Custodian);
        Assert.Contains("KSV-01", asset.AttributesJson);
        Assert.Contains("MAKER_CHECKER_PUBLISHER", asset.AttributesJson);
        Assert.False(string.IsNullOrWhiteSpace(asset.AuditSeal));
    }
}
