using System.Collections.Generic;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Luật đặt quái theo hành vi (thuần): chọn kiểu quái cho từng ô (cùng công thức với <c>StageBuilder.Pick</c>) và đảm bảo
    /// quái đứng yên (Flower) không chặn hết chỗ đáp của đoạn platform.
    /// </summary>
    public static class EnemyRules
    {
        /// <summary>Chỉ số prefab quái ở ô này: <c>Tag − 1</c> nếu chunk chỉ định, ngược lại băm toạ độ ô (xác định).</summary>
        public static int IndexFor(LayoutSpawn spawn, int optionCount)
        {
            if (optionCount <= 0) return 0;
            if (spawn.Tag > 0) return (spawn.Tag - 1) % optionCount;
            return ((spawn.Cell.x * 31 + spawn.Cell.y) % optionCount + optionCount) % optionCount;
        }

        /// <summary>Số ô trống tối thiểu của đoạn platform sau khi đặt quái này.</summary>
        public static int RequiredFreeCells(EnemyBehavior behavior, GenerationRules rules) =>
            behavior == EnemyBehavior.Stationary ? rules.SafeLandingCells + rules.StationaryExtraLandingCells : rules.SafeLandingCells;

        /// <summary>Số ô trống (không bị quái/bẫy chiếm) của đoạn platform chứa <paramref name="cell"/>.</summary>
        public static int FreeCellsInRun(StageLayout layout, ICollection<Vector2Int> occupied, Vector2Int cell)
        {
            SpawnResolver.RunBounds(layout, cell.x, cell.y, out var left, out var right);
            var used = 0;
            for (var x = left; x <= right; x++)
                if (occupied.Contains(new Vector2Int(x, cell.y))) used++;
            return right - left + 1 - used;
        }

        /// <summary>
        /// Gán <see cref="LayoutSpawn.Tag"/> + <see cref="LayoutSpawn.Behavior"/> cho mọi quái. Quái đứng yên ở chỗ chật (đoạn platform sau khi đặt còn
        /// &lt; <see cref="RequiredFreeCells"/>) được đổi sang kiểu quái khác của biome; không có kiểu nào khác thì bỏ quái đó.
        /// Không làm gì nếu <see cref="GenerationRules.EnemyBehaviors"/> trống (giữ nguyên hành vi cũ).
        /// </summary>
        public static void Assign(StageLayout layout, GenerationRules rules)
        {
            var behaviors = rules.EnemyBehaviors;
            if (behaviors == null || behaviors.Length == 0) return;

            var occupied = new HashSet<Vector2Int>();
            foreach (var s in layout.Spawns)
                if (s.OccupiesSurface) occupied.Add(s.Cell);

            var removed = new List<LayoutSpawn>();
            foreach (var spawn in layout.Spawns)
            {
                if (spawn.Kind != SpawnKind.Enemy) continue;
                var index = IndexFor(spawn, behaviors.Length);
                if (behaviors[index] == EnemyBehavior.Stationary && !Fits(layout, rules, occupied, spawn.Cell, EnemyBehavior.Stationary))
                {
                    index = FirstNonStationary(behaviors, index);
                    if (index < 0)
                    {
                        removed.Add(spawn);
                        continue;
                    }
                }
                spawn.Tag = index + 1;
                spawn.Behavior = behaviors[index];
            }
            foreach (var spawn in removed)
            {
                layout.Spawns.Remove(spawn);
                occupied.Remove(spawn.Cell);
            }
        }

        /// <summary>Đoạn platform quanh <paramref name="cell"/> (đã tính cả quái ở đó) còn đủ ô trống cho kiểu quái <paramref name="behavior"/>.</summary>
        public static bool Fits(StageLayout layout, GenerationRules rules, ICollection<Vector2Int> occupied, Vector2Int cell, EnemyBehavior behavior) =>
            FreeCellsInRun(layout, occupied, cell) >= RequiredFreeCells(behavior, rules);

        private static int FirstNonStationary(EnemyBehavior[] behaviors, int from)
        {
            for (var i = 1; i <= behaviors.Length; i++)
            {
                var index = (from + i) % behaviors.Length;
                if (behaviors[index] != EnemyBehavior.Stationary) return index;
            }
            return -1;
        }
    }
}
