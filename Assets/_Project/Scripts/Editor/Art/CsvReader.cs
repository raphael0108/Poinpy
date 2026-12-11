using System.Collections.Generic;
using System.Text;

namespace Poinpy.Editor.Art
{
    /// <summary>Parser CSV tối giản: bỏ BOM, hỗ trợ ô trong ngoặc kép, bỏ dòng trống.</summary>
    public static class CsvReader
    {
        public static List<string[]> Parse(string text)
        {
            var rows = new List<string[]>();
            if (string.IsNullOrEmpty(text)) return rows;
            if (text[0] == '﻿') text = text.Substring(1);

            var cells = new List<string>();
            var cell = new StringBuilder();
            var inQuotes = false;

            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else cell.Append(c);
                    continue;
                }

                switch (c)
                {
                    case '"': inQuotes = true; break;
                    case ',': cells.Add(cell.ToString().Trim()); cell.Clear(); break;
                    case '\r': break;
                    case '\n': EndRow(rows, cells, cell); break;
                    default: cell.Append(c); break;
                }
            }
            EndRow(rows, cells, cell);
            return rows;
        }

        /// <summary>Các dòng dữ liệu dạng dictionary theo header (key không phân biệt hoa thường).</summary>
        public static List<Dictionary<string, string>> ParseWithHeader(string text)
        {
            var result = new List<Dictionary<string, string>>();
            var rows = Parse(text);
            if (rows.Count == 0) return result;

            var header = rows[0];
            for (var r = 1; r < rows.Count; r++)
            {
                var dict = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
                for (var c = 0; c < header.Length; c++)
                    dict[header[c]] = c < rows[r].Length ? rows[r][c] : string.Empty;
                result.Add(dict);
            }
            return result;
        }

        /// <summary>Ghép 1 ô CSV, thêm ngoặc kép khi cần.</summary>
        public static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static void EndRow(List<string[]> rows, List<string> cells, StringBuilder cell)
        {
            cells.Add(cell.ToString().Trim());
            cell.Clear();
            var empty = true;
            foreach (var s in cells)
            {
                if (s.Length > 0) { empty = false; break; }
            }
            if (!empty) rows.Add(cells.ToArray());
            cells.Clear();
        }
    }
}
