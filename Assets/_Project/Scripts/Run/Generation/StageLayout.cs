using System.Collections.Generic;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Bản thiết kế một ải sau khi sinh: ô Ground, tường, đối tượng, vị trí xuất phát / checkpoint / Portal
    /// (toạ độ ô thế giới, x trong lòng màn từ <see cref="MinX"/> tới <see cref="MaxX"/>). Thuần dữ liệu;
    /// <c>StageBuilder</c> biến nó thành tilemap + prefab.
    /// </summary>
    public class StageLayout
    {
        private readonly HashSet<Vector2Int> ground = new HashSet<Vector2Int>();

        public StageType StageType;
        public int BiomeIndex;
        public int Seed;
        public int MinX;
        public int MaxX;
        public int TotalHeight;
        public readonly List<LayoutCell> Ground = new List<LayoutCell>();
        public readonly List<LayoutSpawn> Spawns = new List<LayoutSpawn>();
        public readonly List<ChunkPlacement> Placements = new List<ChunkPlacement>();
        /// <summary>Lỗi sinh màn (rỗng = ổn). Validator kiểm thêm luật nội dung.</summary>
        public readonly List<string> Errors = new List<string>();

        public int ChunkWidthCells => MaxX - MinX + 1;
        public int WallLeftX => MinX - 1;
        public int WallRightX => MaxX + 1;

        public void AddGround(int x, int y, TileKind kind)
        {
            if (!ground.Add(new Vector2Int(x, y))) return;
            Ground.Add(new LayoutCell(x, y, kind));
        }

        public bool IsGround(Vector2Int cell) => ground.Contains(cell);

        public bool IsWall(Vector2Int cell) => cell.x == WallLeftX || cell.x == WallRightX;

        /// <summary>Ô đặc: Ground hoặc tường (tường suốt chiều cao màn).</summary>
        public bool IsSolid(Vector2Int cell) => IsWall(cell) || ground.Contains(cell);

        public LayoutSpawn FirstSpawn(SpawnKind kind)
        {
            foreach (var s in Spawns)
                if (s.Kind == kind) return s;
            return null;
        }

        public IEnumerable<LayoutSpawn> SpawnsOf(SpawnKind kind)
        {
            foreach (var s in Spawns)
                if (s.Kind == kind) yield return s;
        }

        /// <summary>y chân player lúc xuất phát; NaN nếu chưa có PlayerStart.</summary>
        public float StartY
        {
            get
            {
                var s = FirstSpawn(SpawnKind.PlayerStart);
                return s != null ? s.Position.y : float.NaN;
            }
        }

        /// <summary>Độ cao Portal so với điểm xuất phát (units); NaN nếu thiếu Portal/PlayerStart.</summary>
        public float PortalHeight
        {
            get
            {
                var p = FirstSpawn(SpawnKind.Portal);
                return p != null ? p.Position.y - StartY : float.NaN;
            }
        }
    }
}
