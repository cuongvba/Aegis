using System;
using System.Collections.Generic;
using System.IO;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace Aegis.Infrastructure.Services
{
    public class ParsedItAssetItem
    {
        public string Id { get; set; } = string.Empty;
        public string AssetCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = "PHYSICAL"; // SYSTEM, SOFTWARE, PHYSICAL, DATA
        public string Classification { get; set; } = "INTERNAL";
        public string Location { get; set; } = string.Empty;
        public string WarrantyStatus { get; set; } = string.Empty;
        public string SystemName { get; set; } = string.Empty;
        public string Owner { get; set; } = string.Empty;
        public string ControlNote { get; set; } = string.Empty;
        public bool InServerRoom { get; set; }
        public string MonitoringProfile { get; set; } = "NONE"; // NONE, PMC_02, PMC_02_AND_AD_06
    }

    public static class ItAssetExcelParser
    {
        public static (bool InServerRoom, string MonitoringProfile) InferMonitoringProfile(
            string category, string name, string location, string systemName, string controlNote, string id)
        {
            if (!string.Equals(category, "PHYSICAL", StringComparison.OrdinalIgnoreCase)
                || id.StartsWith("ast-pc-", StringComparison.OrdinalIgnoreCase))
            {
                return (false, "NONE");
            }

            string loc = location ?? string.Empty;
            bool inPmc = loc.Contains("Phòng Máy chủ", StringComparison.OrdinalIgnoreCase)
                || loc.Contains("PMC", StringComparison.OrdinalIgnoreCase)
                || loc.Contains("Server Room", StringComparison.OrdinalIgnoreCase)
                || loc.Contains("Tủ Rack", StringComparison.OrdinalIgnoreCase);

            if (!inPmc) return (false, "NONE");

            // Infrastructure devices (UPS, AC, Camera, Fire, Switch, Lock) stay in PMC_02 even if notes mention "Server"
            string nm = name ?? string.Empty;
            bool isPassiveInfra = nm.Contains("Bộ lưu điện", StringComparison.OrdinalIgnoreCase)
                || nm.Contains("UPS", StringComparison.OrdinalIgnoreCase)
                || nm.Contains("Điều hòa", StringComparison.OrdinalIgnoreCase)
                || nm.Contains("PCCC", StringComparison.OrdinalIgnoreCase)
                || nm.Contains("Camera", StringComparison.OrdinalIgnoreCase)
                || nm.Contains("Switch", StringComparison.OrdinalIgnoreCase)
                || nm.Contains("Router", StringComparison.OrdinalIgnoreCase)
                || nm.Contains("Firewall", StringComparison.OrdinalIgnoreCase)
                || nm.Contains("Khóa", StringComparison.OrdinalIgnoreCase);
            if (isPassiveInfra) return (true, "PMC_02");

            string combined = $"{name} {systemName} {controlNote}";
            bool isServerOrAd = combined.Contains("Máy chủ", StringComparison.OrdinalIgnoreCase)
                || combined.Contains("Server", StringComparison.OrdinalIgnoreCase)
                || combined.Contains("RODC", StringComparison.OrdinalIgnoreCase)
                || combined.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase)
                || combined.Contains("DFS", StringComparison.OrdinalIgnoreCase)
                || combined.Contains("CSDL", StringComparison.OrdinalIgnoreCase)
                || combined.Contains("Domain", StringComparison.OrdinalIgnoreCase)
                || combined.Contains("ESXi", StringComparison.OrdinalIgnoreCase);

            return (true, isServerOrAd ? "PMC_02_AND_AD_06" : "PMC_02");
        }
        private record HardwareAgeInfo(string EquipYear, string YearsUsed, string Note);

        public static List<ParsedItAssetItem> ParseDanhMucTaiSan(Stream xlsxStream)
        {
            var items = new List<ParsedItAssetItem>();
            using var wb = new XSSFWorkbook(xlsxStream);

            // 1. Pre-load NămTB reference lookup (Model -> EquipYear / YearsUsed / Note)
            var ageLookup = LoadHardwareAgeLookup(wb);

            for (int s = 0; s < wb.NumberOfSheets; s++)
            {
                var sheet = wb.GetSheetAt(s);
                string sheetName = sheet.SheetName ?? string.Empty;
                int headerRowIdx = FindHeaderRow(sheet);
                if (headerRowIdx < 0) continue;

                for (int r = headerRowIdx + 1; r <= sheet.LastRowNum; r++)
                {
                    var row = sheet.GetRow(r);
                    if (row == null) continue;
                    string col0 = CellStr(row, 0);
                    string col1 = CellStr(row, 1);
                    string col2 = CellStr(row, 2);
                    if (string.IsNullOrWhiteSpace(col1) && string.IsNullOrWhiteSpace(col2)) continue;
                    if (!int.TryParse(col0.Trim(), out int stt) || stt <= 0) continue;

                    if (sheetName.Contains("DMHTTT", StringComparison.OrdinalIgnoreCase))
                    {
                        items.Add(new ParsedItAssetItem
                        {
                            Id = $"ast-sys-{stt}",
                            AssetCode = $"HTTT-{stt:D2}",
                            Name = col1,
                            Category = "SYSTEM",
                            Classification = string.IsNullOrWhiteSpace(col2) ? "CAP_DO_2" : $"CAP_DO_{col2}",
                            SystemName = col1,
                            Owner = CellStr(row, 4),
                            ControlNote = $"{CellStr(row, 3)} | {CellStr(row, 5)}".Trim(' ', '|')
                        });
                    }
                    else if (sheetName.Contains("TSPM", StringComparison.OrdinalIgnoreCase))
                    {
                        items.Add(new ParsedItAssetItem
                        {
                            Id = $"ast-sw-{stt}",
                            AssetCode = $"TSPM-{stt:D2}",
                            Name = col1,
                            Category = "SOFTWARE",
                            Classification = "INTERNAL",
                            Location = CellStr(row, 5),
                            Owner = CellStr(row, 6),
                            SystemName = CellStr(row, 7),
                            ControlNote = $"{CellStr(row, 3)} | {CellStr(row, 4)} | {CellStr(row, 2)}".Trim(' ', '|')
                        });
                    }
                    else if (sheetName.Contains("TSVL-MayPC", StringComparison.OrdinalIgnoreCase))
                    {
                        string code = string.IsNullOrWhiteSpace(col1) ? $"PC-{stt:D3}" : col1;
                        string modelName = string.IsNullOrWhiteSpace(col2) ? code : col2;
                        string equipYear = CellStr(row, 3);
                        string kaspersky = CellStr(row, 4);
                        string ipAddr = CellStr(row, 5);
                        string domainName = CellStr(row, 6);
                        string osName = CellStr(row, 7);
                        string adUser = CellStr(row, 8);
                        string staff = CellStr(row, 9);
                        string dept = CellStr(row, 10);
                        string upgrade11 = CellStr(row, 11);

                        ageLookup.TryGetValue(modelName.Trim(), out var ageInfo);
                        string warranty = !string.IsNullOrWhiteSpace(upgrade11)
                            ? $"Cần nâng cấp/Thay thế (Năm {equipYear})"
                            : (ageInfo != null && int.TryParse(ageInfo.YearsUsed, out int yrs) && yrs >= 6
                                ? $"Hết bảo hành ({ageInfo.YearsUsed} năm sử dụng)"
                                : $"Trang bị {equipYear}");

                        items.Add(new ParsedItAssetItem
                        {
                            Id = $"ast-pc-{code}",
                            AssetCode = code,
                            Name = modelName,
                            Category = "PHYSICAL",
                            Classification = "INTERNAL",
                            Location = string.IsNullOrWhiteSpace(dept) ? "Trạm làm việc" : dept,
                            WarrantyStatus = warranty,
                            Owner = !string.IsNullOrWhiteSpace(staff) ? staff : adUser,
                            SystemName = !string.IsNullOrWhiteSpace(domainName) ? domainName : "Máy trạm Domain",
                            ControlNote = $"IP: {ipAddr} | OS: {osName} | Kaspersky: {kaspersky} | AD: {adUser}" +
                                          (ageInfo != null && !string.IsNullOrWhiteSpace(ageInfo.Note) ? $" | {ageInfo.Note}" : string.Empty)
                        });
                    }
                    else if (sheetName.Contains("TSVL", StringComparison.OrdinalIgnoreCase))
                    {
                        string code = string.IsNullOrWhiteSpace(col1) ? $"TSVL-{stt:D2}" : col1;
                        string assetName = string.IsNullOrWhiteSpace(col2) ? code : col2;
                        string loc = CellStr(row, 3);
                        string sys = CellStr(row, 7);
                        string note = $"{CellStr(row, 4)} | {CellStr(row, 8)}".Trim(' ', '|');
                        var (inPmc, profile) = InferMonitoringProfile("PHYSICAL", assetName, loc, sys, note, $"ast-phy-{code}");
                        items.Add(new ParsedItAssetItem
                        {
                            Id = $"ast-phy-{code}",
                            AssetCode = code,
                            Name = assetName,
                            Category = "PHYSICAL",
                            Classification = "INTERNAL",
                            Location = loc,
                            WarrantyStatus = CellStr(row, 5),
                            Owner = CellStr(row, 6),
                            SystemName = sys,
                            ControlNote = note,
                            InServerRoom = inPmc,
                            MonitoringProfile = profile
                        });
                    }
                    else if (sheetName.Contains("TSTT", StringComparison.OrdinalIgnoreCase))
                    {
                        string clsRaw = col2.ToLowerInvariant();
                        string cls = clsRaw.Contains("cá nhân") || clsRaw.Contains("mật") ? "CONFIDENTIAL" : "INTERNAL";
                        items.Add(new ParsedItAssetItem
                        {
                            Id = $"ast-dat-{stt}",
                            AssetCode = $"TSTT-{stt:D2}",
                            Name = col1,
                            Category = "DATA",
                            Classification = cls,
                            Location = CellStr(row, 4),
                            SystemName = CellStr(row, 6),
                            Owner = CellStr(row, 7),
                            ControlNote = $"{col2} | {CellStr(row, 5)} | {CellStr(row, 3)}".Trim(' ', '|')
                        });
                    }
                }
            }

            return items;
        }

        private static Dictionary<string, HardwareAgeInfo> LoadHardwareAgeLookup(IWorkbook wb)
        {
            var dict = new Dictionary<string, HardwareAgeInfo>(StringComparer.OrdinalIgnoreCase);
            for (int s = 0; s < wb.NumberOfSheets; s++)
            {
                var sheet = wb.GetSheetAt(s);
                if (!(sheet.SheetName ?? string.Empty).Contains("NămTB", StringComparison.OrdinalIgnoreCase)) continue;
                for (int r = 1; r <= sheet.LastRowNum; r++)
                {
                    var row = sheet.GetRow(r);
                    if (row == null) continue;
                    string model = CellStr(row, 1);
                    if (string.IsNullOrWhiteSpace(model)) continue;
                    dict[model.Trim()] = new HardwareAgeInfo(CellStr(row, 2), CellStr(row, 3), CellStr(row, 4));
                }
            }
            return dict;
        }

        public static byte[] ExportDanhMucTaiSan(IEnumerable<ParsedItAssetItem> assets)
        {
            var list = assets.ToList();
            using var wb = new XSSFWorkbook();

            var headerStyle = wb.CreateCellStyle();
            var font = wb.CreateFont();
            font.IsBold = true;
            headerStyle.SetFont(font);

            void WriteSheet(string name, string[] headers, List<ParsedItAssetItem> rows, Func<ParsedItAssetItem, int, string[]> mapRow)
            {
                var sh = wb.CreateSheet(name);
                var hr = sh.CreateRow(0);
                for (int c = 0; c < headers.Length; c++)
                {
                    var cell = hr.CreateCell(c);
                    cell.SetCellValue(headers[c]);
                    cell.CellStyle = headerStyle;
                }
                for (int i = 0; i < rows.Count; i++)
                {
                    var dr = sh.CreateRow(i + 1);
                    var vals = mapRow(rows[i], i + 1);
                    for (int c = 0; c < vals.Length; c++)
                    {
                        dr.CreateCell(c).SetCellValue(vals[c] ?? string.Empty);
                    }
                }
                for (int c = 0; c < headers.Length; c++)
                {
                    sh.SetColumnWidth(c, c == 0 ? 1800 : 6500);
                }
            }

            WriteSheet("Mau01_DMHTTT",
                new[] { "Stt", "Tên hệ thống thông tin", "Cấp độ / Phân loại", "Căn cứ / Ghi chú", "Bộ phận quản lý", "Nơi đặt" },
                list.Where(a => a.Category == "SYSTEM").ToList(),
                (a, i) => new[] { i.ToString(), a.Name, a.Classification, a.ControlNote, a.Owner, a.Location });

            WriteSheet("Mau02_TSPM",
                new[] { "Stt", "Tên phần mềm", "Nơi đặt / Lưu trữ", "Bộ phận quản lý", "Thuộc hệ thống thông tin", "Phiên bản / Bản quyền / Ghi chú" },
                list.Where(a => a.Category == "SOFTWARE").ToList(),
                (a, i) => new[] { i.ToString(), a.Name, a.Location, a.Owner, a.SystemName, a.ControlNote });

            WriteSheet("Mau 03_TSVL",
                new[] { "Stt", "Mã TS", "Tên tài sản vật lý", "Vị trí lắp đặt", "Tình trạng BH/BT", "Bộ phận quản lý", "Thuộc hệ thống / Domain", "Ghi chú / Cấu hình" },
                list.Where(a => a.Category == "PHYSICAL").ToList(),
                (a, i) => new[] { i.ToString(), a.AssetCode, a.Name, a.Location, a.WarrantyStatus, a.Owner, a.SystemName, a.ControlNote });

            WriteSheet("Mau 04_TSTT",
                new[] { "Stt", "Tên tài sản thông tin", "Phân loại thông tin", "Nơi lưu trữ", "Thuộc hệ thống thông tin", "Bộ phận quản lý", "Ghi chú" },
                list.Where(a => a.Category == "DATA").ToList(),
                (a, i) => new[] { i.ToString(), a.Name, a.Classification, a.Location, a.SystemName, a.Owner, a.ControlNote });

            WriteSheet("TongHop_TSCNTT",
                new[] { "STT", "Mã TS", "Tên tài sản", "Nhóm (5 Bậc)", "Phân loại", "Vị trí", "Tình trạng BH", "Hệ thống", "Đơn vị quản lý", "Ghi chú" },
                list,
                (a, i) => new[] { i.ToString(), a.AssetCode, a.Name, a.Category, a.Classification, a.Location, a.WarrantyStatus, a.SystemName, a.Owner, a.ControlNote });

            using var ms = new MemoryStream();
            wb.Write(ms, leaveOpen: true);
            return ms.ToArray();
        }

        private static int FindHeaderRow(ISheet sheet)
        {
            for (int r = 0; r <= Math.Min(12, sheet.LastRowNum); r++)
            {
                var row = sheet.GetRow(r);
                if (row == null) continue;
                if (CellStr(row, 0).Equals("Stt", StringComparison.OrdinalIgnoreCase)) return r;
            }
            return -1;
        }

        private static string CellStr(IRow row, int idx)
        {
            var cell = row.GetCell(idx);
            if (cell == null) return string.Empty;
            return cell.CellType switch
            {
                CellType.Numeric => cell.NumericCellValue.ToString(),
                CellType.Boolean => cell.BooleanCellValue.ToString(),
                _ => cell.ToString()?.Trim() ?? string.Empty
            };
        }
    }
}
