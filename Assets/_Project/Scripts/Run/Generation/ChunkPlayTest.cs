using System;
using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;

namespace Poinpy.Run
{
    /// <summary>
    /// Móc Play Test chunk (chỉ Editor): menu <c>Poinpy/Chunk/Play Test</c> đăng ký <see cref="Provider"/>;
    /// <c>RunDirector</c> hỏi nó trước khi sinh ải. Không đăng ký = chạy bình thường.
    /// </summary>
    public static class ChunkPlayTest
    {
        /// <summary>(loại ải, luật, biome, seed) → layout thử, hoặc null để sinh ải bình thường.</summary>
        public static Func<StageType, GenerationRules, int, int, StageLayout> Provider;

        public static bool TryBuild(StageType stage, GenerationRules rules, int biomeIndex, int seed, out StageLayout layout)
        {
            layout = Provider?.Invoke(stage, rules, biomeIndex, seed);
            return layout != null;
        }
    }

    /// <summary>
    /// Ghép ải thử: chunk cần thử lặp <see cref="Repeat"/> lần ngay sau đoạn Start (Normal/Checkpoint), có Top đóng ải.
    /// Chunk Start/Top được đặt đúng vị trí của chúng. Thuần logic.
    /// </summary>
    public static class ChunkPlayTestLayout
    {
        public const int Repeat = 3;

        public static StageLayout Build(ChunkDefinition chunk, IReadOnlyList<ChunkDefinition> pool, StageType stage,
            GenerationRules rules, int biomeIndex, int seed)
        {
            var layout = new StageLayout { StageType = stage, BiomeIndex = biomeIndex, Seed = seed, MinX = rules.MinX, MaxX = rules.MaxX };
            var sequence = new List<ChunkDefinition>();

            if (chunk.role != ChunkRole.Start)
            {
                var start = Filler(pool, ChunkRole.Start, biomeIndex, null, chunk, rules);
                if (start == null) { layout.Errors.Add("Pool không có chunk Start để đặt trước chunk thử."); return layout; }
                sequence.Add(start);
            }

            var copies = chunk.role == ChunkRole.Normal || chunk.role == ChunkRole.Checkpoint ? Repeat : 1;
            for (var i = 0; i < copies; i++) sequence.Add(chunk);

            if (chunk.role != ChunkRole.Top)
            {
                var top = Filler(pool, ChunkRole.Top, biomeIndex, chunk, null, rules);
                if (top == null) { layout.Errors.Add("Pool không có chunk Top để đóng ải thử."); return layout; }
                sequence.Add(top);
            }

            var origin = 0;
            foreach (var c in sequence)
            {
                layout.Placements.Add(new ChunkPlacement(c, origin));
                foreach (var cell in c.cells) layout.AddGround(cell.x, cell.y + origin, cell.kind);
                origin += c.height;
            }
            layout.TotalHeight = origin;
            SpawnResolver.Resolve(layout, rules, new SeededRandom(seed).Fork(2));
            return layout;
        }

        /// <summary>Chunk vai trò <paramref name="role"/> nối được với <paramref name="below"/>/<paramref name="above"/>, dễ nhất trước.</summary>
        private static ChunkDefinition Filler(IReadOnlyList<ChunkDefinition> pool, ChunkRole role, int biome,
            ChunkDefinition below, ChunkDefinition above, GenerationRules rules)
        {
            var options = pool.Where(c => c != null && c.role == role && c.AllowsBiome(biome))
                .OrderBy(c => c.difficulty).ThenBy(c => c.Id).ToList();
            var fits = options.Where(c =>
                (below == null || below.TopGap + c.BottomGap <= rules.MaxPlatformGap) &&
                (above == null || c.TopGap + above.BottomGap <= rules.MaxPlatformGap)).ToList();
            return fits.Count > 0 ? fits[0] : options.FirstOrDefault();
        }
    }
}
