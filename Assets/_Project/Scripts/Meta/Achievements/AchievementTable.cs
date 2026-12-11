using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Poinpy.Meta
{
    /// <summary>
    /// Danh sách thành tựu + số thưởng, đọc từ <c>Resources/Achievements.csv</c> (Assets/_Project/Data/Resources) – MỘT chỗ để chỉnh số,
    /// không cần dựng lại scene. Cột: <c>id,stat,threshold,reward</c> (dòng bắt đầu bằng # là chú thích). Dòng sai bị bỏ và ghi vào danh sách lỗi.
    /// </summary>
    public sealed class AchievementTable
    {
        public const string ResourceName = "Achievements";
        public const string AssetPath = "Assets/_Project/Data/Resources/Achievements.csv";

        private static AchievementTable current;

        private readonly List<AchievementDef> all;

        public AchievementTable(List<AchievementDef> defs) => all = defs ?? new List<AchievementDef>();

        public IReadOnlyList<AchievementDef> All => all;
        public int Count => all.Count;

        public AchievementDef Find(string id)
        {
            foreach (var def in all)
                if (def.Id == id) return def;
            return null;
        }

        /// <summary>Bảng hiện hành (nạp lần đầu từ Resources). Thiếu file → bảng rỗng + cảnh báo.</summary>
        public static AchievementTable Current
        {
            get
            {
                if (current != null) return current;
                var asset = Resources.Load<TextAsset>(ResourceName);
                if (asset == null) Debug.LogWarning($"[AchievementTable] Không thấy Resources/{ResourceName}.csv – không có thành tựu nào.");
                var problems = new List<string>();
                current = Parse(asset != null ? asset.text : string.Empty, problems);
                foreach (var p in problems) Debug.LogWarning($"[AchievementTable] {p}");
                return current;
            }
        }

        /// <summary>Test/tool thay bảng (null = nạp lại từ Resources lần sau).</summary>
        public static void SetCurrent(AchievementTable table) => current = table;

        public static AchievementTable Parse(string csv, List<string> problems = null)
        {
            var defs = new List<AchievementDef>();
            var seen = new HashSet<string>();
            var lines = (csv ?? string.Empty).Replace("\r", string.Empty).Split('\n');
            var headerSeen = false;
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var cells = line.Split(',');
                if (!headerSeen)
                {
                    headerSeen = true;
                    if (cells[0].Trim().Equals("id", StringComparison.OrdinalIgnoreCase)) continue; // dòng tiêu đề
                }

                var where = $"dòng {i + 1}";
                if (cells.Length < 4) { problems?.Add($"{where}: cần 4 cột (id,stat,threshold,reward)."); continue; }
                var id = cells[0].Trim();
                if (id.Length == 0) { problems?.Add($"{where}: thiếu id."); continue; }
                if (!seen.Add(id)) { problems?.Add($"{where}: id '{id}' bị trùng."); continue; }
                if (!Enum.TryParse(cells[1].Trim(), true, out AchievementStat stat) || !Enum.IsDefined(typeof(AchievementStat), stat))
                {
                    problems?.Add($"{where}: stat '{cells[1].Trim()}' không hợp lệ.");
                    continue;
                }
                if (!int.TryParse(cells[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var threshold) || threshold <= 0)
                {
                    problems?.Add($"{where}: threshold '{cells[2].Trim()}' phải là số nguyên > 0.");
                    continue;
                }
                if (!int.TryParse(cells[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var reward) || reward < 0)
                {
                    problems?.Add($"{where}: reward '{cells[3].Trim()}' phải là số nguyên ≥ 0.");
                    continue;
                }
                defs.Add(new AchievementDef(id, stat, threshold, reward));
            }
            return new AchievementTable(defs);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => current = null;
    }
}
