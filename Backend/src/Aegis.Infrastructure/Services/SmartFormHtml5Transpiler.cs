using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Aegis.Domain.Entities;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace Aegis.Infrastructure.Services;

/// <summary>
/// OCP Transform Pipe Strategy for SmartForm HTML5 Canonical IR.
/// </summary>
public interface ITransformPipeStrategy
{
    IReadOnlyList<string> Aliases { get; }
    string Apply(string input, string? arg);
}

public static class SmartFormHtml5Transpiler
{
    private static readonly List<ITransformPipeStrategy> Pipes = new()
    {
        new UpperPipe(),
        new LowerPipe(),
        new TitlePipe(),
        new VietnameseCurrencyWordsPipe(),
        new NumberFormatPipe(),
        new DateFormatVnPipe(),
        new MaskPipe()
    };

    public static IReadOnlyList<VariableAliasMapping> GetDefaultAliasCatalog(Guid tenantId) => new List<VariableAliasMapping>
    {
        new() { TenantId = tenantId, AliasName = "Họ và tên", CanonicalKey = "Customer.FullName", SourceDomain = "CUSTOMER" },
        new() { TenantId = tenantId, AliasName = "HoVaTen", CanonicalKey = "Customer.FullName", SourceDomain = "CUSTOMER" },
        new() { TenantId = tenantId, AliasName = "HO_TEN", CanonicalKey = "Customer.FullName", SourceDomain = "CUSTOMER" },
        new() { TenantId = tenantId, AliasName = "Số CCCD", CanonicalKey = "Customer.CccdNumber", SourceDomain = "CUSTOMER" },
        new() { TenantId = tenantId, AliasName = "SO_CCCD", CanonicalKey = "Customer.CccdNumber", SourceDomain = "CUSTOMER" },
        new() { TenantId = tenantId, AliasName = "Địa chỉ", CanonicalKey = "Customer.Address", SourceDomain = "CUSTOMER" },
        new() { TenantId = tenantId, AliasName = "Số tiền", CanonicalKey = "Contract.Amount", DefaultPipes = "SO(0)", SourceDomain = "CUSTOMER" },
        new() { TenantId = tenantId, AliasName = "SO_TIEN", CanonicalKey = "Contract.Amount", DefaultPipes = "SO(0)", SourceDomain = "CUSTOMER" },
        new() { TenantId = tenantId, AliasName = "Tên đơn vị", CanonicalKey = "Org.Name", SourceDomain = "ORG" },
        new() { TenantId = tenantId, AliasName = "Chi nhánh", CanonicalKey = "Org.Name", SourceDomain = "ORG" },
        new() { TenantId = tenantId, AliasName = "Đối tác", CanonicalKey = "Partner.Name", SourceDomain = "PARTNER" },
        new() { TenantId = tenantId, AliasName = "Người lập", CanonicalKey = "Staff.MakerName", SourceDomain = "STAFF" },
        new() { TenantId = tenantId, AliasName = "Người kiểm duyệt", CanonicalKey = "Staff.CheckerName", SourceDomain = "STAFF" },
        new() { TenantId = tenantId, AliasName = "Đầu năm", CanonicalKey = "DauNam", DefaultPipes = "SO(0)", SourceDomain = "TABLE" },
        new() { TenantId = tenantId, AliasName = "Cuối năm", CanonicalKey = "CuoiNam", DefaultPipes = "SO(0)", SourceDomain = "TABLE" },
    };

    /// <summary>
    /// Transpiles legacy template syntaxes ([Biến#Hàm], «Var», MERGEFIELD Var \* Upper, {{Var}})
    /// into ONE HTML5 Canonical IR using data-aegis-* attributes.
    /// </summary>
    public static string TranspileToHtml5Ir(string legacyTemplate, IEnumerable<VariableAliasMapping>? aliasCatalog = null)
    {
        if (string.IsNullOrWhiteSpace(legacyTemplate)) return string.Empty;

        var aliasMap = (aliasCatalog ?? GetDefaultAliasCatalog(Guid.Empty))
            .Where(a => a.IsActive)
            .GroupBy(a => a.AliasName.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        string ResolveSpan(string rawToken, string varRaw, string? pipeRaw)
        {
            var varTrim = varRaw.Trim();
            var canonical = aliasMap.TryGetValue(varTrim, out var mapped) ? mapped.CanonicalKey : varTrim;
            var pipes = !string.IsNullOrWhiteSpace(pipeRaw)
                ? pipeRaw.Trim()
                : (mapped?.DefaultPipes ?? string.Empty);

            var pipeAttr = string.IsNullOrWhiteSpace(pipes) ? "" : $" data-aegis-pipes=\"{WebUtility.HtmlEncode(pipes)}\"";
            return $"<span data-aegis-var=\"{WebUtility.HtmlEncode(canonical)}\"{pipeAttr} data-aegis-legacy=\"{WebUtility.HtmlEncode(rawToken)}\">[{WebUtility.HtmlEncode(canonical)}]</span>";
        }

        var html = legacyTemplate;

        // 1. Word MERGEFIELD: MERGEFIELD HoVaTen \* Upper
        html = Regex.Replace(html, @"MERGEFIELD\s+([A-Za-z0-9_.]+)(?:\s+\\\*\s+([A-Za-z0-9_]+))?", m =>
            ResolveSpan(m.Value, m.Groups[1].Value, m.Groups[2].Success ? m.Groups[2].Value : null),
            RegexOptions.IgnoreCase);

        // 2. Guillemets: «HoVaTen» or «HoVaTen#INHOA»
        html = Regex.Replace(html, @"«([^»#]+)(?:#([^»]+))?»", m =>
            ResolveSpan(m.Value, m.Groups[1].Value, m.Groups[2].Success ? m.Groups[2].Value : null));

        // 3. Vietnamese Bracket + Pipe: [Họ và tên#INHOA], [Số tiền#Bằng chữ], [Ngày ký#NGAY_CHU]
        html = Regex.Replace(html, @"\[([^\[\]#]+)(?:#([^\[\]]+))?\]", m =>
            ResolveSpan(m.Value, m.Groups[1].Value, m.Groups[2].Success ? m.Groups[2].Value : null));

        // 4. Mustache {{Var}} or {{Var|Pipe}} (skip {{#table:...}} and {{/table}})
        html = Regex.Replace(html, @"\{\{(?!#|/)([A-Za-z0-9_.]+)(?:\|([^}]+))?\}\}", m =>
            ResolveSpan(m.Value, m.Groups[1].Value, m.Groups[2].Success ? m.Groups[2].Value : null));

        return html;
    }

    public static string ApplyPipeChain(string value, string? pipeChain)
    {
        if (string.IsNullOrWhiteSpace(pipeChain)) return value;
        var current = value ?? string.Empty;
        var tokens = pipeChain.Split(new[] { '|', '/' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var token in tokens)
        {
            var m = Regex.Match(token, @"^([^\(]+)(?:\(([^\)]*)\))?$");
            if (!m.Success) continue;
            var fnName = m.Groups[1].Value.Trim();
            var arg = m.Groups[2].Success ? m.Groups[2].Value.Trim() : null;

            var strategy = Pipes.FirstOrDefault(p => p.Aliases.Any(a => string.Equals(a, fnName, StringComparison.OrdinalIgnoreCase)));
            if (strategy != null)
                current = strategy.Apply(current, arg);
        }
        return current;
    }

    /// <summary>
    /// Renders HTML5 Canonical IR: evaluates data-aegis-if, expands data-aegis-repeat="row" tables
    /// (including data-aegis-expr="row.CuoiNam - row.DauNam" and tfoot data-aegis-agg="SUM(...)"),
    /// and substitutes inline data-aegis-var spans with Transform Pipes.
    /// </summary>
    public static string RenderHtml5Ir(
        string html5Ir,
        IDictionary<string, string> variables,
        IReadOnlyDictionary<string, List<Dictionary<string, string>>>? tables = null)
    {
        if (string.IsNullOrWhiteSpace(html5Ir)) return string.Empty;
        var output = html5Ir;

        // 1. Conditional <section data-aegis-if="Key == true">...</section>
        output = Regex.Replace(output, @"<section\b[^>]*data-aegis-if=""([^""]+)""[^>]*>([\s\S]*?)</section>", m =>
        {
            var cond = m.Groups[1].Value.Trim();
            var parts = cond.Split("==", StringSplitOptions.TrimEntries);
            if (parts.Length == 2 && variables.TryGetValue(parts[0], out var val))
                return string.Equals(val, parts[1], StringComparison.OrdinalIgnoreCase) ? m.Groups[2].Value : string.Empty;
            return variables.TryGetValue(cond, out var boolVal) && string.Equals(boolVal, "true", StringComparison.OrdinalIgnoreCase)
                ? m.Groups[2].Value : string.Empty;
        }, RegexOptions.IgnoreCase);

        // 2. Dynamic Tables <table data-aegis-table="Name">...<tbody data-aegis-repeat="row">...</tbody>...<tfoot>...</tfoot></table>
        if (tables != null)
        {
            output = Regex.Replace(output, @"<table\b[^>]*data-aegis-table=""([^""]+)""[^>]*>([\s\S]*?)</table>", tblMatch =>
            {
                var tableName = tblMatch.Groups[1].Value;
                var tableInner = tblMatch.Groups[2].Value;
                tables.TryGetValue(tableName, out var rows);
                rows ??= new List<Dictionary<string, string>>();

                // Expand tbody repeat
                tableInner = Regex.Replace(tableInner, @"<tbody\b[^>]*data-aegis-repeat=""row""[^>]*>([\s\S]*?)</tbody>", tbodyMatch =>
                {
                    var rowTemplate = tbodyMatch.Groups[1].Value;
                    var sb = new StringBuilder("<tbody>");
                    for (int i = 0; i < rows.Count; i++)
                    {
                        var row = rows[i];
                        var renderedRow = RenderRowTokens(rowTemplate, row, i + 1);
                        sb.Append(renderedRow);
                    }
                    sb.Append("</tbody>");
                    return sb.ToString();
                }, RegexOptions.IgnoreCase);

                // Evaluate tfoot aggregates
                tableInner = Regex.Replace(tableInner, @"<tfoot\b[^>]*>([\s\S]*?)</tfoot>", tfootMatch =>
                {
                    var footInner = Regex.Replace(tfootMatch.Groups[1].Value,
                        @"<span\b[^>]*data-aegis-agg=""([^""]+)""(?:[^>]*data-aegis-pipes=""([^""]*)"")?[^>]*>[\s\S]*?</span>",
                        aggMatch =>
                        {
                            var aggExpr = aggMatch.Groups[1].Value.Trim();
                            var pipes = aggMatch.Groups[2].Success ? aggMatch.Groups[2].Value : null;
                            var val = EvaluateAggregate(aggExpr, rows);
                            var formatted = ApplyPipeChain(val.ToString(CultureInfo.InvariantCulture), pipes);
                            return $"<span>{WebUtility.HtmlEncode(formatted)}</span>";
                        }, RegexOptions.IgnoreCase);
                    return $"<tfoot>{footInner}</tfoot>";
                }, RegexOptions.IgnoreCase);

                return $"<table data-aegis-table=\"{WebUtility.HtmlEncode(tableName)}\">{tableInner}</table>";
            }, RegexOptions.IgnoreCase);
        }

        // 3. Inline <span data-aegis-var="..." data-aegis-pipes="...">...</span>
        output = Regex.Replace(output,
            @"<span\b[^>]*data-aegis-var=""([^""]+)""([^>]*)>[\s\S]*?</span>",
            m =>
            {
                var varKey = m.Groups[1].Value;
                var attrs = m.Groups[2].Value;
                var pipes = ExtractAttr(attrs, "data-aegis-pipes");
                var fallback = ExtractAttr(attrs, "data-aegis-fallback") ?? string.Empty;
                var raw = variables.TryGetValue(varKey, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;
                var transformed = ApplyPipeChain(raw, pipes);
                return $"<span data-aegis-var=\"{WebUtility.HtmlEncode(varKey)}\">{WebUtility.HtmlEncode(transformed)}</span>";
            }, RegexOptions.IgnoreCase);

        return output;
    }

    /// <summary>
    /// Generates an .xlsx workbook with real Excel =SUM(...) formulas for dynamic tables such as {STT, Chỉ tiêu, Đầu năm, Cuối năm, Tăng/Giảm}.
    /// </summary>
    public static byte[] RenderXlsxBytes(
        string sheetTitle,
        IReadOnlyList<string> headers,
        IReadOnlyList<Dictionary<string, string>> rows,
        IReadOnlyList<string>? sumColumns = null)
    {
        using var wb = new XSSFWorkbook();
        var sheet = wb.CreateSheet(string.IsNullOrWhiteSpace(sheetTitle) ? "SmartForm" : sheetTitle[..Math.Min(30, sheetTitle.Length)]);

        var headerStyle = wb.CreateCellStyle();
        var boldFont = wb.CreateFont();
        boldFont.IsBold = true;
        headerStyle.SetFont(boldFont);

        var headerRow = sheet.CreateRow(0);
        for (int c = 0; c < headers.Count; c++)
        {
            var cell = headerRow.CreateCell(c);
            cell.SetCellValue(headers[c]);
            cell.CellStyle = headerStyle;
        }

        for (int r = 0; r < rows.Count; r++)
        {
            var excelRow = sheet.CreateRow(r + 1);
            var dict = rows[r];
            for (int c = 0; c < headers.Count; c++)
            {
                var h = headers[c];
                var cell = excelRow.CreateCell(c);
                if (string.Equals(h, "STT", StringComparison.OrdinalIgnoreCase))
                {
                    cell.SetCellValue(r + 1);
                }
                else if (dict.TryGetValue(h, out var rawVal) && double.TryParse(rawVal, NumberStyles.Any, CultureInfo.InvariantCulture, out var num))
                {
                    cell.SetCellValue(num);
                }
                else
                {
                    cell.SetCellValue(dict.TryGetValue(h, out var strVal) ? strVal : string.Empty);
                }
            }
        }

        if (sumColumns != null && sumColumns.Count > 0 && rows.Count > 0)
        {
            var sumRow = sheet.CreateRow(rows.Count + 1);
            sumRow.CreateCell(0).SetCellValue("Tổng cộng");
            sumRow.GetCell(0).CellStyle = headerStyle;
            for (int c = 0; c < headers.Count; c++)
            {
                if (sumColumns.Contains(headers[c], StringComparer.OrdinalIgnoreCase))
                {
                    var colLetter = ((char)('A' + c)).ToString();
                    var cell = sumRow.CreateCell(c);
                    cell.SetCellFormula($"SUM({colLetter}2:{colLetter}{rows.Count + 1})");
                    cell.CellStyle = headerStyle;
                }
            }
        }

        using var ms = new MemoryStream();
        wb.Write(ms);
        return ms.ToArray();
    }

    private static string RenderRowTokens(string rowTemplate, Dictionary<string, string> row, int index)
    {
        var res = Regex.Replace(rowTemplate,
            @"<span\b[^>]*data-aegis-var=""row\.([^""]+)""([^>]*)>[\s\S]*?</span>",
            m =>
            {
                var col = m.Groups[1].Value;
                var pipes = ExtractAttr(m.Groups[2].Value, "data-aegis-pipes");
                var raw = col == "_index" ? index.ToString() : (row.TryGetValue(col, out var v) ? v : string.Empty);
                return $"<span>{WebUtility.HtmlEncode(ApplyPipeChain(raw, pipes))}</span>";
            }, RegexOptions.IgnoreCase);

        res = Regex.Replace(res,
            @"<span\b[^>]*data-aegis-expr=""([^""]+)""([^>]*)>[\s\S]*?</span>",
            m =>
            {
                var expr = m.Groups[1].Value;
                var pipes = ExtractAttr(m.Groups[2].Value, "data-aegis-pipes");
                var val = EvaluateRowExpr(expr, row);
                return $"<span>{WebUtility.HtmlEncode(ApplyPipeChain(val.ToString(CultureInfo.InvariantCulture), pipes))}</span>";
            }, RegexOptions.IgnoreCase);

        return res;
    }

    private static double EvaluateRowExpr(string expr, Dictionary<string, string> row)
    {
        var clean = expr.Replace("row.", "", StringComparison.OrdinalIgnoreCase).Trim();
        if (clean.Contains('-'))
        {
            var parts = clean.Split('-', 2, StringSplitOptions.TrimEntries);
            return GetNum(row, parts[0]) - GetNum(row, parts[1]);
        }
        if (clean.Contains('+'))
        {
            var parts = clean.Split('+', 2, StringSplitOptions.TrimEntries);
            return GetNum(row, parts[0]) + GetNum(row, parts[1]);
        }
        return GetNum(row, clean);
    }

    private static double EvaluateAggregate(string aggExpr, List<Dictionary<string, string>> rows)
    {
        var m = Regex.Match(aggExpr, @"^(SUM|AVG|COUNT)\(([^\)]+)\)$", RegexOptions.IgnoreCase);
        if (!m.Success) return 0;
        var fn = m.Groups[1].Value.ToUpperInvariant();
        var inner = m.Groups[2].Value.Trim();
        if (fn == "COUNT") return rows.Count;
        if (rows.Count == 0) return 0;
        var sum = rows.Sum(r => EvaluateRowExpr(inner, r));
        return fn == "AVG" ? sum / rows.Count : sum;
    }

    private static double GetNum(Dictionary<string, string> row, string key) =>
        row.TryGetValue(key, out var s) && double.TryParse(s.Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0;

    private static string? ExtractAttr(string attrs, string attrName)
    {
        var m = Regex.Match(attrs, $@"{attrName}=""([^""]*)""", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value : null;
    }

    // ── OCP Pipe Implementations ──────────────────────────────────────────────
    private sealed class UpperPipe : ITransformPipeStrategy
    {
        public IReadOnlyList<string> Aliases => new[] { "INHOA", "UPPER" };
        public string Apply(string input, string? arg) => input.ToUpper(CultureInfo.GetCultureInfo("vi-VN"));
    }

    private sealed class LowerPipe : ITransformPipeStrategy
    {
        public IReadOnlyList<string> Aliases => new[] { "THUONG", "LOWER" };
        public string Apply(string input, string? arg) => input.ToLower(CultureInfo.GetCultureInfo("vi-VN"));
    }

    private sealed class TitlePipe : ITransformPipeStrategy
    {
        public IReadOnlyList<string> Aliases => new[] { "TITLE", "CHU_HOA_DAU" };
        public string Apply(string input, string? arg) => CultureInfo.GetCultureInfo("vi-VN").TextInfo.ToTitleCase(input.ToLowerInvariant());
    }

    private sealed class NumberFormatPipe : ITransformPipeStrategy
    {
        public IReadOnlyList<string> Aliases => new[] { "SO", "NUM" };
        public string Apply(string input, string? arg)
        {
            if (!double.TryParse(input.Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out var num)) return input;
            var dec = int.TryParse(arg, out var d) ? d : 0;
            return num.ToString($"N{dec}", CultureInfo.InvariantCulture);
        }
    }

    private sealed class DateFormatVnPipe : ITransformPipeStrategy
    {
        public IReadOnlyList<string> Aliases => new[] { "NGAY_VN", "NGAY_CHU" };
        public string Apply(string input, string? arg)
        {
            if (!DateTime.TryParse(input, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) return input;
            return $"ngày {dt:dd} tháng {dt:MM} năm {dt:yyyy}";
        }
    }

    private sealed class MaskPipe : ITransformPipeStrategy
    {
        public IReadOnlyList<string> Aliases => new[] { "CHE", "MASK" };
        public string Apply(string input, string? arg)
        {
            var keep = int.TryParse(arg, out var k) ? k : 4;
            if (input.Length <= keep) return input;
            return new string('*', input.Length - keep) + input[^keep..];
        }
    }

    private sealed class VietnameseCurrencyWordsPipe : ITransformPipeStrategy
    {
        public IReadOnlyList<string> Aliases => new[] { "BANG_CHU", "Bằng chữ", "VN_WORDS" };
        private static readonly string[] Digits = { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };
        private static readonly string[] Units = { "", "nghìn", "triệu", "tỷ", "nghìn tỷ" };

        public string Apply(string input, string? arg)
        {
            if (!long.TryParse(input.Replace(",", "").Replace(".", "").Trim(), out var n)) return input;
            if (n == 0) return "Không đồng chẵn";
            bool neg = n < 0;
            n = Math.Abs(n);

            var groups = new List<int>();
            while (n > 0) { groups.Add((int)(n % 1000)); n /= 1000; }

            var parts = new List<string>();
            for (int i = groups.Count - 1; i >= 0; i--)
            {
                if (groups[i] == 0) continue;
                var block = ReadThreeDigits(groups[i], i < groups.Count - 1);
                var unit = i < Units.Length ? Units[i] : "";
                parts.Add(string.IsNullOrEmpty(unit) ? block : $"{block} {unit}");
            }

            var text = string.Join(" ", parts).Trim();
            if (neg) text = "âm " + text;
            return char.ToUpper(text[0]) + text[1..] + " đồng chẵn";
        }

        private static string ReadThreeDigits(int num, bool readZeroHundred)
        {
            int h = num / 100, t = (num % 100) / 10, u = num % 10;
            var sb = new StringBuilder();
            if (h > 0 || readZeroHundred)
            {
                sb.Append(Digits[h]).Append(" trăm ");
                if (t == 0 && u > 0) sb.Append("linh ");
            }
            if (t > 1)
            {
                sb.Append(Digits[t]).Append(" mươi ");
                if (u == 1) sb.Append("mốt");
                else if (u == 5) sb.Append("lăm");
                else if (u > 0) sb.Append(Digits[u]);
            }
            else if (t == 1)
            {
                sb.Append("mười ");
                if (u == 5) sb.Append("lăm");
                else if (u > 0) sb.Append(Digits[u]);
            }
            else if (u > 0)
            {
                sb.Append(Digits[u]);
            }
            return sb.ToString().Trim();
        }
    }
}
