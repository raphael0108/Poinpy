using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Lựa chọn icon buff + khiên – MỘT chỗ duy nhất: <c>IconChoices.csv</c> (cột <c>candidate</c> = số trong
    /// <see cref="IconCandidates"/>). Đổi số rồi chạy
    /// <c>Poinpy/Art/Apply Icon Choices</c>.
    /// </summary>
    public static class IconChoices
    {
        public const string CsvPath = "Assets/_Project/Scripts/Editor/Art/IconChoices.csv";
        public const string ShieldSlot = "Shield";

        /// <summary>Slot icon của buff roguelike <paramref name="buffId"/> (ví dụ "LaunchHeight" → "Buff_LaunchHeight").</summary>
        public static string BuffSlot(string buffId) => "Buff_" + buffId;

        /// <summary>Phân tích nội dung CSV → slot → số ứng viên (thuần, test được). Dòng sai bị bỏ qua và ghi vào <paramref name="problems"/>.</summary>
        public static Dictionary<string, int> Parse(string csv, List<string> problems = null)
        {
            var map = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var row in CsvReader.ParseWithHeader(csv))
            {
                row.TryGetValue("slot", out var slot);
                row.TryGetValue("candidate", out var number);
                if (string.IsNullOrEmpty(slot)) continue;
                if (!int.TryParse(number, out var n) || !IconCandidates.IsValid(n))
                {
                    problems?.Add($"Slot '{slot}': candidate '{number}' không hợp lệ (1–{IconCandidates.Count}).");
                    continue;
                }
                map[slot] = n;
            }
            return map;
        }

        public static Dictionary<string, int> Load(List<string> problems = null) =>
            Parse(File.Exists(CsvPath) ? File.ReadAllText(CsvPath) : string.Empty, problems);

        /// <summary>Sprite đã chọn cho slot; ném lỗi nếu thiếu slot hoặc chưa import.</summary>
        public static Sprite Require(string slot)
        {
            var problems = new List<string>();
            var map = Load(problems);
            if (!map.TryGetValue(slot, out var number))
                throw new InvalidOperationException($"{CsvPath} chưa có slot '{slot}'. {string.Join(" ", problems)}");
            var path = IconCandidates.AssetPathOf(number);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException($"Slot '{slot}' → #{number} trỏ tới {path} nhưng không load được Sprite.");
            return sprite;
        }
    }
}
