using System;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Biến marker của các chunk đã xếp thành đối tượng thật của ải. Slot được chọn quả / quái / bẫy
    /// theo tỷ lệ của ải; bẫy chia tĩnh / di động theo <c>MovingHazardShare</c>. Quả/coin cách Ground/Wall ≥ clearance;
    /// quái/bẫy chỉ đặt khi đoạn platform còn ≥ <c>SafeLandingCells</c> ô trống để đáp. Marker cứng (Enemy, StaticHazard…)
    /// giữ nguyên – nếu người vẽ chunk đặt sai, <see cref="StageLayoutValidator"/> báo lỗi.
    /// </summary>
    public static class SpawnResolver
    {
        private const int ItemSearchRadius = 4;
        private static readonly int FruitTypeCount = Enum.GetValues(typeof(FruitType)).Length;

        public static void Resolve(StageLayout layout, GenerationRules rules, SeededRandom rng)
        {
            var occupied = new HashSet<Vector2Int>(); // ô thân quái/bẫy trên mặt platform
            var taken = new HashSet<Vector2Int>();    // ô quả/coin đã đặt
            var area = new RectInt(layout.MinX, 0, layout.ChunkWidthCells, layout.TotalHeight);
            var slots = new List<ChunkMarker>();
            var slotOrigins = new List<int>();

            void AddItem(SpawnKind kind, Vector2Int desired)
            {
                if (!CellClearance.TryFindNearest(layout.IsSolid, c => taken.Contains(c) || occupied.Contains(c), desired,
                        rules.ItemClearance, area, ItemSearchRadius, out var cell))
                    return; // không có chỗ hợp lệ → bỏ item này
                taken.Add(cell);
                var spawn = new LayoutSpawn(kind, cell, MarkerAnchor.Air);
                if (kind == SpawnKind.Fruit) spawn.Fruit = (FruitType)rng.Range(0, FruitTypeCount);
                layout.Spawns.Add(spawn);
            }

            // Lượt 1: marker cứng, theo thứ tự chunk (quái/bẫy cứng chiếm chỗ trước khi xét Slot).
            foreach (var placement in layout.Placements)
            foreach (var marker in placement.Chunk.markers)
            {
                var cell = new Vector2Int(marker.cell.x, marker.cell.y + placement.OriginY);
                switch (marker.kind)
                {
                    case MarkerKind.Slot:
                        slots.Add(marker);
                        slotOrigins.Add(placement.OriginY);
                        break;
                    case MarkerKind.PlayerStart:
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.PlayerStart, cell, MarkerAnchor.Surface));
                        break;
                    case MarkerKind.Checkpoint:
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.Checkpoint, cell, MarkerAnchor.Surface));
                        break;
                    case MarkerKind.Portal:
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.Portal, cell, MarkerAnchor.Surface));
                        break;
                    case MarkerKind.Fruit:
                        AddItem(SpawnKind.Fruit, cell);
                        break;
                    case MarkerKind.Coin:
                        AddItem(SpawnKind.Coin, cell);
                        break;
                    case MarkerKind.Enemy:
                        occupied.Add(cell);
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.Enemy, cell, MarkerAnchor.Surface) { Tag = marker.tag });
                        break;
                    case MarkerKind.StaticHazard:
                        occupied.Add(cell);
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.StaticHazard, cell, MarkerAnchor.Surface) { Tag = marker.tag });
                        break;
                    case MarkerKind.MovingHazard:
                        if (marker.anchor == MarkerAnchor.Surface) occupied.Add(cell);
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.MovingHazard, cell, marker.anchor) { Travel = marker.travel, Tag = marker.tag });
                        break;
                    case MarkerKind.TutorialZone:
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.TutorialZone, cell, MarkerAnchor.Surface) { Travel = marker.travel, Tag = marker.tag });
                        break;
                }
            }

            // Lượt 2: Slot → quả / quái / bẫy theo tỷ lệ ải.
            for (var i = 0; i < slots.Count; i++)
            {
                var marker = slots[i];
                var cell = new Vector2Int(marker.cell.x, marker.cell.y + slotOrigins[i]);
                var travel = new Vector2Int(rules.MovingHazardTravelCells, 0);

                if (marker.anchor == MarkerAnchor.Air)
                {
                    var roll = rng.PickWeighted(new[] { rules.FruitRate + rules.EnemyRate, rules.HazardRate });
                    if (roll == 1 && PathFree(layout, rules, cell, travel))
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.MovingHazard, cell, MarkerAnchor.Air) { Travel = travel });
                    else
                        AddItem(SpawnKind.Fruit, cell);
                    continue;
                }

                switch (rng.PickWeighted(new[] { rules.FruitRate, rules.EnemyRate, rules.HazardRate }))
                {
                    case 1 when CanOccupy(layout, rules, occupied, cell):
                        occupied.Add(cell);
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.Enemy, cell, MarkerAnchor.Surface));
                        break;
                    case 2 when CanOccupy(layout, rules, occupied, cell):
                        occupied.Add(cell);
                        if (rng.Chance(rules.MovingHazardShare) && PathFree(layout, rules, cell, travel))
                            layout.Spawns.Add(new LayoutSpawn(SpawnKind.MovingHazard, cell, MarkerAnchor.Surface) { Travel = travel });
                        else
                            layout.Spawns.Add(new LayoutSpawn(SpawnKind.StaticHazard, cell, MarkerAnchor.Surface));
                        break;
                    default:
                        AddItem(SpawnKind.Fruit, cell + Vector2Int.up);
                        break;
                }
            }

            // Lượt 3: chọn kiểu quái theo biome, quái đứng yên không đặt ở chỗ chật.
            EnemyRules.Assign(layout, rules);
        }

        /// <summary>
        /// Quái/bẫy đứng được ở <paramref name="cell"/>: ô thân và hai ô cạnh trống, ô dưới đặc, và sau khi đặt đoạn platform
        /// vẫn còn ≥ SafeLandingCells ô trống để đáp.
        /// </summary>
        public static bool CanOccupy(StageLayout layout, GenerationRules rules, ICollection<Vector2Int> occupied, Vector2Int cell)
        {
            if (occupied.Contains(cell) || layout.IsSolid(cell)) return false;
            if (!layout.IsSolid(cell + Vector2Int.down)) return false;
            if (layout.IsSolid(cell + Vector2Int.left) || layout.IsSolid(cell + Vector2Int.right)) return false;

            RunBounds(layout, cell.x, cell.y, out var left, out var right);
            var used = 0;
            for (var x = left; x <= right; x++)
                if (occupied.Contains(new Vector2Int(x, cell.y))) used++;
            return right - left + 1 - used - 1 >= rules.SafeLandingCells;
        }

        /// <summary>Đoạn platform liên tục ngay dưới hàng thân <paramref name="bodyY"/> chứa cột <paramref name="x"/>.</summary>
        public static void RunBounds(StageLayout layout, int x, int bodyY, out int left, out int right)
        {
            bool Floor(int cx) => layout.IsGround(new Vector2Int(cx, bodyY - 1)) && !layout.IsSolid(new Vector2Int(cx, bodyY));
            left = x;
            right = x;
            while (Floor(left - 1)) left--;
            while (Floor(right + 1)) right++;
        }

        public static bool PathFree(StageLayout layout, GenerationRules rules, Vector2Int cell, Vector2Int travel)
        {
            for (var dx = -travel.x; dx <= travel.x; dx++)
            for (var dy = -travel.y; dy <= travel.y; dy++)
            {
                var p = new Vector2Int(cell.x + dx, cell.y + dy);
                if (p.x < rules.MinX || p.x > rules.MaxX || layout.IsSolid(p)) return false;
            }
            return true;
        }
    }
}
