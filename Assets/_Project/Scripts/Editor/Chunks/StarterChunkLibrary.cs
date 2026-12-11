using System.Collections.Generic;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Editor.Chunks
{
    /// <summary>
    /// Bộ chunk khởi đầu (19) mô tả bằng code, theo các mẫu hàng của builder thử nghiệm (hàng so le, hàng nảy tường có tấm chắn,
    /// hàng checkpoint rộng, hàng đỉnh + Portal). Chỉ là điểm xuất phát: <see cref="StarterChunkBuilder"/> ghi thành prefab,
    /// người dùng sửa tay prefab rồi Bake. Lòng màn x −5..4; khe giữa tường/platform cùng hàng phải 0 hoặc ≥ 2 ô (NarrowGapFinder); mặt đáp = y hàng + 1; Slot/Coin ghi theo ô chứa đối tượng.
    /// Hình chunk nảy tường (W_*) cần người dùng chỉnh tay sau khi thử.
    /// </summary>
    public static class StarterChunkLibrary
    {
        private const int L = -5;
        private const int R = 4;
        private const StageMask HazardStages = StageMask.Survival | StageMask.Hybrid | StageMask.Boss;

        public static List<ChunkDefinition> Build()
        {
            var specs = new List<Spec>
            {
                // ---- Start ----
                Start("Start_Plain", pit: false),
                Start("Start_Pit", pit: true),

                // ---- Normal cao 8 (mặt đáp thấp nhất 2, cao nhất 6) ----
                new Spec("N_Stagger_L", ChunkRole.Normal, 8, 1).Row(1, L, -2).Row(5, 0, R)
                    .Slot(-4, 2).Slot(2, 6).Air(0, 4).Coin(-3, 3),
                new Spec("N_Stagger_R", ChunkRole.Normal, 8, 1).Row(1, 0, R).Row(5, L, -1)
                    .Slot(2, 2).Slot(-3, 6).Air(0, 4).Coin(1, 3),
                new Spec("N_Wide", ChunkRole.Normal, 8, 1).Row(1, L, 2).Row(5, -3, 2)
                    .Slot(-2, 2).Slot(1, 6).Air(0, 4),
                new Spec("N_Steps", ChunkRole.Normal, 8, 2).Row(1, L, -3).Row(3, -1, 1).Row(5, 3, R)
                    .Slot(-4, 2).Slot(0, 4).Slot(3, 6).Air(2, 3),
                new Spec("N_Islands", ChunkRole.Normal, 8, 2).Row(1, L, -2).Row(1, 1, R).Row(5, -3, -1).Row(5, 2, R)
                    .Slot(-3, 2).Slot(2, 2).Slot(-2, 6).Slot(3, 6),
                new Spec("N_Narrow", ChunkRole.Normal, 8, 3).Row(1, -1, 0).Row(5, 2, R)
                    .Air(-1, 3).Air(2, 4).Coin(0, 3),
                new Spec("N_Zigzag", ChunkRole.Normal, 8, 3).Row(1, L, -3).Row(5, -1, 0).Row(5, 3, R)
                    .Slot(-4, 2).Slot(-1, 6).Slot(4, 6).Air(1, 3),

                // ---- Normal cao 10 ----
                new Spec("N_Tall", ChunkRole.Normal, 10, 2).Row(1, L, -2).Row(4, 1, R).Row(8, L, -1)
                    .Slot(-4, 2).Slot(2, 5).Slot(-3, 9).Air(0, 6),

                // ---- Có chướng ngại di động cố định (chỉ ải có bẫy: không dùng cho Speed Rush) ----
                new Spec("N_Patrol", ChunkRole.Normal, 8, 2, stages: HazardStages).Row(1, L, R).Row(5, -3, 2)
                    .Marker(MarkerKind.MovingHazard, 0, 2, MarkerAnchor.Surface, new Vector2Int(2, 0)).Slot(-3, 6).Air(3, 4),
                new Spec("N_Sweep", ChunkRole.Normal, 8, 3, stages: HazardStages).Row(1, L, -2).Row(1, 1, R).Row(5, L, R)
                    .Marker(MarkerKind.MovingHazard, 0, 3, MarkerAnchor.Air, new Vector2Int(2, 0)).Slot(-4, 2).Slot(3, 6),

                // ---- Nảy tường (cao 10: hàng thấp một bên, tấm chắn ngay phía trên, hàng cao bên đối diện) ----
                new Spec("W_Right", ChunkRole.Normal, 10, 2, wallBounce: true)
                    .Row(1, L, -3).Row(5, L, -2, TileKind.GroundFill).Row(7, 1, R)
                    .Slot(-4, 2).Slot(3, 8).Coin(-1, 3).Air(0, 6),
                new Spec("W_Left", ChunkRole.Normal, 10, 2, wallBounce: true)
                    .Row(1, 2, R).Row(5, 1, R, TileKind.GroundFill).Row(7, L, -2)
                    .Slot(3, 2).Slot(-4, 8).Coin(1, 3).Air(0, 6),
                new Spec("W_Right_Hard", ChunkRole.Normal, 10, 3, wallBounce: true)
                    .Row(1, L, -4).Row(5, L, -1, TileKind.GroundFill).Row(7, 2, R)
                    .Slot(-5, 2).Slot(3, 8).Air(0, 6),

                // ---- Checkpoint (cao 8) ----
                new Spec("Checkpoint_Wide", ChunkRole.Checkpoint, 8, 1).Row(1, L, R).Row(5, -3, 2)
                    .Marker(MarkerKind.Checkpoint, 0, 2).Slot(-2, 6),
                new Spec("Checkpoint_Split", ChunkRole.Checkpoint, 8, 1).Row(1, L, 2).Row(5, L, -2).Row(5, 1, R)
                    .Marker(MarkerKind.Checkpoint, 0, 2).Slot(2, 6),

                // ---- Top (cao 8, Portal đứng trên hàng y5) ----
                new Spec("Top_Wide", ChunkRole.Top, 8, 1).Row(1, L, 2).Row(5, L, R)
                    .Marker(MarkerKind.Portal, 0, 6).Slot(-3, 2),
                new Spec("Top_Narrow", ChunkRole.Top, 8, 1).Row(1, L, R).Row(5, -3, 2)
                    .Marker(MarkerKind.Portal, 0, 6).Slot(3, 2),
            };

            var result = new List<ChunkDefinition>();
            foreach (var spec in specs) result.Add(spec.Def);
            return result;
        }

        private static Spec Start(string id, bool pit)
        {
            var s = new Spec(id, ChunkRole.Start, 9, 1);
            for (var x = L; x <= R; x++)
            {
                if (pit && (x == 1 || x == 2)) continue; // vực nhỏ 2 ô
                s.Def.cells.Add(new ChunkCell(x, 0, TileKind.GroundFill));
                s.Def.cells.Add(new ChunkCell(x, 1, TileKind.GroundFill));
                s.Def.cells.Add(new ChunkCell(x, 2, TileKind.GroundTop));
            }
            return s.Row(6, -3, 1).Marker(MarkerKind.PlayerStart, -3, 3).Slot(-2, 7);
        }

        /// <summary>Trình dựng chunk gọn (chỉ dùng trong thư viện này).</summary>
        private sealed class Spec
        {
            public readonly ChunkDefinition Def;

            public Spec(string id, ChunkRole role, int height, int difficulty, bool wallBounce = false, StageMask stages = StageMask.All)
            {
                Def = ScriptableObject.CreateInstance<ChunkDefinition>();
                Def.name = id;
                Def.chunkId = id;
                Def.role = role;
                Def.height = height;
                Def.difficulty = difficulty;
                Def.requiresWallBounce = wallBounce;
                Def.stageMask = stages;
            }

            public Spec Row(int y, int x0, int x1, TileKind kind = TileKind.Platform)
            {
                for (var x = x0; x <= x1; x++) Def.cells.Add(new ChunkCell(x, y, kind));
                return this;
            }

            public Spec Marker(MarkerKind kind, int x, int y, MarkerAnchor anchor = MarkerAnchor.Surface, Vector2Int travel = default)
            {
                Def.markers.Add(new ChunkMarker(kind, new Vector2Int(x, y), anchor, travel));
                return this;
            }

            public Spec Slot(int x, int y) => Marker(MarkerKind.Slot, x, y);

            public Spec Air(int x, int y) => Marker(MarkerKind.Slot, x, y, MarkerAnchor.Air);

            public Spec Coin(int x, int y) => Marker(MarkerKind.Coin, x, y, MarkerAnchor.Air);
        }
    }
}
