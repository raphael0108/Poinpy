using System;
using System.Collections.Generic;
using Poinpy.Run;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Poinpy.Tests
{
    /// <summary>
    /// Dựng chunk giả trong test (lòng màn x −5..4). Mọi chunk Normal/Checkpoint/Top có mặt đáp ở y=2 và y=6
    /// (BottomGap 2, TopGap 2 → nối được với nhau, gap trong chunk 4 ≤ maxPlatformGap 5).
    /// </summary>
    public sealed class ChunkFactory : IDisposable
    {
        public const int MinX = -5;
        public const int MaxX = 4;

        private readonly List<Object> created = new List<Object>();

        public ChunkDefinition Make(string id, ChunkRole role, int height, int difficulty = 1,
            StageMask stages = StageMask.All, int biomeMask = 0, bool wallBounce = false)
        {
            var chunk = ScriptableObject.CreateInstance<ChunkDefinition>();
            chunk.name = id;
            chunk.chunkId = id;
            chunk.role = role;
            chunk.height = height;
            chunk.difficulty = difficulty;
            chunk.stageMask = stages;
            chunk.biomeMask = biomeMask;
            chunk.requiresWallBounce = wallBounce;
            created.Add(chunk);
            return chunk;
        }

        public static ChunkDefinition Row(ChunkDefinition chunk, int y, int x0, int x1, TileKind kind = TileKind.Platform)
        {
            for (var x = x0; x <= x1; x++) chunk.cells.Add(new ChunkCell(x, y, kind));
            return chunk;
        }

        public static ChunkDefinition Marker(ChunkDefinition chunk, MarkerKind kind, int x, int y,
            MarkerAnchor anchor = MarkerAnchor.Surface, Vector2Int travel = default)
        {
            chunk.markers.Add(new ChunkMarker(kind, new Vector2Int(x, y), anchor, travel));
            return chunk;
        }

        /// <summary>Đoạn đầu ải cao 9: sàn (mặt y=3) + 1 platform (mặt y=7). PlayerStart (−3,3).</summary>
        public ChunkDefinition Start(string id = "Start", StageMask stages = StageMask.All, int biomeMask = 0)
        {
            var c = Make(id, ChunkRole.Start, 9, 1, stages, biomeMask);
            Row(c, 0, MinX, MaxX, TileKind.GroundFill);
            Row(c, 1, MinX, MaxX, TileKind.GroundFill);
            Row(c, 2, MinX, MaxX, TileKind.GroundTop);
            Row(c, 6, -3, 1);
            Marker(c, MarkerKind.PlayerStart, -3, 3);
            Marker(c, MarkerKind.Slot, -2, 7);
            return c;
        }

        /// <summary>Chunk thường cao 8: hàng y=1 và y=5, hai nửa đối nhau theo <paramref name="flip"/>.</summary>
        public ChunkDefinition Normal(string id, int difficulty = 1, bool flip = false, StageMask stages = StageMask.All,
            int biomeMask = 0)
        {
            var c = Make(id, ChunkRole.Normal, 8, difficulty, stages, biomeMask);
            Row(c, 1, flip ? 0 : -5, flip ? 4 : -2);
            Row(c, 5, flip ? -5 : 0, flip ? -1 : 4);
            Marker(c, MarkerKind.Slot, flip ? 2 : -4, 2);
            Marker(c, MarkerKind.Slot, flip ? -3 : 2, 6);
            Marker(c, MarkerKind.Slot, 0, 4, MarkerAnchor.Air);
            Marker(c, MarkerKind.Coin, flip ? 1 : -3, 3, MarkerAnchor.Air);
            return c;
        }

        /// <summary>Chunk cần nảy tường cao 10: hai platform sát hai mép + tấm chắn giữa (như hàng "cách xa").</summary>
        public ChunkDefinition WallBounce(string id, int difficulty = 2, StageMask stages = StageMask.All, int biomeMask = 0)
        {
            var c = Make(id, ChunkRole.Normal, 10, difficulty, stages, biomeMask, wallBounce: true);
            Row(c, 1, -5, -4);
            Row(c, 1, 3, 4);
            Row(c, 4, -2, 1, TileKind.GroundFill);
            Row(c, 7, -5, -3);
            Row(c, 7, 2, 4);
            Marker(c, MarkerKind.Slot, 3, 8);
            Marker(c, MarkerKind.Coin, 0, 6, MarkerAnchor.Air);
            return c;
        }

        public ChunkDefinition Checkpoint(string id = "Checkpoint", StageMask stages = StageMask.All, int biomeMask = 0)
        {
            var c = Make(id, ChunkRole.Checkpoint, 8, 1, stages, biomeMask);
            Row(c, 1, MinX, MaxX);
            Row(c, 5, -3, 2);
            Marker(c, MarkerKind.Checkpoint, 0, 2);
            return c;
        }

        public ChunkDefinition Top(string id = "Top", StageMask stages = StageMask.All, int biomeMask = 0)
        {
            var c = Make(id, ChunkRole.Top, 8, 1, stages, biomeMask);
            Row(c, 1, MinX, 2);
            Row(c, 5, MinX, MaxX);
            Marker(c, MarkerKind.Portal, 0, 6);
            return c;
        }

        /// <summary>Pool đủ vai trò cho mọi ải/biome: 1 Start, 4 Normal, 2 WallBounce, 1 Checkpoint, 1 Top.</summary>
        public List<ChunkDefinition> StandardPool() => new List<ChunkDefinition>
        {
            Start(),
            Normal("N1", 1), Normal("N2", 1, flip: true), Normal("N3", 2), Normal("N4", 3, flip: true),
            WallBounce("W1"), WallBounce("W2", 3),
            Checkpoint(), Top(),
        };

        public void Dispose()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }
    }
}
