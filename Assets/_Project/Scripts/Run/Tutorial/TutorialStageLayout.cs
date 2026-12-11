using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Run
{
    /// <summary>
    /// Xếp chồng danh sách chunk cố định thành <see cref="StageLayout"/> của Intro Stage (không dùng ChunkSequencer/RNG),
    /// rồi để <see cref="SpawnResolver"/> đặt đối tượng như ải thường.
    /// </summary>
    public static class TutorialStageLayout
    {
        public const int Seed = 4;

        /// <summary>Luật sinh dùng cho Intro Stage: không checkpoint, không ép chunk nảy tường, không tỉ lệ ngẫu nhiên.</summary>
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
            rules.MovingHazardShare = 0f;
            return rules;
        }

        /// <summary>Chunk đầu phải là Start, cuối là Top; lỗi nằm ở <see cref="StageLayout.Errors"/>.</summary>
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

        /// <summary>Luật dùng để kiểm tra bằng <see cref="StageLayoutValidator"/> (Portal đúng độ cao thực tế của Intro Stage).</summary>
        public static GenerationRules ValidationRules(GameBalance balance, StageLayout layout)
        {
            var rules = Rules(balance);
            rules.HeightToPortal = float.IsNaN(layout.PortalHeight) ? 0f : layout.PortalHeight;
            return rules;
        }
    }
}
