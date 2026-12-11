using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Chunk cố định của Intro Stage, mô tả bằng code (không RNG, không prefab) nên dùng được cả runtime lẫn test.
    /// Toạ độ viết theo "độ cao mặt đáp S so với sàn xuất phát" (S = 0 là sàn xuất phát); x là ô trong lòng màn −5..4.
    /// Mỗi mặt đáp cách mặt đáp liền dưới ≤ <c>maxPlatformGap</c> nên luôn leo được bằng 1 cú phóng.
    /// Zone Zk = bục đích của bước k (id 2..9, Z0 = sàn xuất phát); danh sách bục xem <see cref="Platforms"/>.
    /// </summary>
    public static class TutorialChunkLibrary
    {
        public const int L = -5;
        public const int R = 4;
        /// <summary>y lớp của mặt sàn xuất phát (3 hàng đất, mặt ở y = 3).</summary>
        public const int StartSurfaceLayoutY = 3;

        /// <summary>Id zone (đúng số bước kết thúc ở bục đó).</summary>
        public const int ZoneStart = 0, ZoneLaunch = 2, ZoneCharges = 3, ZoneWall = 4, ZoneDive = 5, ZoneFruit = 6,
            ZoneCombo = 7, ZoneStomp = 8, ZoneHazard = 9;

        /// <summary>Một bục: độ cao mặt đáp S và đoạn ô x0..x1 (gồm cả hai đầu).</summary>
        public readonly struct Platform
        {
            public readonly string Name;
            public readonly int S;
            public readonly int X0;
            public readonly int X1;

            public Platform(string name, int s, int x0, int x1)
            {
                Name = name;
                S = s;
                X0 = x0;
                X1 = x1;
            }

            /// <summary>Đoạn x thế giới [MinX, MaxX].</summary>
            public float MinX => X0;
            public float MaxX => X1 + 1;
            public float CenterX => (MinX + MaxX) * 0.5f;
        }

        public static readonly Platform Floor = new Platform("Floor", 0, L, R);
        public static readonly Platform Z2 = new Platform("Z2", 4, 0, 4);
        public static readonly Platform Thin = new Platform("T", 8, -1, 2);
        public static readonly Platform Z3 = new Platform("Z3", 11, L, -1);
        public static readonly Platform Z4 = new Platform("Z4", 16, L, -1);
        public static readonly Platform Z5 = new Platform("Z5", 21, 2, 4);
        public static readonly Platform Z6 = new Platform("Z6", 26, L, -1);
        public static readonly Platform Z7 = new Platform("Z7", 31, 0, 4);
        public static readonly Platform Z8 = new Platform("Z8", 36, L, -1);
        public static readonly Platform Z9 = new Platform("Z9", 41, L, R);
        public static readonly Platform Top = new Platform("Top", 46, L, R);

        /// <summary>Độ cao mặt bục (S) của zone hạ cánh <paramref name="zoneId"/>; -1 nếu không phải zone bục.</summary>
        public static int ZoneSurface(int zoneId)
        {
            switch (zoneId)
            {
                case ZoneLaunch: return Z2.S;
                case ZoneCharges: return Z3.S;
                case ZoneWall: return Z4.S;
                case ZoneDive: return Z5.S;
                case ZoneFruit: return Z6.S;
                case ZoneCombo: return Z7.S;
                case ZoneStomp: return Z8.S;
                case ZoneHazard: return Z9.S;
                default: return -1;
            }
        }

        /// <summary>Mọi bục theo thứ tự leo (dùng cho test / bot).</summary>
        public static readonly Platform[] Platforms = { Floor, Z2, Thin, Z3, Z4, Z5, Z6, Z7, Z8, Z9, Top };

        // Vật phẩm / đối tượng (ô thế giới theo S; ô y = độ cao S của đáy ô).
        public static readonly Vector2Int[] FruitCells = { new Vector2Int(0, 27), new Vector2Int(-1, 27), new Vector2Int(-2, 27) };
        public static readonly Vector2Int[] CoinCells = { new Vector2Int(-3, 27), new Vector2Int(1, 26) };
        public static readonly Vector2Int[] ComboFruitCells = { new Vector2Int(1, 33), new Vector2Int(2, 34), new Vector2Int(3, 33) };
        public static readonly Vector2Int SlimeCell = new Vector2Int(-3, 36);
        public static readonly Vector2Int StaticHazardCell = new Vector2Int(1, 41);
        public static readonly Vector2Int MovingHazardCell = new Vector2Int(3, 41);
        public static readonly Vector2Int PortalCell = new Vector2Int(1, 46);

        /// <summary>Chunk theo thứ tự từ dưới lên (đáy chunk sau = đỉnh chunk trước).</summary>
        public static List<ChunkDefinition> Create()
        {
            var list = new List<ChunkDefinition>();

            list.Add(new Builder("Tut_Start", ChunkRole.Start, 0, 12)
                .Floor()
                .Plat(Z2).Plat(Thin)
                .Marker(MarkerKind.PlayerStart, -3, 0)
                .Zone(ZoneStart, -3, 0, 2, 2)
                .Zone(ZoneLaunch, 2, Z2.S, 2, 2).Def);

            list.Add(new Builder("Tut_Charges", ChunkRole.Normal, 12, 8)
                .Plat(Z3).Plat(Z4)
                .Zone(ZoneCharges, -3, Z3.S, 2, 2)
                .Zone(ZoneWall, -3, Z4.S, 2, 2).Def);

            list.Add(new Builder("Tut_Dive", ChunkRole.Normal, 20, 12)
                .Plat(Z5).Plat(Z6)
                .Zone(ZoneDive, 3, Z5.S, 1, 2)
                .Zone(ZoneFruit, -3, Z6.S, 2, 2)
                .Fruit(FruitCells).Coin(CoinCells).Def);

            list.Add(new Builder("Tut_Combo", ChunkRole.Normal, 32, 14)
                .Plat(Z7).Plat(Z8).Plat(Z9)
                .Zone(ZoneCombo, 2, Z7.S, 2, 2)
                .Zone(ZoneStomp, -3, Z8.S, 2, 2)
                .Zone(ZoneHazard, -3, Z9.S, 2, 2)
                .Fruit(ComboFruitCells)
                .Marker(MarkerKind.Enemy, SlimeCell.x, SlimeCell.y, MarkerAnchor.Surface, default, 1)
                .Marker(MarkerKind.StaticHazard, StaticHazardCell.x, StaticHazardCell.y, MarkerAnchor.Surface, default, 1)
                .Marker(MarkerKind.MovingHazard, MovingHazardCell.x, MovingHazardCell.y, MarkerAnchor.Surface, new Vector2Int(1, 0), 1).Def);

            list.Add(new Builder("Tut_Top", ChunkRole.Top, 46, 8)
                .Plat(Top)
                .Marker(MarkerKind.Portal, PortalCell.x, PortalCell.y).Def);

            return list;
        }

        /// <summary>Trình dựng một chunk theo toạ độ S (đổi sang hàng cục bộ nội bộ).</summary>
        private sealed class Builder
        {
            public readonly ChunkDefinition Def;
            private readonly int origin;

            public Builder(string id, ChunkRole role, int originLayoutY, int height)
            {
                origin = originLayoutY;
                Def = ScriptableObject.CreateInstance<ChunkDefinition>();
                Def.name = id;
                Def.chunkId = id;
                Def.role = role;
                Def.height = height;
                Def.difficulty = 1;
                Def.stageMask = StageMask.None; // không bao giờ lọt vào run thật
            }

            private int Local(int s) => s + StartSurfaceLayoutY - origin;

            /// <summary>Sàn xuất phát: 2 hàng đất + hàng mặt.</summary>
            public Builder Floor()
            {
                for (var x = L; x <= R; x++)
                {
                    Def.cells.Add(new ChunkCell(x, 0, TileKind.GroundFill));
                    Def.cells.Add(new ChunkCell(x, 1, TileKind.GroundFill));
                    Def.cells.Add(new ChunkCell(x, 2, TileKind.GroundTop));
                }
                return this;
            }

            public Builder Plat(Platform p)
            {
                var row = Local(p.S) - 1;
                for (var x = p.X0; x <= p.X1; x++) Def.cells.Add(new ChunkCell(x, row, TileKind.Platform));
                return this;
            }

            public Builder Marker(MarkerKind kind, int x, int s, MarkerAnchor anchor = MarkerAnchor.Surface, Vector2Int travel = default, int tag = 0)
            {
                Def.markers.Add(new ChunkMarker(kind, new Vector2Int(x, Local(s)), anchor, travel, tag));
                return this;
            }

            public Builder Zone(int id, int x, int s, int halfWidthCells, int heightCells) =>
                Marker(MarkerKind.TutorialZone, x, s, MarkerAnchor.Surface, new Vector2Int(halfWidthCells, heightCells), id);

            public Builder Fruit(Vector2Int[] cells)
            {
                foreach (var c in cells) Marker(MarkerKind.Fruit, c.x, c.y, MarkerAnchor.Air);
                return this;
            }

            public Builder Coin(Vector2Int[] cells)
            {
                foreach (var c in cells) Marker(MarkerKind.Coin, c.x, c.y, MarkerAnchor.Air);
                return this;
            }
        }
    }
}
