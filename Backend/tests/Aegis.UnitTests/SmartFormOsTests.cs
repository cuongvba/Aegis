using System;
using System.Collections.Generic;
using System.Linq;
using Aegis.Domain.Security;
using Aegis.Infrastructure.Services;
using Xunit;

namespace Aegis.UnitTests;

public class SmartFormOsTests
{
    [Fact]
    public void ParseCccdNfcOrQr_Extracts7FieldsAndBuildsInformationAsset()
    {
        var raw = "001095001234|013456789|NGUYEN VAN AN|15051995|Nam|123 Pho Hue, Hai Ba Trung, Ha Noi|10102022";
        var profile = SmartFormEngineHelper.ParseCccdNfcOrQr(raw);

        Assert.Equal("001095001234", profile.CccdNumber);
        Assert.Equal("NGUYEN VAN AN", profile.FullName);
        Assert.Equal("15/05/1995", profile.DateOfBirth);
        Assert.Equal("10/10/2022", profile.IssueDate);

        var asset = SmartFormEngineHelper.BuildCustomerInformationAsset(Guid.NewGuid(), profile, "BR_L1");
        Assert.Equal("INFORMATION", asset.AssetType);
        Assert.Equal("CUSTOMER_PROFILE", asset.SubType);
        Assert.Equal("CUST-001095001234", asset.AssetCode);
        Assert.False(string.IsNullOrWhiteSpace(asset.AuditSeal));
    }

    [Fact]
    public void RenderHtmlAndDocx_ExpandsDynamicTableRowsAndVariables()
    {
        var tpl = "<p>{{Customer.FullName}}</p><ul>{{#table:Assets}}<li>{{row._index}}.{{row.code}}-{{row.name}}</li>{{/table}}</ul>";
        var vars = new Dictionary<string, string> { ["Customer.FullName"] = "NGUYEN VAN AN" };
        var tables = new Dictionary<string, List<Dictionary<string, string>>>
        {
            ["Assets"] = new()
            {
                new() { ["code"] = "ATM-01", ["name"] = "May CDM" },
                new() { ["code"] = "BDS-01", ["name"] = "Nha dat" }
            }
        };

        var html = SmartFormEngineHelper.RenderHtml(tpl, vars, tables);
        Assert.Contains("NGUYEN VAN AN", html);
        Assert.Contains("1.ATM-01-May CDM", html);
        Assert.Contains("2.BDS-01-Nha dat", html);

        var docxBytes = SmartFormEngineHelper.RenderDocxBytes("Hop dong", html, new[]
        {
            new DynamicTableData("Assets", new List<string> { "code", "name" }, tables["Assets"])
        });
        Assert.True(docxBytes.Length > 1000);
    }

    [Fact]
    public void EvaluateInspection_CriticalFailureBlocksPublishAndCreatesDefects()
    {
        var criteria = new[]
        {
            new InspectionCriterionDef("KYC_CCCD_MATCH", "CCCD Match", "CRITICAL", true),
            new InspectionCriterionDef("SCAN_QUALITY", "Scan Quality", "MINOR", false)
        };
        var subs = new[]
        {
            new InspectionSubmissionItem("KYC_CCCD_MATCH", false, "Sai ngay cap CCCD")
        };

        var (passedCritical, defects) = SmartFormEngineHelper.EvaluateInspection(
            Guid.NewGuid(), Guid.NewGuid(), "CHK_CONTRACT", criteria, subs, "KSV-01", "ou:PGD_01");

        Assert.False(passedCritical);
        Assert.Single(defects);
        Assert.Equal("CRITICAL", defects[0].Severity);
    }

    [Fact]
    public void ResolveDocumentOuGroupCrudapie_RespectsOuGroupAndApprovedLock()
    {
        var policyMap = new Dictionary<string, string>
        {
            ["ou:PHONG_TIN_DUNG"] = "CRU",
            ["group:TO_KIEM_SOAT"] = "RA",
            ["role:LANH_DAO"] = "RP"
        };

        var unlocked = SmartFormEngineHelper.ResolveDocumentOuGroupCrudapie(
            policyMap, "PHONG_TIN_DUNG", new[] { "TO_KIEM_SOAT" }, "CBTD", "u1", isApprovedLocked: false);
        Assert.True(unlocked.HasFlag(CrudapPermission.Create | CrudapPermission.Update | CrudapPermission.Approve));

        var locked = SmartFormEngineHelper.ResolveDocumentOuGroupCrudapie(
            policyMap, "PHONG_TIN_DUNG", null, "CBTD", "u1", isApprovedLocked: true);
        Assert.False(locked.HasFlag(CrudapPermission.Update));
        Assert.False(locked.HasFlag(CrudapPermission.Delete));
        Assert.False(locked.HasFlag(CrudapPermission.Import));
    }
}
