using System;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    public static class SpawnResolver
    {
        private const int ItemSearchRadius = 4;
        private static readonly int FruitTypeCount = Enum.GetValues(typeof(FruitType)).Length;
        private const int FruitSkipSalt = 0x5F;
        private const int FruitFillSalt = 0x6B;

        public static void Resolve(StageLayout layout, GenerationRules rules, SeededRandom rng)
        {
            var occupied = new HashSet<Vector2Int>();
            var taken = new HashSet<Vector2Int>();
            var area = new RectInt(layout.MinX, 0, layout.ChunkWidthCells, layout.TotalHeight);
            var slots = new List<ChunkMarker>();
            var slotOrigins = new List<int>();
            var skippableFruits = new List<LayoutSpawn>();
            var skipRng = rng.Fork(FruitSkipSalt);
            var fillRng = rng.Fork(FruitFillSalt);

            LayoutSpawn AddItem(SpawnKind kind, Vector2Int desired)
            {
                if (!CellClearance.TryFindNearest(layout.IsSolid, c => taken.Contains(c) || occupied.Contains(c), desired,
                        rules.ItemClearance, area, ItemSearchRadius, out var cell))
                    return null;
                taken.Add(cell);
                var spawn = new LayoutSpawn(kind, cell, MarkerAnchor.Air);
                if (kind == SpawnKind.Fruit) spawn.Fruit = (FruitType)rng.Range(0, FruitTypeCount);
                layout.Spawns.Add(spawn);
                return spawn;
            }

            void AddSlotFruit(Vector2Int desired, bool skippable)
            {
                var spawn = AddItem(SpawnKind.Fruit, desired);
                if (spawn != null && skippable) skippableFruits.Add(spawn);
            }

            var startY = StartY(layout);
            bool Safe(Vector2Int cell, Vector2Int travel = default) => rules.InSafeStart(startY, cell.y - Mathf.Abs(travel.y));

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
                    case MarkerKind.Enemy when Safe(cell):
                    case MarkerKind.StaticHazard when Safe(cell):
                        AddItem(SpawnKind.Fruit, cell + Vector2Int.up);
                        break;
                    case MarkerKind.MovingHazard when Safe(cell, marker.travel):
                        AddItem(SpawnKind.Fruit, marker.anchor == MarkerAnchor.Air ? cell : cell + Vector2Int.up);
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

            for (var i = 0; i < slots.Count; i++)
            {
                var marker = slots[i];
                var cell = new Vector2Int(marker.cell.x, marker.cell.y + slotOrigins[i]);
                var travel = new Vector2Int(rules.MovingHazardTravelCells, 0);

                if (RollsCoin(rules, rng))
                {
                    AddItem(SpawnKind.Coin, marker.anchor == MarkerAnchor.Air ? cell : cell + Vector2Int.up);
                    continue;
                }

                var safe = Safe(cell);
                if (marker.anchor == MarkerAnchor.Air)
                {
                    var roll = rng.PickWeighted(new[] { rules.FruitRate + rules.EnemyRate, rules.HazardRate });
                    if (roll == 1 && !safe && PathFree(layout, rules, cell, travel))
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.MovingHazard, cell, MarkerAnchor.Air) { Travel = travel });
                    else
                        AddSlotFruit(cell, roll != 1 || !safe);
                    continue;
                }

                var pick = rng.PickWeighted(new[] { rules.FruitRate, rules.EnemyRate, rules.HazardRate });
                switch (pick)
                {
                    case 1 when !safe && CanOccupy(layout, rules, occupied, cell):
                        occupied.Add(cell);
                        layout.Spawns.Add(new LayoutSpawn(SpawnKind.Enemy, cell, MarkerAnchor.Surface));
                        break;
                    case 2 when !safe && CanOccupy(layout, rules, occupied, cell):
                        occupied.Add(cell);
                        if (rng.Chance(rules.MovingHazardShare) && PathFree(layout, rules, cell, travel))
                            layout.Spawns.Add(new LayoutSpawn(SpawnKind.MovingHazard, cell, MarkerAnchor.Surface) { Travel = travel });
                        else
                            layout.Spawns.Add(new LayoutSpawn(SpawnKind.StaticHazard, cell, MarkerAnchor.Surface));
                        break;
                    default:
                        AddSlotFruit(cell + Vector2Int.up, pick <= 0 || !safe);
                        break;
                }
            }

            EnemyRules.Assign(layout, rules);
            SkipFruits(layout, skippableFruits, rules.FruitSkipPercent, skipRng, MaxFruitSkip(layout, rules));
            FillFruits(layout, rules, fillRng);
        }

        // Thêm quả cho tới khi ExpectedSupply ≥ FruitFillPercent % của ExpectedDemand: mỗi lần đặt vào giữa khoảng trống quả lớn nhất theo chiều cao.
        // Chạy sau cùng, RNG riêng → quái/bẫy/coin và quả sẵn có giữ nguyên. Quả thêm cách đường đi của bẫy và quái ít nhất 1 ô.
        public static void FillFruits(StageLayout layout, GenerationRules rules, SeededRandom rng)
        {
            if (rules.FruitFillPercent <= 0f || rules.EnergyFloorBalance == null) return;
            var portal = layout.FirstSpawn(SpawnKind.Portal);
            var startY = layout.StartY;
            if (portal == null || float.IsNaN(startY)) return;

            var blocked = new HashSet<Vector2Int>();
            var rows = new List<int> { Mathf.RoundToInt(startY) + 1, portal.Cell.y };
            var fruits = 0;
            var checkpoints = 0;
            foreach (var spawn in layout.Spawns)
            {
                blocked.Add(spawn.Cell);
                if (spawn.Kind == SpawnKind.Checkpoint) checkpoints++;
                if (IsDanger(spawn.Kind)) BlockAround(blocked, spawn);
                if (spawn.Kind != SpawnKind.Fruit) continue;
                fruits++;
                rows.Add(spawn.Cell.y);
            }
            rows.Sort();

            var missing = EnergyRules.MinFruits(rules.HeightToPortal, checkpoints, layout.TotalHeight, rules.EnergyFloorBalance,
                rules.FruitFillPercent / 100f) - fruits;
            var closed = new HashSet<int>();
            while (missing > 0)
            {
                var gap = -1;
                for (var i = 0; i + 1 < rows.Count; i++)
                {
                    if (rows[i + 1] - rows[i] < 2 || closed.Contains(rows[i])) continue;
                    if (gap < 0 || rows[i + 1] - rows[i] > rows[gap + 1] - rows[gap]) gap = i;
                }
                if (gap < 0) return;

                var low = rows[gap] + 1;
                var high = rows[gap + 1];
                var area = new RectInt(layout.MinX, low, layout.ChunkWidthCells, high - low);
                var desired = new Vector2Int(rng.Range(layout.MinX + 1, layout.MaxX), low + (high - low) / 2);
                if (!CellClearance.TryFindNearest(layout.IsSolid, blocked.Contains, desired, rules.ItemClearance, area,
                        Mathf.Max(layout.ChunkWidthCells, high - low), out var cell))
                {
                    closed.Add(rows[gap]);
                    continue;
                }

                layout.Spawns.Add(new LayoutSpawn(SpawnKind.Fruit, cell, MarkerAnchor.Air) { Fruit = (FruitType)rng.Range(0, FruitTypeCount) });
                blocked.Add(cell);
                rows.Insert(gap + 1, cell.y);
                missing--;
            }
        }

        private static void BlockAround(HashSet<Vector2Int> blocked, LayoutSpawn danger)
        {
            for (var dx = -danger.Travel.x - 1; dx <= danger.Travel.x + 1; dx++)
            for (var dy = -danger.Travel.y - 1; dy <= danger.Travel.y + 1; dy++)
                blocked.Add(new Vector2Int(danger.Cell.x + dx, danger.Cell.y + dy));
        }

        // Số quả được bỏ tối đa để nguồn năng lượng dự kiến vẫn ≥ mức cần; không có EnergyFloorBalance → không giới hạn.
        public static int MaxFruitSkip(StageLayout layout, GenerationRules rules)
        {
            if (rules.EnergyFloorBalance == null) return int.MaxValue;
            var fruits = 0;
            var checkpoints = 0;
            foreach (var spawn in layout.Spawns)
            {
                if (spawn.Kind == SpawnKind.Fruit) fruits++;
                else if (spawn.Kind == SpawnKind.Checkpoint) checkpoints++;
            }
            return Math.Max(0, fruits - EnergyRules.MinFruits(rules.HeightToPortal, checkpoints, fruits, rules.EnergyFloorBalance));
        }

        // Bỏ đều theo chiều cao: quả thứ i (xếp theo y) bị bỏ khi (i·p + pha) qua một số nguyên; p ≤ 50% nên không bỏ hai quả liền nhau.
        // Chạy sau khi đã chia Slot, RNG riêng → quái/bẫy/coin của cùng seed giữ nguyên. Tính bằng số nguyên để mọi nền tảng ra như nhau.
        // Bỏ quá maxSkip → hạ p của màn này xuống maxSkip·Scale / số ứng viên (cùng pha), nên bỏ không quá maxSkip.
        public static void SkipFruits(StageLayout layout, List<LayoutSpawn> candidates, float percent, SeededRandom rng,
            int maxSkip = int.MaxValue)
        {
            const int Scale = 10000;
            var p = Mathf.RoundToInt(Mathf.Clamp(percent, 0f, 50f) * Scale / 100f);
            if (p <= 0 || candidates.Count == 0) return;

            candidates.Sort((a, b) => a.Cell.y != b.Cell.y ? a.Cell.y.CompareTo(b.Cell.y) : a.Cell.x.CompareTo(b.Cell.x));
            var phase = rng.Range(0, Scale);
            if ((candidates.Count * p + phase) / Scale > maxSkip)
                p = Math.Min(p, (int)((long)Math.Max(0, maxSkip) * Scale / candidates.Count));
            if (p <= 0) return;
            var skipped = new HashSet<LayoutSpawn>();
            for (var i = 0; i < candidates.Count; i++)
                if (((i + 1) * p + phase) / Scale > (i * p + phase) / Scale)
                    skipped.Add(candidates[i]);
            layout.Spawns.RemoveAll(skipped.Contains);
        }

        public static float StartY(StageLayout layout)
        {
            foreach (var placement in layout.Placements)
            foreach (var marker in placement.Chunk.markers)
                if (marker.kind == MarkerKind.PlayerStart) return marker.cell.y + placement.OriginY;
            return float.NaN;
        }

        public static bool IsDanger(SpawnKind kind) =>
            kind == SpawnKind.Enemy || kind == SpawnKind.StaticHazard || kind == SpawnKind.MovingHazard;

        public static bool RollsCoin(GenerationRules rules, SeededRandom rng) =>
            rules.CoinRate > 0f && rng.Chance(Mathf.Clamp01(rules.CoinRate / 100f));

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
