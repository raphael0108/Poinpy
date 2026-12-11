using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Editor.Chunks
{
    /// <summary>
    /// Kiểm tra chunk đang vẽ cho người không biết code: gom luật của <see cref="ChunkDefinition.Validate"/>, validator ải
    /// (<see cref="StageLayoutValidator.CheckSpawns"/>: quái đứng yên/Flower, chỗ đáp, quả sát tường…) và luật leo (khoảng trống ≤ maxPlatformGap),
    /// mỗi lỗi kèm danh sách ô để khoanh đỏ trong Scene view.
    /// </summary>
    public static class ChunkAuthoringValidator
    {
        private static readonly Regex CellPattern = new Regex(@"\((-?\d+),\s?(-?\d+)\)");

        public class Issue
        {
            public string Message;
            public readonly List<Vector2Int> Cells = new List<Vector2Int>();
        }

        public class Report
        {
            public readonly List<Issue> Issues = new List<Issue>();
            public bool Ok => Issues.Count == 0;

            public IEnumerable<Vector2Int> AllCells => Issues.SelectMany(i => i.Cells).Distinct();

            public void Add(string message, params Vector2Int[] cells)
            {
                var issue = new Issue { Message = message };
                issue.Cells.AddRange(cells);
                Issues.Add(issue);
            }
        }

        /// <param name="pool">Pool chunk hiện có (để kiểm tra chunk này nối được với chunk khác); null = bỏ qua bước nối.</param>
        /// <param name="enemyBehaviors">Hành vi quái theo thứ tự prefab của biome (null = coi đi tuần).</param>
        public static Report Check(ChunkDefinition chunk, GenerationRules rules, EnemyBehavior[] enemyBehaviors, IReadOnlyList<ChunkDefinition> pool)
        {
            var report = new Report();
            var id = chunk.Id;

            // 1. Luật cơ bản của chunk (ô trong lòng màn, marker đứng trên mặt đáp, đủ marker theo vai trò, khe hẹp 1 ô…).
            foreach (var error in chunk.Validate(rules.MinX, rules.MaxX))
                report.Add(Clean(error, id), CellsIn(error).ToArray());

            // 2. Leo được bằng 1 cú phóng: khoảng trống giữa hai mặt đáp liên tiếp ≤ maxPlatformGap.
            CheckClimb(chunk, rules, report);

            // 3. Luật spawn của ải (quái đứng yên chặn đường, chỗ đáp an toàn, quả sát tường, bẫy không có chỗ đứng…).
            if (chunk.cells.Count > 0 && chunk.height > 0)
            {
                var layout = new StageLayout { MinX = rules.MinX, MaxX = rules.MaxX, TotalHeight = chunk.height, Seed = 1 };
                layout.Placements.Add(new ChunkPlacement(chunk, 0));
                foreach (var c in chunk.cells) layout.AddGround(c.x, c.y, c.kind);
                rules.EnemyBehaviors = enemyBehaviors;
                SpawnResolver.Resolve(layout, rules, new SeededRandom(1));
                var spawnErrors = new List<string>();
                StageLayoutValidator.CheckSpawns(layout, rules, spawnErrors);
                foreach (var error in spawnErrors)
                {
                    var message = Regex.Replace(error, @"^\[[^\]]*\]\s*", "");
                    if (report.Issues.Any(i => i.Message.Contains(message))) continue;
                    report.Add(message, CellsIn(message).ToArray());
                }
            }

            // 4. Điểm vào/ra khớp: có chunk khác nối được phía dưới và phía trên.
            if (pool != null) CheckConnections(chunk, rules, pool, report);
            return report;
        }

        private static void CheckClimb(ChunkDefinition chunk, GenerationRules rules, Report report)
        {
            var solid = new HashSet<Vector2Int>(chunk.cells.Select(c => new Vector2Int(c.x, c.y)));
            var tops = new SortedDictionary<int, List<Vector2Int>>(); // độ cao mặt đáp → ô mặt đáp
            foreach (var c in solid)
            {
                if (solid.Contains(c + Vector2Int.up)) continue;
                if (!tops.TryGetValue(c.y + 1, out var list)) tops[c.y + 1] = list = new List<Vector2Int>();
                list.Add(c);
            }
            if (tops.Count == 0) return;

            int? previous = null;
            foreach (var top in tops.Keys)
            {
                if (previous.HasValue && top - previous.Value > rules.MaxPlatformGap)
                {
                    var cells = tops[previous.Value].Concat(tops[top]).ToArray();
                    report.Add($"Không leo được: mặt đáp y={previous} và mặt đáp y={top} cách nhau {top - previous.Value} ô, " +
                               $"tối đa {rules.MaxPlatformGap:0.#} ô. Thêm bục ở giữa (khoảng y={previous + 1}…{top - 1}).", cells);
                }
                previous = top;
            }

            var entry = tops.Keys.First();
            var exit = tops.Keys.Last();
            if (chunk.role != ChunkRole.Start && entry > rules.MaxPlatformGap)
                report.Add($"Điểm vào quá cao: mặt đáp thấp nhất ở y={entry} (cách đáy chunk {entry} ô > {rules.MaxPlatformGap:0.#}); " +
                           "chunk bên dưới không thể nối tới. Hạ một bục xuống gần đáy chunk.", tops[entry].ToArray());
            var exitGap = chunk.height - exit;
            if (chunk.role != ChunkRole.Top && exitGap > rules.MaxPlatformGap)
                report.Add($"Điểm ra quá thấp: mặt đáp cao nhất ở y={exit}, cách đỉnh chunk {exitGap} ô > {rules.MaxPlatformGap:0.#}; " +
                           "chunk bên trên không thể nối tới. Nâng một bục lên gần đỉnh chunk.", tops[exit].ToArray());
        }

        private static void CheckConnections(ChunkDefinition chunk, GenerationRules rules, IReadOnlyList<ChunkDefinition> pool, Report report)
        {
            var others = pool.Where(c => c != null && c.Id != chunk.Id).ToList();
            bool Fits(float gap) => gap <= rules.MaxPlatformGap + 1e-4f;

            if (chunk.role != ChunkRole.Start && !others.Any(o => o.role != ChunkRole.Top && Fits(o.TopGap + chunk.BottomGap)))
                report.Add($"Điểm vào không khớp: không chunk nào trong pool có đỉnh nối được với đáy chunk này (BottomGap {chunk.BottomGap:0.#}).");
            if (chunk.role != ChunkRole.Top && !others.Any(o => o.role != ChunkRole.Start && Fits(chunk.TopGap + o.BottomGap)))
                report.Add($"Điểm ra không khớp: không chunk nào trong pool có đáy nối được với đỉnh chunk này (TopGap {chunk.TopGap:0.#}).");
        }

        private static string Clean(string message, string id) => message.StartsWith($"[{id}] ") ? message.Substring(id.Length + 3) : message;

        private static IEnumerable<Vector2Int> CellsIn(string message)
        {
            foreach (Match m in CellPattern.Matches(message))
                yield return new Vector2Int(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
        }
    }
}
