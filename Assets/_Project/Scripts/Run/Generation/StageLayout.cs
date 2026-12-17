using System.Collections.Generic;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Run
{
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

        public float StartY
        {
            get
            {
                var s = FirstSpawn(SpawnKind.PlayerStart);
                return s != null ? s.Position.y : float.NaN;
            }
        }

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
