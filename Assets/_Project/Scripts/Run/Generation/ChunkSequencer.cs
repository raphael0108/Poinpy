using System;
using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Ghép chunk theo chiều dọc thành một ải. Thuần logic, seed tái lập.
    /// Thứ tự: Start → Normal… (chèn Checkpoint mỗi ~<c>checkpointSpacing</c>, ép chunk nảy tường mỗi
    /// ~<c>wallBounceEveryHeight</c>) → Top (Portal cao ≥ <c>HeightToPortal</c> so với điểm xuất phát).
    /// Mọi cặp chunk liền kề thoả <c>prev.TopGap + next.BottomGap ≤ MaxPlatformGap</c> để luôn leo được bằng 1 cú phóng.
    /// </summary>
    public static class ChunkSequencer
    {
        private const float Epsilon = 1e-4f;
        private const int MaxChunks = 400;
        /// <summary>Không đặt Checkpoint nếu còn ít hơn tỷ lệ này của khoảng cách checkpoint tới Portal.</summary>
        private const float CheckpointSkipNearPortal = 0.25f;

        public class Result
        {
            public readonly List<ChunkPlacement> Placements = new List<ChunkPlacement>();
            public readonly List<string> Errors = new List<string>();
            public int TotalHeight;
            /// <summary>y thế giới của chân player lúc xuất phát (mặt đáp của Start).</summary>
            public int StartY;
            public bool Succeeded => Errors.Count == 0 && Placements.Count > 0;
        }

        public static Result Build(IReadOnlyList<ChunkDefinition> pool, StageType stage, int biomeIndex,
            GenerationRules rules, SeededRandom rng)
        {
            var result = new Result();
            var eligible = pool.Where(c => c != null && c.stageMask.Includes(stage) && c.AllowsBiome(biomeIndex)).ToList();
            var starts = eligible.Where(c => c.role == ChunkRole.Start).ToList();
            var normals = eligible.Where(c => c.role == ChunkRole.Normal).ToList();
            var checkpoints = eligible.Where(c => c.role == ChunkRole.Checkpoint).ToList();
            var tops = eligible.Where(c => c.role == ChunkRole.Top).ToList();

            var needsCheckpoints = rules.HeightToPortal > rules.CheckpointSpacing;
            var needsWall = rules.HeightToPortal >= rules.WallBounceEveryHeight;
            if (starts.Count == 0) result.Errors.Add($"Pool không có chunk Start cho ải {stage}, biome {biomeIndex}.");
            if (normals.Count == 0) result.Errors.Add($"Pool không có chunk Normal cho ải {stage}, biome {biomeIndex}.");
            if (tops.Count == 0) result.Errors.Add($"Pool không có chunk Top cho ải {stage}, biome {biomeIndex}.");
            if (needsCheckpoints && checkpoints.Count == 0)
                result.Errors.Add($"Pool không có chunk Checkpoint cho ải {stage}, biome {biomeIndex}.");
            if (needsWall && !normals.Any(c => c.requiresWallBounce))
                result.Errors.Add($"Pool không có chunk requiresWallBounce cho ải {stage}, biome {biomeIndex}.");
            if (result.Errors.Count > 0) return result;

            var maxHeight = eligible.Max(c => c.height);
            var start = PickWeighted(starts, 0f, rng);
            if (!start.TryGetMarker(MarkerKind.PlayerStart, out var startMarker))
            {
                result.Errors.Add($"Chunk Start '{start.Id}' thiếu marker PlayerStart.");
                return result;
            }
            result.StartY = startMarker.cell.y;

            var prev = start;
            var cursor = start.height;
            result.Placements.Add(new ChunkPlacement(start, 0));

            var lastCheckpoint = 0f;     // độ cao (so với điểm xuất phát) của checkpoint gần nhất
            var lastWallOrigin = 0f;     // đáy chunk nảy tường gần nhất (so với điểm xuất phát)

            for (var i = 0; i < MaxChunks; i++)
            {
                var progress = cursor - prev.height + prev.HighestSurfaceTop - result.StartY; // đỉnh mặt đáp cao nhất hiện có
                var remaining = rules.HeightToPortal - progress;

                if (needsCheckpoints && progress - lastCheckpoint >= rules.CheckpointSpacing
                    && remaining >= rules.CheckpointSpacing * CheckpointSkipNearPortal)
                {
                    var options = checkpoints.Where(c => Connects(prev, c, rules)).ToList();
                    if (options.Count > 0)
                    {
                        var chosen = PickWeighted(options, Difficulty(progress, rules), rng);
                        chosen.TryGetMarker(MarkerKind.Checkpoint, out var cpMarker);
                        lastCheckpoint = cursor + cpMarker.cell.y - result.StartY;
                        Place(result, chosen, ref cursor, ref prev);
                        continue;
                    }
                }

                var finishers = tops.Where(t => Connects(prev, t, rules) && PortalHeight(t, cursor, result.StartY) >= rules.HeightToPortal).ToList();
                if (finishers.Count > 0)
                {
                    Place(result, PickWeighted(finishers, Difficulty(progress, rules), rng), ref cursor, ref prev);
                    result.TotalHeight = cursor;
                    return result;
                }

                var candidates = normals.Where(c => Connects(prev, c, rules)).ToList();
                if (candidates.Count > 1) candidates.Remove(prev); // không lặp cùng chunk liền nhau
                if (candidates.Count == 0)
                {
                    result.Errors.Add($"Không có chunk Normal nối được sau '{prev.Id}' ở y={cursor} (gap tối đa {rules.MaxPlatformGap}).");
                    return result;
                }

                var wallDue = needsWall && cursor - result.StartY - lastWallOrigin >= rules.WallBounceEveryHeight - 2f * maxHeight;
                if (wallDue)
                {
                    var wallOptions = candidates.Where(c => c.requiresWallBounce).ToList();
                    if (wallOptions.Count > 0) candidates = wallOptions;
                }

                var next = PickWeighted(candidates, Difficulty(progress, rules), rng);
                if (next.requiresWallBounce) lastWallOrigin = cursor - result.StartY;
                Place(result, next, ref cursor, ref prev);
            }

            result.Errors.Add($"Quá {MaxChunks} chunk mà chưa tới Portal – kiểm tra chiều cao chunk Normal.");
            return result;
        }

        private static void Place(Result result, ChunkDefinition chunk, ref int cursor, ref ChunkDefinition prev)
        {
            result.Placements.Add(new ChunkPlacement(chunk, cursor));
            cursor += chunk.height;
            prev = chunk;
        }

        private static bool Connects(ChunkDefinition prev, ChunkDefinition next, GenerationRules rules) =>
            prev.TopGap + next.BottomGap <= rules.MaxPlatformGap + Epsilon;

        private static float PortalHeight(ChunkDefinition top, int origin, int startY)
        {
            top.TryGetMarker(MarkerKind.Portal, out var portal);
            return origin + portal.cell.y - startY;
        }

        /// <summary>Độ khó mục tiêu 1..3 tăng dần theo độ cao đã leo.</summary>
        private static float Difficulty(float progress, GenerationRules rules) =>
            1f + 2f * Mathf.Clamp01(rules.HeightToPortal > 0f ? progress / rules.HeightToPortal : 1f);

        private static ChunkDefinition PickWeighted(IReadOnlyList<ChunkDefinition> options, float targetDifficulty, SeededRandom rng)
        {
            var weights = new float[options.Count];
            for (var i = 0; i < weights.Length; i++)
            {
                var closeness = targetDifficulty <= 0f ? 1f : 1f / (1f + Math.Abs(options[i].difficulty - targetDifficulty));
                weights[i] = options[i].weight * closeness;
            }
            var index = rng.PickWeighted(weights);
            return index >= 0 ? options[index] : rng.Pick(options);
        }
    }
}
