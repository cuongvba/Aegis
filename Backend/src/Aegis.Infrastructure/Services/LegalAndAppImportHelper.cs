using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using NPOI.XWPF.UserModel;

namespace Aegis.Infrastructure.Services
{
    public class ParsedLegalDocItem
    {
        public string Id { get; set; } = string.Empty;
        public string Category { get; set; } = "INTERNAL_PROCESS"; // EXTERNAL_LAW, INTERNAL_PROCESS
        public string DocNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string SystemScope { get; set; } = "Hoạt động chung";
        public string IssuedDate { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string HierarchyTier { get; set; } = "ORG"; // GLOBAL, NATIONAL, SECTOR, ORG, AREA, BR_L1, BR_L2, TRAN_OFFICE
        public List<string> LinkedAppCodes { get; set; } = new();
        public string LinkedDispatchId { get; set; } = string.Empty;
        public string ElectronicDocUrl { get; set; } = string.Empty;
        public bool IsApprovedLocked { get; set; }
        public string AuditSeal { get; set; } = string.Empty;
    }

    public class ParsedAppTrackingItem
    {
        public string Id { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Uri { get; set; } = string.Empty;
        public string ExecutablePath { get; set; } = string.Empty;
        public string GovernanceDocRef { get; set; } = string.Empty;
        public string DeployYear { get; set; } = string.Empty;
        public bool IsInternal { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public string Remark { get; set; } = string.Empty;
    }

    public static class LegalAndAppImportHelper
    {
        public static List<ParsedLegalDocItem> ParseLegalRegulationsDocx(Stream docxStream)
        {
            var items = new List<ParsedLegalDocItem>();
            using var doc = new XWPFDocument(docxStream);
            var tables = doc.Tables;

            int seq = 0;
            for (int tIdx = 0; tIdx < tables.Count; tIdx++)
            {
                var rows = tables[tIdx].Rows;
                if (rows.Count < 2) continue;

                var headerCells = rows[0].GetTableCells().Select(c => c.GetText().Trim()).ToList();
                bool isExternalLaw = headerCells.Any(h => h.Contains("Tên văn bản", StringComparison.OrdinalIgnoreCase));

                for (int r = 1; r < rows.Count; r++)
                {
                    var cells = rows[r].GetTableCells().Select(c => c.GetText().Trim()).ToList();
                    if (cells.Count < 3) continue;

                    string col1 = cells[1];
                    string col2 = cells[2];
                    if (string.IsNullOrWhiteSpace(col1) && string.IsNullOrWhiteSpace(col2)) continue;

                    seq++;
                    string summary = cells.Count > 3 ? cells[3] : string.Empty;
                    string issuedDate = cells.Count > 4 ? cells[4] : string.Empty;
                    string issuer = cells.Count > 5 ? cells[5] : string.Empty;
                    string tier = InferHierarchyTier(isExternalLaw, issuer, col2, col1);

                    items.Add(new ParsedLegalDocItem
                    {
                        Id = $"legal-{seq}",
                        Category = isExternalLaw ? "EXTERNAL_LAW" : "INTERNAL_PROCESS",
                        DocNumber = string.IsNullOrWhiteSpace(col2) ? $"VB-{seq:D3}" : col2,
                        Title = isExternalLaw ? $"{col1} {col2}".Trim() : (string.IsNullOrWhiteSpace(summary) ? col2 : summary),
                        SystemScope = isExternalLaw ? "Pháp luật & NHNN" : col1,
                        IssuedDate = issuedDate,
                        Issuer = issuer,
                        Summary = summary,
                        HierarchyTier = tier
                    });
                }
            }

            return items;
        }

        public static string InferHierarchyTier(bool isExternalLaw, string issuer, string docNum, string title)
        {
            string corpus = $"{issuer} {docNum} {title}".ToLowerInvariant();
            if (corpus.Contains("iso") || corpus.Contains("iec") || corpus.Contains("nist")) return "GLOBAL";
            if (corpus.Contains("-qh") || corpus.Contains("/qh") || corpus.Contains("-cp") || corpus.Contains("nđ-cp") || corpus.Contains("quốc hội") || corpus.Contains("chính phủ") || corpus.Contains("luật") || corpus.Contains("nghị định")) return "NATIONAL";
            if (corpus.Contains("/tt-") || corpus.Contains("-tt") || corpus.Contains("thông tư") || isExternalLaw || corpus.Contains("nhnn") || corpus.Contains("btttt") || corpus.Contains("công an")) return "SECTOR";
            if (corpus.Contains("khu vực") || corpus.Contains("area") || corpus.Contains("vùng")) return "AREA";
            if (corpus.Contains("chi nhánh loại 1") || corpus.Contains("br l1") || corpus.Contains("hội sở cn")) return "BR_L1";
            if (corpus.Contains("chi nhánh") || corpus.Contains("br l2") || corpus.Contains("cn ")) return "BR_L2";
            if (corpus.Contains("pgd") || corpus.Contains("phòng giao dịch") || corpus.Contains("tranoffice")) return "TRAN_OFFICE";
            return "ORG";
        }

        public static List<ParsedAppTrackingItem> ParseAppTrackingExcel(Stream xlsxStream)
        {
            var items = new List<ParsedAppTrackingItem>();
            using var wb = new XSSFWorkbook(xlsxStream);
            var sheet = wb.GetSheetAt(0);
            if (sheet == null) return items;

            for (int r = 1; r <= sheet.LastRowNum; r++)
            {
                var row = sheet.GetRow(r);
                if (row == null) continue;
                string name = CellStr(row, 2); // tenht
                if (string.IsNullOrWhiteSpace(name)) continue;

                string code = new string(name.ToUpperInvariant().Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
                if (string.IsNullOrWhiteSpace(code)) code = $"APP{r}";

                items.Add(new ParsedAppTrackingItem
                {
                    Id = $"app-{code.ToLowerInvariant()}",
                    Code = code,
                    Name = name,
                    DeployYear = CellStr(row, 1),
                    ExecutablePath = CellStr(row, 3),
                    GovernanceDocRef = CellStr(row, 4),
                    Uri = CellStr(row, 5),
                    Remark = CellStr(row, 6),
                    IsInternal = CellStr(row, 9) != "0",
                    IsActive = CellStr(row, 10) != "0"
                });
            }
            return items;
        }

        public static string NormalizeHierarchyTier(string? rawCap, string? docType, string? docNum, string? issuer, string? title)
        {
            string cap = (rawCap ?? string.Empty).Trim().ToUpperInvariant();
            if (cap is "GLOBAL" or "WORLD") return "GLOBAL";
            if (cap is "NATION" or "NATIONAL") return "NATIONAL";
            if (cap is "SECTOR" or "SETOR") return "SECTOR";
            if (cap is "ORG") return "ORG";
            if (cap is "AREA") return "AREA";
            if (cap is "BR_L1" or "BR L1") return "BR_L1";
            if (cap is "BR_L2" or "BR L2") return "BR_L2";
            if (cap is "TRAN_OFFICE" or "TRANOFFICE" or "PGD") return "TRAN_OFFICE";

            string dt = (docType ?? string.Empty).Trim().ToLowerInvariant();
            if (dt.Contains("luật") || dt.Contains("nghị định")) return "NATIONAL";
            if (dt.Contains("thông tư")) return "SECTOR";

            return InferHierarchyTier(false, issuer ?? "", docNum ?? "", title ?? "");
        }

        public static (List<ParsedLegalDocItem> LegalDocs, List<ParsedAppTrackingItem> Apps) ParsePhapLyAppWorkbook(Stream xlsxStream)
        {
            var legalDocs = new List<ParsedLegalDocItem>();
            var apps = new List<ParsedAppTrackingItem>();
            using var wb = new XSSFWorkbook(xlsxStream);

            var legalSheet = wb.GetSheet("1.VBPhapLy") ?? wb.GetSheetAt(0);
            if (legalSheet != null)
            {
                var hdrRow = legalSheet.GetRow(0);
                bool noTtCol = hdrRow != null && CellStr(hdrRow, 0).StartsWith("Hệ thống", StringComparison.OrdinalIgnoreCase);
                int off = noTtCol ? -1 : 0;

                string currentSystem = "Hoạt động chung";
                int seq = 0;
                for (int r = 1; r <= legalSheet.LastRowNum; r++)
                {
                    var row = legalSheet.GetRow(r);
                    if (row == null) continue;

                    string sys = CellStr(row, 1 + off);
                    if (!string.IsNullOrWhiteSpace(sys)) currentSystem = sys;

                    string docType = CellStr(row, 2 + off);
                    string docNum = CellStr(row, 3 + off);
                    string summary = CellStr(row, 4 + off);
                    if (string.IsNullOrWhiteSpace(docNum) && string.IsNullOrWhiteSpace(summary)) continue;

                    seq++;
                    string rawCap = CellStr(row, 7 + off);
                    string issuer = CellStr(row, 8 + off);
                    string issuedDate = CellDateStr(row, 6 + off);
                    string note = $"{CellStr(row, 5 + off)} {CellStr(row, 9 + off)}".Trim();
                    string tier = NormalizeHierarchyTier(rawCap, docType, docNum, issuer, summary);

                    legalDocs.Add(new ParsedLegalDocItem
                    {
                        Id = $"legal-xl-{seq}",
                        Category = !string.IsNullOrWhiteSpace(docType) ? docType : (tier is "NATIONAL" or "SECTOR" ? "EXTERNAL_LAW" : "INTERNAL_PROCESS"),
                        DocNumber = string.IsNullOrWhiteSpace(docNum) ? $"VB-{seq:D3}" : docNum,
                        Title = string.IsNullOrWhiteSpace(summary) ? docNum : summary,
                        SystemScope = currentSystem,
                        IssuedDate = issuedDate,
                        Issuer = issuer,
                        Summary = string.IsNullOrWhiteSpace(note) ? summary : $"{summary} ({note})",
                        HierarchyTier = tier
                    });
                }
            }

            var appSheet = wb.GetSheet("3.App");
            if (appSheet != null)
            {
                for (int r = 1; r <= appSheet.LastRowNum; r++)
                {
                    var row = appSheet.GetRow(r);
                    if (row == null) continue;
                    string name = CellStr(row, 2);
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    string code = new string(name.ToUpperInvariant().Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
                    if (string.IsNullOrWhiteSpace(code)) code = $"APP{r}";

                    apps.Add(new ParsedAppTrackingItem
                    {
                        Id = $"app-{code.ToLowerInvariant()}",
                        Code = code,
                        Name = name,
                        DeployYear = CellStr(row, 1),
                        ExecutablePath = CellStr(row, 3),
                        GovernanceDocRef = CellStr(row, 4),
                        Uri = CellStr(row, 5),
                        Remark = CellStr(row, 6),
                        IsInternal = CellStr(row, 9) != "0",
                        IsActive = CellStr(row, 10) != "0"
                    });
                }
            }

            return (legalDocs, apps);
        }

        public record ExtractedItSystemItem(string Id, string AssetCode, string Name, int DocCount);

        private static readonly HashSet<string> NonSystemCategories = new(StringComparer.OrdinalIgnoreCase)
        {
            "Hoạt động chung",
            "Pháp luật",
            "Các tài liệu CNTT liên quan khác",
            "Tài liệu quy định an toàn, bảo mật",
            "Cấp độ HTTT",
            "RRHĐ",
            "Quy trình bật tắt hệ thống",
            "Phát triển phần mềm",
            "Quản lý truy cập CSDL"
        };

        /// <summary>
        /// Extracts distinct IT system assets from the parsed 1.VBPhapLy legal document list,
        /// excluding generic governance/legal categories.
        /// </summary>
        public static List<ExtractedItSystemItem> ExtractItSystemsFromLegalDocs(IEnumerable<ParsedLegalDocItem> legalDocs)
        {
            var grouped = legalDocs
                .Where(d => !string.IsNullOrWhiteSpace(d.SystemScope) && !NonSystemCategories.Contains(d.SystemScope.Trim()))
                .GroupBy(d => d.SystemScope.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToList();

            var result = new List<ExtractedItSystemItem>(grouped.Count);
            int seq = 1;
            foreach (var g in grouped)
            {
                string name = g.Key;
                string shortHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                    System.Text.Encoding.UTF8.GetBytes(name.ToUpperInvariant())))[..6];
                result.Add(new ExtractedItSystemItem(
                    Id: $"asset-sys-vb-{shortHash.ToLowerInvariant()}",
                    AssetCode: $"HT-VB-{seq:D2}",
                    Name: name,
                    DocCount: g.Count()));
                seq++;
            }
            return result;
        }

        private static string CellDateStr(IRow row, int idx)
        {
            var cell = row.GetCell(idx);
            if (cell == null) return string.Empty;
            if (cell.CellType == CellType.Numeric)
            {
                double val = cell.NumericCellValue;
                if (val is > 20000 and < 80000)
                {
                    try { return DateTime.FromOADate(val).ToString("yyyy-MM-dd"); } catch { }
                }
            }
            string raw = CellStr(row, idx);
            return raw.Length >= 10 && raw.Contains('-') ? raw.Substring(0, 10) : raw;
        }

        private static string CellStr(IRow row, int idx)
        {
            var cell = row.GetCell(idx);
            if (cell == null) return string.Empty;
            return cell.CellType switch
            {
                CellType.Numeric => cell.NumericCellValue.ToString(),
                _ => cell.ToString()?.Trim() ?? string.Empty
            };
        }
    }
}
