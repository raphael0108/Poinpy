using System;
using System.Collections.Generic;
using System.Text;

namespace Poinpy.Core
{
    /// <summary>
    /// Bảng chuỗi đọc từ CSV: dòng đầu là <c>key,vi,en,...</c>; mỗi dòng sau là một chuỗi.
    /// Hỗ trợ ô trong ngoặc kép (có dấu phẩy, <c>""</c> = một dấu kép), CRLF, dòng trống và dòng bắt đầu bằng <c>#</c>.
    /// Chuỗi <c>\n</c> (hai ký tự) trong ô được đổi thành xuống dòng.
    /// </summary>
    public class LocalizationTable
    {
        private readonly Dictionary<string, Dictionary<string, string>> byLanguage =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<string> Languages => byLanguage.Keys;

        public int Count(string language) =>
            byLanguage.TryGetValue(language, out var map) ? map.Count : 0;

        public bool TryGet(string language, string key, out string text)
        {
            text = null;
            return language != null && key != null
                   && byLanguage.TryGetValue(language, out var map)
                   && map.TryGetValue(key, out text)
                   && !string.IsNullOrEmpty(text);
        }

        public static LocalizationTable Parse(string csv)
        {
            var table = new LocalizationTable();
            if (string.IsNullOrEmpty(csv)) return table;

            var rows = ReadRows(csv);
            if (rows.Count == 0) return table;

            var header = rows[0];
            for (var c = 1; c < header.Count; c++)
            {
                var lang = header[c].Trim();
                if (lang.Length > 0 && !table.byLanguage.ContainsKey(lang))
                    table.byLanguage[lang] = new Dictionary<string, string>();
            }

            for (var r = 1; r < rows.Count; r++)
            {
                var row = rows[r];
                var key = row.Count > 0 ? row[0].Trim() : string.Empty;
                if (key.Length == 0 || key[0] == '#') continue;

                for (var c = 1; c < header.Count && c < row.Count; c++)
                {
                    var lang = header[c].Trim();
                    if (lang.Length == 0) continue;
                    table.byLanguage[lang][key] = row[c].Replace("\\n", "\n");
                }
            }
            return table;
        }

        private static List<List<string>> ReadRows(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            var inQuotes = false;

            for (var i = 0; i < text.Length; i++)
            {
                var ch = text[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else cell.Append(ch);
                    continue;
                }

                switch (ch)
                {
                    case '"': inQuotes = true; break;
                    case ',': row.Add(cell.ToString()); cell.Clear(); break;
                    case '\r': break;
                    case '\n': EndRow(rows, row, cell); row = new List<string>(); break;
                    default: cell.Append(ch); break;
                }
            }
            if (cell.Length > 0 || row.Count > 0) EndRow(rows, row, cell);
            return rows;
        }

        private static void EndRow(List<List<string>> rows, List<string> row, StringBuilder cell)
        {
            row.Add(cell.ToString());
            cell.Clear();
            var blank = row.Count == 1 && row[0].Trim().Length == 0;
            if (!blank) rows.Add(row);
        }
    }
}
