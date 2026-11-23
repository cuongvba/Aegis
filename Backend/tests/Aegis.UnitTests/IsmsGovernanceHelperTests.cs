using System;
using System.IO;
using Aegis.Infrastructure.Services;
using NPOI.XSSF.UserModel;
using Xunit;

namespace Aegis.UnitTests
{
    public class IsmsGovernanceHelperTests
    {
        [Fact]
        public void ComputeRiskScore_CalculatesRawResidualLevelAndRtpTrigger()
        {
            var high = IsmsGovernanceHelper.ComputeRiskScore(4, 4, 0.5);
            Assert.Equal(16, high.RawScore);
            Assert.Equal(8.0, high.ResidualScore);
            Assert.Equal("CRITICAL", high.RiskLevel);
            Assert.True(high.RequiresRtp);

            var low = IsmsGovernanceHelper.ComputeRiskScore(2, 2, 0.5);
            Assert.Equal(4, low.RawScore);
            Assert.Equal("LOW", low.RiskLevel);
            Assert.False(low.RequiresRtp);
        }

        [Fact]
        public void GetDefaultIso27001Controls_ReflectsLiveAutoEvidence()
        {
            var controls = IsmsGovernanceHelper.GetDefaultIso27001Controls(totpEnabledCount: 2, dispatchCount: 3, ledgerCount: 4);
            Assert.Equal(93, controls.Count);
            Assert.Contains(controls, c => c.ControlId == "A.8.5" && c.Status == "VERIFIED_AUTO" && c.AutoEvidence);
            Assert.Contains(controls, c => c.ControlId == "A.5.1" && c.Status == "VERIFIED_AUTO");
            Assert.True(IsmsGovernanceHelper.ComputeCompliancePercent(controls) > 10.0);
        }

        [Fact]
        public void AnalyzeIncidentOrRisk_MapsToIso27001ControlsAndCapa()
        {
            var refNow = new DateTimeOffset(2026, 11, 19, 9, 0, 0, TimeSpan.Zero);
            var res = IsmsGovernanceHelper.AnalyzeIncidentOrRisk("Phishing email khiến nhân viên lộ mật khẩu tài khoản", refNow);

            Assert.Equal("HIGH", res.Severity);
            Assert.Contains(res.MappedControls, c => c.StartsWith("A.8.5"));
            Assert.Contains(res.MappedControls, c => c.StartsWith("A.6.3"));
            Assert.Equal(3, res.CapaChecklist.Count);
            Assert.Equal(64, IsmsGovernanceHelper.ComputeSha256Seal("audit-package").Length);
        }

        [Fact]
        public void BuildServerRoomVisitCascade_TriggersPmcDeviceGateAndMaintenance()
        {
            var cascade = ItLedgerAutomationHelper.BuildServerRoomVisitCascade(new ServerRoomVisitRequest
            {
                VisitorName = "Kỹ sư A",
                Purpose = "Bảo trì Switch Core",
                BringDevice = true,
                DeviceNameAndSerial = "Laptop SN-001",
                IsMaintenance = true,
                SystemName = "Switch Core"
            });

            Assert.Equal(3, cascade.TriggeredLedgers.Count);
            Assert.Contains("PMC_SERVER_ROOM", cascade.TriggeredLedgers);
            Assert.Contains("IT_DEVICE_GATE", cascade.TriggeredLedgers);
            Assert.Contains("IT_MAINTENANCE", cascade.TriggeredLedgers);
            Assert.NotNull(cascade.DeviceGateCells);
            Assert.NotNull(cascade.MaintenanceCells);

            var gen = ItLedgerAutomationHelper.ComputeGeneratorMetrics(new TimeSpan(8, 30, 0), new TimeSpan(9, 0, 0), 85, 25);
            Assert.Equal(30, gen.DurationMinutes);
            Assert.Equal(60.0, gen.FuelConsumed);
            Assert.True(gen.LowFuelAlert);
        }

        [Fact]
        public void ParseDanhMucTaiSan_ParsesSystemPhysicalAndDataSheets()
        {
            using var wb = new XSSFWorkbook();
            var s1 = wb.CreateSheet("Mau01_DMHTTT");
            var h1 = s1.CreateRow(0);
            h1.CreateCell(0).SetCellValue("Stt");
            h1.CreateCell(1).SetCellValue("Tên hệ thống");
            h1.CreateCell(2).SetCellValue("Cấp độ");
            var r1 = s1.CreateRow(1);
            r1.CreateCell(0).SetCellValue(1);
            r1.CreateCell(1).SetCellValue("Hệ thống Quản lý văn bản");
            r1.CreateCell(2).SetCellValue(2);

            var s3 = wb.CreateSheet("Mau 03_TSVL");
            var h3 = s3.CreateRow(0);
            h3.CreateCell(0).SetCellValue("Stt");
            var r3 = s3.CreateRow(1);
            r3.CreateCell(0).SetCellValue(1);
            r3.CreateCell(1).SetCellValue("BRCD140009");
            r3.CreateCell(2).SetCellValue("Máy chủ Dell T620");
            r3.CreateCell(3).SetCellValue("Phòng Máy chủ");
            r3.CreateCell(5).SetCellValue("Hết bảo hành");

            using var ms = new MemoryStream();
            wb.Write(ms, leaveOpen: true);
            ms.Position = 0;

            var parsed = ItAssetExcelParser.ParseDanhMucTaiSan(ms);
            Assert.Equal(2, parsed.Count);
            Assert.Contains(parsed, a => a.Category == "SYSTEM" && a.Classification == "CAP_DO_2");
            Assert.Contains(parsed, a => a.Category == "PHYSICAL" && a.AssetCode == "BRCD140009" && a.WarrantyStatus == "Hết bảo hành");
        }

        [Fact]
        public void BuildAssetLifecycleCascade_ConnectsHandoverMaintenanceAndGateLedgers()
        {
            var handover = ItLedgerAutomationHelper.BuildAssetLifecycleCascade(
                "BRCD140009", "Máy chủ Dell T620", "Kho", "HANDOVER_INSTALL", "Phòng Máy chủ", "Tổ IT", "Anh C", null, null);
            Assert.Contains("IT_HANDOVER_INSTALL", handover.TriggeredLedgers);
            Assert.Contains("PMC_SERVER_ROOM", handover.TriggeredLedgers);

            var maintOut = ItLedgerAutomationHelper.BuildAssetLifecycleCascade(
                "BRCD140009", "Máy chủ Dell T620", "Phòng Máy chủ", "MAINTENANCE", null, null, "Anh C", "Mang ra ngoài", null);
            Assert.Contains("IT_MAINTENANCE", maintOut.TriggeredLedgers);
            Assert.Contains("IT_DEVICE_GATE", maintOut.TriggeredLedgers);
        }

        [Fact]
        public void ComputePasswordLifecycle_DetectsOkExpiringSoonAndExpired()
        {
            var now = new DateTimeOffset(2026, 11, 19, 9, 0, 0, TimeSpan.Zero);
            var ok = AppVaultHelper.ComputePasswordLifecycle(now.AddDays(-10), 90, now);
            Assert.Equal("OK", ok.ExpiryStatus);
            Assert.Equal(80, ok.DaysRemaining);

            var soon = AppVaultHelper.ComputePasswordLifecycle(now.AddDays(-85), 90, now);
            Assert.Equal("EXPIRING_SOON", soon.ExpiryStatus);
            Assert.Equal(5, soon.DaysRemaining);

            var exp = AppVaultHelper.ComputePasswordLifecycle(now.AddDays(-95), 90, now);
            Assert.Equal("EXPIRED", exp.ExpiryStatus);
            Assert.True(exp.DaysRemaining < 0);
        }

        [Fact]
        public void ParseAppTrackingExcel_ParsesAppNameUriAndGovernanceRef()
        {
            using var wb = new XSSFWorkbook();
            var s = wb.CreateSheet("Sheet1");
            s.CreateRow(0).CreateCell(2).SetCellValue("tenht");
            var r1 = s.CreateRow(1);
            r1.CreateCell(1).SetCellValue("2008");
            r1.CreateCell(2).SetCellValue("IPCAS");
            r1.CreateCell(3).SetCellValue("c:\\ipcas2\\bin\\ipcas2.exe");
            r1.CreateCell(4).SetCellValue("QC 3896");
            r1.CreateCell(5).SetCellValue("https://ipcas.internal");
            r1.CreateCell(6).SetCellValue("Core Banking");
            r1.CreateCell(9).SetCellValue("1");
            r1.CreateCell(10).SetCellValue("1");

            using var ms = new MemoryStream();
            wb.Write(ms, leaveOpen: true);
            ms.Position = 0;

            var parsed = LegalAndAppImportHelper.ParseAppTrackingExcel(ms);
            Assert.Single(parsed);
            Assert.Equal("IPCAS", parsed[0].Code);
            Assert.Equal("QC 3896", parsed[0].GovernanceDocRef);
            Assert.Equal("https://ipcas.internal", parsed[0].Uri);

            var docs = new[]
            {
                new ParsedLegalDocItem { Id = "l1", DocNumber = "101/QT", SystemScope = "IPCAS", Title = "Quy trình vận hành IPCAS" },
                new ParsedLegalDocItem { Id = "l2", DocNumber = "202/QĐ", SystemScope = "Hoạt động chung", LinkedAppCodes = new() { "IPCAS", "ADEMAIL" }, Title = "Quy chế bảo mật" },
                new ParsedLegalDocItem { Id = "l3", DocNumber = "303/QC", SystemScope = "PKI", Title = "Quy chế PKI" }
            };
            var matched = AppVaultHelper.MatchLegalDocsForApp("IPCAS", "IPCAS", "QC 3896", docs);
            Assert.Equal(2, matched.Count);

            Assert.Equal("NATIONAL", LegalAndAppImportHelper.InferHierarchyTier(true, "Quốc hội", "45/2019/QH14", "Bộ luật lao động"));
            Assert.Equal("NATIONAL", LegalAndAppImportHelper.InferHierarchyTier(true, "", "85/2016/NĐ-CP", "Nghị định"));
            Assert.Equal("NATIONAL", LegalAndAppImportHelper.InferHierarchyTier(false, "", "10/2025/QH15", "Luật Dữ liệu"));
            Assert.Equal("SECTOR", LegalAndAppImportHelper.InferHierarchyTier(true, "NHNN", "09/2020/TT-NHNN", "Thông tư 09"));
            Assert.Equal("SECTOR", LegalAndAppImportHelper.InferHierarchyTier(false, "Bộ TTTT", "12/2022/TT-BTTTT", "Thông tư 12"));
        }

        [Fact]
        public void ParsePhapLyAppWorkbook_ParsesBothVbPhapLyAndAppSheetsWithFillDown()
        {
            using var wb = new XSSFWorkbook();
            var s1 = wb.CreateSheet("1.VBPhapLy");
            s1.CreateRow(0).CreateCell(1).SetCellValue("Tên hệ thống");
            var r1 = s1.CreateRow(1);
            r1.CreateCell(1).SetCellValue("IPCAS");
            r1.CreateCell(2).SetCellValue("Luật");
            r1.CreateCell(3).SetCellValue("45/2019/QH14");
            r1.CreateCell(4).SetCellValue("Bộ luật lao động");
            r1.CreateCell(7).SetCellValue("Nation");

            var r2 = s1.CreateRow(2);
            // col 1 intentionally blank to test fill-down inheritance from IPCAS
            r2.CreateCell(2).SetCellValue("Thông tư");
            r2.CreateCell(3).SetCellValue("09/2020/TT-NHNN");
            r2.CreateCell(4).SetCellValue("ATTT Ngân hàng");
            r2.CreateCell(7).SetCellValue("SETOR");

            var s3 = wb.CreateSheet("3.App");
            s3.CreateRow(0).CreateCell(2).SetCellValue("tenht");
            var a1 = s3.CreateRow(1);
            a1.CreateCell(1).SetCellValue("2008");
            a1.CreateCell(2).SetCellValue("IPCAS");
            a1.CreateCell(5).SetCellValue("https://ipcas.internal");

            using var ms = new MemoryStream();
            wb.Write(ms, leaveOpen: true);
            ms.Position = 0;

            var (legalDocs, apps) = LegalAndAppImportHelper.ParsePhapLyAppWorkbook(ms);
            Assert.Equal(2, legalDocs.Count);
            Assert.Equal("NATIONAL", legalDocs[0].HierarchyTier);
            Assert.Equal("SECTOR", legalDocs[1].HierarchyTier);
            Assert.Equal("IPCAS", legalDocs[1].SystemScope); // fill-down worked!
            Assert.Single(apps);
            Assert.Equal("IPCAS", apps[0].Code);

            var systems = LegalAndAppImportHelper.ExtractItSystemsFromLegalDocs(legalDocs);
            Assert.Single(systems);
            Assert.Equal("IPCAS", systems[0].Name);
            Assert.Equal(2, systems[0].DocCount);
        }

        [Fact]
        public void ItAssetExcelParser_ParsesMayPcWithNamTbAndExportsRoundTrip()
        {
            using var wb = new XSSFWorkbook();
            var pc = wb.CreateSheet("TSVL-MayPC");
            pc.CreateRow(0).CreateCell(0).SetCellValue("STT");
            var r = pc.CreateRow(1);
            r.CreateCell(0).SetCellValue(1);
            r.CreateCell(1).SetCellValue("1401160027");
            r.CreateCell(2).SetCellValue("Dell Optiplex 7040");
            r.CreateCell(3).SetCellValue(2016);
            r.CreateCell(5).SetCellValue("10.1.0.252");
            r.CreateCell(6).SetCellValue("BRCD-WS000252");
            r.CreateCell(7).SetCellValue("Windows 10");
            r.CreateCell(9).SetCellValue("ungtranquoc1");
            r.CreateCell(10).SetCellValue("Ban Giám Đốc");
            r.CreateCell(11).SetCellValue("x");

            var namTb = wb.CreateSheet("NămTB");
            namTb.CreateRow(0).CreateCell(0).SetCellValue("Phân loại");
            var n1 = namTb.CreateRow(1);
            n1.CreateCell(1).SetCellValue("Dell Optiplex 7040");
            n1.CreateCell(2).SetCellValue(2016);
            n1.CreateCell(3).SetCellValue(10);
            n1.CreateCell(4).SetCellValue("Cấu hình thấp không đủ Win 11");

            using var ms = new MemoryStream();
            wb.Write(ms, leaveOpen: true);
            ms.Position = 0;

            var parsed = ItAssetExcelParser.ParseDanhMucTaiSan(ms);
            Assert.Single(parsed);
            Assert.Equal("ast-pc-1401160027", parsed[0].Id);
            Assert.Equal("PHYSICAL", parsed[0].Category);
            Assert.Equal("Ban Giám Đốc", parsed[0].Location);
            Assert.Contains("Cần nâng cấp", parsed[0].WarrantyStatus);
            Assert.Contains("Cấu hình thấp", parsed[0].ControlNote);

            var exportedBytes = ItAssetExcelParser.ExportDanhMucTaiSan(parsed);
            Assert.True(exportedBytes.Length > 0);
            using var expMs = new MemoryStream(exportedBytes);
            using var expWb = new XSSFWorkbook(expMs);
            Assert.NotNull(expWb.GetSheet("Mau 03_TSVL"));
            Assert.NotNull(expWb.GetSheet("TongHop_TSCNTT"));
        }

        [Fact]
        public void ParsePhapLyAppWorkbook_HandlesNoTtColumnAndExcelSerialDate_AndBuiltInSchemas()
        {
            using var wb = new XSSFWorkbook();
            var s1 = wb.CreateSheet("1.VBPhapLy");
            var hdr = s1.CreateRow(0);
            hdr.CreateCell(0).SetCellValue("Hệ thống thông tin");
            hdr.CreateCell(1).SetCellValue("Phân loại");
            var r1 = s1.CreateRow(1);
            r1.CreateCell(0).SetCellValue("Pháp luật");
            r1.CreateCell(1).SetCellValue("Luật");
            r1.CreateCell(2).SetCellValue("45/2019/QH14");
            r1.CreateCell(3).SetCellValue("Bộ luật lao động năm 2019");
            r1.CreateCell(5).SetCellValue(43789); // 2019-11-20
            r1.CreateCell(6).SetCellValue("Nation");
            r1.CreateCell(7).SetCellValue("Quốc hội");

            using var ms = new MemoryStream();
            wb.Write(ms, leaveOpen: true);
            ms.Position = 0;

            var (legalDocs, _) = LegalAndAppImportHelper.ParsePhapLyAppWorkbook(ms);
            Assert.Single(legalDocs);
            Assert.Equal("Pháp luật", legalDocs[0].SystemScope);
            Assert.Equal("2019-11-20", legalDocs[0].IssuedDate);
            Assert.Equal("NATIONAL", legalDocs[0].HierarchyTier);

            Assert.NotEmpty(UnifiedAssetGraphService.GetBuiltInSchemaFields("WORKSTATION_PC"));
            Assert.NotEmpty(UnifiedAssetGraphService.GetBuiltInSchemaFields("LEGAL_DOC"));
            Assert.NotEmpty(UnifiedAssetGraphService.GetBuiltInSchemaFields("DATA_RECORD"));
        }

        [Fact]
        public void BuildUnifiedItOperationCascade_DailyCheckAndAutoPmc01WorkAsExpected()
        {
            var daily = ItLedgerAutomationHelper.BuildUnifiedItOperationCascade(
                new ItLedgerAutomationHelper.ItDailyOperationRequest
                {
                    OperationType = "DAILY_CHECK",
                    OperatorName = "Nguyễn Việt C",
                    Temperature = "21°C",
                    Humidity = "52%"
                });
            Assert.Equal(new[] { "PMC-01", "PMC-02", "AD-06" }, daily.TriggeredLedgers);
            Assert.Equal(3, daily.Entries.Count);

            var change = ItLedgerAutomationHelper.BuildUnifiedItOperationCascade(
                new ItLedgerAutomationHelper.ItDailyOperationRequest
                {
                    OperationType = "CHANGE_PMC04",
                    OperatorName = "Nguyễn Việt C",
                    TargetName = "Máy chủ Dell R660sx",
                    ActionDetail = "Lắp đặt bổ sung RAM",
                    EnteredPmc = true
                });
            Assert.Equal(new[] { "PMC-04", "PMC-01" }, change.TriggeredLedgers);
            Assert.Equal(2, change.Entries.Count);

            var (pcIn, pcProf) = ItAssetExcelParser.InferMonitoringProfile("PHYSICAL", "Dell Optiplex 7040", "Ban Giám Đốc", "WS01", "", "ast-pc-123");
            Assert.False(pcIn);
            Assert.Equal("NONE", pcProf);

            var (upsIn, upsProf) = ItAssetExcelParser.InferMonitoringProfile("PHYSICAL", "UPS Eaton 10kVA", "Phòng Máy chủ", "", "", "ast-phy-UPS1");
            Assert.True(upsIn);
            Assert.Equal("PMC_02", upsProf);

            var (srvIn, srvProf) = ItAssetExcelParser.InferMonitoringProfile("PHYSICAL", "Máy chủ Dell T620", "Phòng Máy chủ", "RODC", "", "ast-phy-BRCD140009");
            Assert.True(srvIn);
            Assert.Equal("PMC_02_AND_AD_06", srvProf);
        }

        [Fact]
        public void ComputeCadenceStatus_And_AnalyzeHardwarePhotoTelemetry_WorkCorrectly()
        {
            var refNow = new DateTimeOffset(2026, 11, 21, 9, 0, 0, TimeSpan.Zero);
            var mpdCfg = new ItLedgerAutomationHelper.ItScheduleConfig("it-mpd-generator", "MPĐ", "BIWEEKLY");
            var overdue = ItLedgerAutomationHelper.ComputeCadenceStatus(mpdCfg, refNow.AddDays(-17), refNow);
            Assert.Equal("OVERDUE", overdue.UrgencyStatus);
            Assert.Equal(-2, overdue.DaysRemaining);

            var onTrack = ItLedgerAutomationHelper.ComputeCadenceStatus(mpdCfg, refNow.AddDays(-5), refNow);
            Assert.Equal("ON_TRACK", onTrack.UrgencyStatus);
            Assert.Equal(10, onTrack.DaysRemaining);

            var redRes = ItLedgerAutomationHelper.AnalyzeHardwarePhotoTelemetry(
                new ItLedgerAutomationHelper.PhotoAnalyzeRequest { SceneType = "DEVICE_LED", DeviceName = "UPS", RedPct = 1.2, Brightness = 100 });
            Assert.Equal("Error", redRes.DetectedStatus);

            var okRes = ItLedgerAutomationHelper.AnalyzeHardwarePhotoTelemetry(
                new ItLedgerAutomationHelper.PhotoAnalyzeRequest { SceneType = "DEVICE_LED", DeviceName = "Switch", GreenPct = 1.5, Brightness = 110 });
            Assert.Equal("OK", okRes.DetectedStatus);
        }
    }
}
