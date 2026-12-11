using System;
using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Kiểm tra một <see cref="StageLayout"/> theo luật chơi: leo được bằng phóng, item không kẹt trong đất,
    /// luôn còn chỗ đáp, có Portal đúng độ cao, checkpoint ~50u, có đoạn nảy tường. Dùng ở EditMode test, menu Preview
    /// và log lỗi đỏ khi chạy trong Editor/dev build.
    /// </summary>
    public static class StageLayoutValidator
    {
        private const float Epsilon = 1e-3f;

        /// <returns>Danh sách lỗi; rỗng = hợp lệ.</returns>
        public static List<string> Validate(StageLayout layout, GenerationRules rules)
        {
            var errors = new List<string>(layout.Errors);
            if (errors.Count > 0) return errors; // sinh màn đã thất bại, các kiểm tra sau vô nghĩa

            CheckStartAndPortal(layout, rules, errors);
            CheckSurfaceGaps(layout, rules, errors);
            CheckNarrowGaps(layout, errors);
            CheckCheckpoints(layout, rules, errors);
            CheckWallBounce(layout, rules, errors);
            CheckSpawns(layout, rules, errors);
            return errors;
        }

        private static string Where(StageLayout layout) => $"[{layout.StageType} biome {layout.BiomeIndex} seed {layout.Seed}]";

        private static void CheckStartAndPortal(StageLayout layout, GenerationRules rules, List<string> errors)
        {
            var where = Where(layout);
            var start = layout.FirstSpawn(SpawnKind.PlayerStart);
            if (start == null) errors.Add($"{where} thiếu điểm xuất phát.");
            else if (layout.IsSolid(start.Cell) || !layout.IsGround(start.Cell + Vector2Int.down))
                errors.Add($"{where} điểm xuất phát {start.Cell} không đứng trên mặt đáp.");

            if (layout.SpawnsOf(SpawnKind.Portal).Count() != 1)
            {
                errors.Add($"{where} phải có đúng 1 Portal.");
                return;
            }
            if (start == null) return;

            var height = layout.PortalHeight;
            var tolerance = 2f * layout.Placements.Max(p => p.Chunk.height);
            if (height < rules.HeightToPortal - Epsilon)
                errors.Add($"{where} Portal cao {height:0.#} < {rules.HeightToPortal} (độ cao yêu cầu).");
            else if (height > rules.HeightToPortal + tolerance)
                errors.Add($"{where} Portal cao {height:0.#}, vượt {rules.HeightToPortal} quá {tolerance} (lệch quá nhiều).");
        }

        /// <summary>Hai mặt đáp liên tiếp (theo độ cao) cách nhau ≤ maxPlatformGap: luôn leo được bằng 1 cú phóng.</summary>
        private static void CheckSurfaceGaps(StageLayout layout, GenerationRules rules, List<string> errors)
        {
            var tops = new SortedSet<int>();
            foreach (var cell in layout.Ground)
            {
                if (!layout.IsGround(new Vector2Int(cell.X, cell.Y + 1))) tops.Add(cell.Y + 1);
            }

            int? previous = null;
            foreach (var top in tops)
            {
                if (previous.HasValue && top - previous.Value > rules.MaxPlatformGap + Epsilon)
                    errors.Add($"{Where(layout)} khoảng trống {top - previous.Value} (từ mặt y={previous} tới y={top}) > maxPlatformGap {rules.MaxPlatformGap}.");
                previous = top;
            }
        }

        /// <summary>Không có khe hở đúng 1 ô giữa tường và platform, hoặc giữa hai platform cùng hàng (player kẹt tại góc).</summary>
        private static void CheckNarrowGaps(StageLayout layout, List<string> errors)
        {
            var gaps = NarrowGapFinder.Find(layout.IsSolid, layout.WallLeftX, layout.WallRightX, 0, layout.TotalHeight - 1);
            if (gaps.Count == 0) return;
            var sample = string.Join(", ", gaps.Take(3));
            errors.Add($"{Where(layout)} có {gaps.Count} ô nằm trong khe hẹp 1 ô giữa hai vật đặc (vd {sample}); khe phải là 0 hoặc ≥ {NarrowGapFinder.MinGapCells} ô.");
        }

        private static void CheckCheckpoints(StageLayout layout, GenerationRules rules, List<string> errors)
        {
            if (rules.CheckpointSpacing <= 0f) return;
            var expected = Math.Max(0, (int)Math.Ceiling(rules.HeightToPortal / rules.CheckpointSpacing) - 1);
            var count = layout.SpawnsOf(SpawnKind.Checkpoint).Count();
            if (Math.Abs(count - expected) > 1)
                errors.Add($"{Where(layout)} có {count} checkpoint, kỳ vọng ~{expected} (mỗi ~{rules.CheckpointSpacing}u).");
        }

        private static void CheckWallBounce(StageLayout layout, GenerationRules rules, List<string> errors)
        {
            if (layout.Placements.Count == 0 || rules.HeightToPortal < rules.WallBounceEveryHeight) return;

            var start = layout.StartY;
            var portal = layout.FirstSpawn(SpawnKind.Portal);
            if (float.IsNaN(start) || portal == null) return;

            var marks = new List<float> { 0f };
            marks.AddRange(layout.Placements.Where(p => p.Chunk.requiresWallBounce).Select(p => p.OriginY - start));
            marks.Add(portal.Position.y - start);
            if (marks.Count == 2)
            {
                errors.Add($"{Where(layout)} không có đoạn nảy tường nào.");
                return;
            }
            for (var i = 1; i < marks.Count; i++)
            {
                if (marks[i] - marks[i - 1] > rules.WallBounceEveryHeight + Epsilon)
                    errors.Add($"{Where(layout)} hai đoạn nảy tường cách nhau {marks[i] - marks[i - 1]:0.#}u > {rules.WallBounceEveryHeight}u.");
            }
        }

        public static void CheckSpawns(StageLayout layout, GenerationRules rules, List<string> errors)
        {
            var where = Where(layout);
            var seen = new HashSet<(SpawnKind, Vector2Int)>();
            var occupied = new HashSet<Vector2Int>();

            foreach (var spawn in layout.Spawns)
            {
                var cell = spawn.Cell;
                if (cell.x < rules.MinX || cell.x > rules.MaxX || cell.y < 0 || cell.y >= layout.TotalHeight)
                    errors.Add($"{where} {spawn.Kind} {cell} nằm ngoài lòng màn.");
                if (!seen.Add((spawn.Kind, cell))) errors.Add($"{where} {spawn.Kind} bị đặt trùng tại {cell}.");
                if (layout.IsSolid(cell)) errors.Add($"{where} {spawn.Kind} {cell} nằm trong ô đặc (Ground/Wall).");

                switch (spawn.Kind)
                {
                    case SpawnKind.Fruit:
                    case SpawnKind.Coin:
                        if (!CellClearance.IsClear(layout.IsSolid, cell, rules.ItemClearance))
                            errors.Add($"{where} {spawn.Kind} {cell} cách Ground/Wall < {rules.ItemClearance} ô (#37).");
                        break;
                    case SpawnKind.Enemy:
                    case SpawnKind.StaticHazard:
                        RequireSupport(layout, spawn, where, errors);
                        break;
                    case SpawnKind.MovingHazard:
                        if (spawn.Anchor == MarkerAnchor.Surface) RequireSupport(layout, spawn, where, errors);
                        if (!SpawnResolver.PathFree(layout, rules, cell, spawn.Travel))
                            errors.Add($"{where} đường đi MovingHazard {cell} bị chặn.");
                        break;
                }
                if (spawn.OccupiesSurface) occupied.Add(cell);
            }

            // Quái đứng yên (Flower) chặn đường đi bộ: đoạn platform của nó phải còn thêm StationaryExtraLandingCells ô trống.
            foreach (var spawn in layout.Spawns)
            {
                if (spawn.Kind != SpawnKind.Enemy || spawn.Behavior != EnemyBehavior.Stationary) continue;
                var free = EnemyRules.FreeCellsInRun(layout, occupied, spawn.Cell);
                var required = EnemyRules.RequiredFreeCells(EnemyBehavior.Stationary, rules);
                if (free < required)
                    errors.Add($"{where} quái đứng yên {spawn.Cell} chặn platform: chỉ còn {free} ô trống < {required}.");
            }

            // Luôn còn chỗ đáp: mỗi đoạn platform có quái/bẫy còn ≥ safeLandingCells ô trống.
            var checkedRuns = new HashSet<(int, int, int)>();
            foreach (var cell in occupied)
            {
                SpawnResolver.RunBounds(layout, cell.x, cell.y, out var left, out var right);
                if (!checkedRuns.Add((left, right, cell.y))) continue;

                var used = 0;
                for (var x = left; x <= right; x++)
                    if (occupied.Contains(new Vector2Int(x, cell.y))) used++;
                if (right - left + 1 - used < rules.SafeLandingCells)
                    errors.Add($"{where} đoạn platform y={cell.y - 1} x[{left},{right}] chỉ còn {right - left + 1 - used} ô đáp < {rules.SafeLandingCells}.");
            }
        }

        private static void RequireSupport(StageLayout layout, LayoutSpawn spawn, string where, List<string> errors)
        {
            if (!layout.IsGround(spawn.Cell + Vector2Int.down))
                errors.Add($"{where} {spawn.Kind} {spawn.Cell} không đứng trên mặt platform.");
        }
    }
}
