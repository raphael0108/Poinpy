using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Run
{
    public static class TutorialStageLayout
    {
        public const int Seed = 4;

        public static GenerationRules Rules(GameBalance balance)
        {
            var rules = balance != null ? GenerationRules.FromBalance(balance, StageType.SpeedRush) : new GenerationRules();
            rules.StageType = StageType.SpeedRush;
            rules.CheckpointSpacing = 0f;
            rules.WallBounceEveryHeight = float.MaxValue;
            rules.HeightToPortal = 0f;
            rules.FruitRate = 100f;
            rules.EnemyRate = 0f;
            rules.HazardRate = 0f;
            rules.CoinRate = 0f;
            rules.FruitSkipPercent = 0f;
            rules.EnergyFloorBalance = null;
            rules.MovingHazardShare = 0f;
            rules.SafeStartHeight = 0f;
            if (balance != null)
            {
                rules.MaxAirLaunchGap = 2f * balance.maxLaunchHeight;
                foreach (var gap in TutorialChunkLibrary.AirLaunchGaps) rules.AirLaunchGaps.Add((gap.From.S, gap.To.S));
            }
            return rules;
        }

        public static StageLayout Build(IReadOnlyList<ChunkDefinition> ordered, GenerationRules rules, int biomeIndex = 0)
        {
            var layout = new StageLayout
            {
                StageType = rules.StageType,
                BiomeIndex = biomeIndex,
                Seed = Seed,
                MinX = rules.MinX,
                MaxX = rules.MaxX,
            };

            if (ordered == null || ordered.Count == 0)
            {
                layout.Errors.Add("Intro Stage không có chunk nào.");
                return layout;
            }
            if (ordered[0].role != ChunkRole.Start) layout.Errors.Add($"Chunk đầu '{ordered[0].Id}' phải là Start.");
            if (ordered[ordered.Count - 1].role != ChunkRole.Top) layout.Errors.Add($"Chunk cuối '{ordered[ordered.Count - 1].Id}' phải là Top.");

            var cursor = 0;
            foreach (var chunk in ordered)
            {
                foreach (var error in chunk.Validate(rules.MinX, rules.MaxX)) layout.Errors.Add(error);
                layout.Placements.Add(new ChunkPlacement(chunk, cursor));
                foreach (var cell in chunk.cells) layout.AddGround(cell.x, cell.y + cursor, cell.kind);
                cursor += chunk.height;
            }
            layout.TotalHeight = cursor;
            if (layout.Errors.Count > 0) return layout;

            SpawnResolver.Resolve(layout, rules, new SeededRandom(Seed));
            return layout;
        }

        public static GenerationRules ValidationRules(GameBalance balance, StageLayout layout)
        {
            var rules = Rules(balance);
            rules.HeightToPortal = float.IsNaN(layout.PortalHeight) ? 0f : layout.PortalHeight;
            return rules;
        }
    }
}
