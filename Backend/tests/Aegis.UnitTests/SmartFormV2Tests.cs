using System;
using System.Collections.Generic;
using System.IO;
using Aegis.Domain.Entities;
using Aegis.Infrastructure.Services;
using NPOI.XSSF.UserModel;
using Xunit;

namespace Aegis.UnitTests;

public class SmartFormV2Tests
{
    [Fact]
    public void TranspileAndRenderHtml5Ir_HandlesLegacyPipesAndVietnameseCurrencyWords()
    {
        var legacy = "Khách hàng: [Họ và tên#INHOA] | Số tiền: [Số tiền#Bằng chữ] | CCCD: «SO_CCCD»";
        var html5Ir = SmartFormHtml5Transpiler.TranspileToHtml5Ir(legacy);

        Assert.Contains("data-aegis-var=\"Customer.FullName\"", html5Ir);
        Assert.Contains("data-aegis-pipes=\"INHOA\"", html5Ir);
        Assert.Contains("data-aegis-var=\"Contract.Amount\"", html5Ir);

        var rendered = SmartFormHtml5Transpiler.RenderHtml5Ir(html5Ir, new Dictionary<string, string>
        {
            ["Customer.FullName"] = "Nguyễn Văn An",
            ["Contract.Amount"] = "1250000000",
            ["Customer.CccdNumber"] = "079092001234"
        });

        Assert.Contains("NGUYỄN VĂN AN", rendered);
        Assert.Contains("Một tỷ hai trăm năm mươi triệu đồng chẵn", rendered);
        Assert.Contains("079092001234", rendered);
    }

    [Fact]
    public void RenderHtml5Ir_TableRepeat_ComputesIncreaseDecreaseAndSumAggregate()
    {
        var html5Ir = @"<table data-aegis-table=""FinancialIndicators"">
<tbody data-aegis-repeat=""row"">
<tr><td><span data-aegis-var=""row._index""></span></td><td><span data-aegis-var=""row.ChiTieu""></span></td><td><span data-aegis-expr=""row.CuoiNam - row.DauNam"" data-aegis-pipes=""SO(0)""></span></td></tr>
</tbody>
<tfoot data-aegis-summary=""true""><tr><td colspan=""2"">Tổng</td><td><span data-aegis-agg=""SUM(CuoiNam - DauNam)"" data-aegis-pipes=""SO(0)""></span></td></tr></tfoot>
</table>";

        var rendered = SmartFormHtml5Transpiler.RenderHtml5Ir(html5Ir, new Dictionary<string, string>(), new Dictionary<string, List<Dictionary<string, string>>>
        {
            ["FinancialIndicators"] = new()
            {
                new() { ["ChiTieu"] = "Tài sản ngắn hạn", ["DauNam"] = "1000", ["CuoiNam"] = "1500" },
                new() { ["ChiTieu"] = "Tài sản dài hạn", ["DauNam"] = "2000", ["CuoiNam"] = "2300" }
            }
        });

        Assert.Contains("500", rendered);
        Assert.Contains("300", rendered);
        Assert.Contains("800", rendered);
    }

    [Fact]
    public void RenderXlsxBytes_GeneratesValidWorkbookWithSumFormula()
    {
        var bytes = SmartFormHtml5Transpiler.RenderXlsxBytes(
            "BaoCao",
            new[] { "STT", "ChiTieu", "DauNam", "CuoiNam" },
            new List<Dictionary<string, string>>
            {
                new() { ["ChiTieu"] = "Tien mat", ["DauNam"] = "100", ["CuoiNam"] = "250" }
            },
            new[] { "DauNam", "CuoiNam" });

        using var ms = new MemoryStream(bytes);
        using var wb = new XSSFWorkbook(ms);
        var sheet = wb.GetSheetAt(0);
        Assert.Equal("SUM(C2:C2)", sheet.GetRow(2).GetCell(2).CellFormula);
    }

    [Fact]
    public void CsvProfilerAndFourSourceContext_MaterializesAssetsAndLifecycleSeal()
    {
        var csv = "SO_CCCD,HO_TEN,DiaChi\n079092001234,Nguyen Van An,Q1 TPHCM";
        var profiled = SmartFormDataBridgeHelper.ProfileCsvContent(csv);
        Assert.Equal(3, profiled.Headers.Count);
        Assert.Contains(profiled.Suggestions, s => s.CanonicalKey == "Customer.CccdNumber" && s.IsKey);

        var tid = Guid.NewGuid();
        var (assets, rows) = SmartFormDataBridgeHelper.MaterializeMappedData(tid, "CUSTOMER_PROFILE", "BR_L1", profiled.Suggestions, profiled.SampleRows);
        Assert.Single(assets);
        Assert.Single(rows);

        var ctx = SmartFormDataBridgeHelper.BuildFourSourceContext(
            new OrganizationUnit { Code = "CN_SG", Name = "Chi nhánh Sài Gòn" },
            new PartnerAgreement { AgreementCode = "VNPAY", PartnerName = "VNPAY QR", CrossOrgSlaHours = 4 },
            assets[0],
            new UserAccount { FullName = "Tran Maker", Email = "maker@aegis.vn", Role = "USER" },
            new UserAccount { FullName = "Le Checker", Email = "checker@aegis.vn", Role = "ADMIN" });
        Assert.Equal("Chi nhánh Sài Gòn", ctx["Org.Name"]);
        Assert.Equal("VNPAY QR", ctx["Partner.Name"]);
        Assert.Equal("Tran Maker", ctx["Staff.MakerName"]);

        var (blocked, _, _, _) = SmartFormDataBridgeHelper.ApplyLifecycleTransition(assets[0], "DESTROY_SEALED", "KSV01");
        Assert.False(blocked);
        SmartFormDataBridgeHelper.ApplyLifecycleTransition(assets[0], "ARCHIVE", "KSV01");
        var (ok, status, seal, _) = SmartFormDataBridgeHelper.ApplyLifecycleTransition(assets[0], "DESTROY_SEALED", "KSV01", "Hết hạn lưu trữ 10 năm");
        Assert.True(ok);
        Assert.Equal("DESTROYED_SEALED", status);
        Assert.False(string.IsNullOrWhiteSpace(seal));
    }
}
