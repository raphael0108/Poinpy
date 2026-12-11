using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Run
{
    /// <summary>
    /// Sinh một ải từ pool chunk + seed: ghép chunk → dựng ô Ground → đặt đối tượng.
    /// Cùng (pool, loại ải, biome, rules, seed) → cùng <see cref="StageLayout"/> trên mọi nền tảng.
    /// </summary>
    public static class StageGenerator
    {
        public static StageLayout Generate(IReadOnlyList<ChunkDefinition> pool, StageType stage, int biomeIndex,
            GenerationRules rules, int seed)
        {
            var rng = new SeededRandom(seed);
            var layout = new StageLayout
            {
                StageType = stage,
                BiomeIndex = biomeIndex,
                Seed = seed,
                MinX = rules.MinX,
                MaxX = rules.MaxX,
            };

            var sequence = ChunkSequencer.Build(pool, stage, biomeIndex, rules, rng.Fork(1));
            layout.Errors.AddRange(sequence.Errors);
            if (!sequence.Succeeded) return layout;

            layout.TotalHeight = sequence.TotalHeight;
            foreach (var placement in sequence.Placements)
            {
                layout.Placements.Add(placement);
                foreach (var cell in placement.Chunk.cells)
                    layout.AddGround(cell.x, cell.y + placement.OriginY, cell.kind);
            }

            SpawnResolver.Resolve(layout, rules, rng.Fork(2));
            return layout;
        }
    }
}
