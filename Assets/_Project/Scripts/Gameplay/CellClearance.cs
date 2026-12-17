using System;
using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class CellClearance
    {
        public static bool IsClear(Func<Vector2Int, bool> isSolid, Vector2Int cell, int clearance)
        {
            for (var dx = -clearance; dx <= clearance; dx++)
            for (var dy = -clearance; dy <= clearance; dy++)
                if (isSolid(new Vector2Int(cell.x + dx, cell.y + dy))) return false;
            return true;
        }

        public static bool TryFindNearest(Func<Vector2Int, bool> isSolid, Func<Vector2Int, bool> isTaken,
            Vector2Int desired, int clearance, RectInt area, int maxRadius, out Vector2Int result)
        {
            for (var r = 0; r <= maxRadius; r++)
            {
                for (var dy = 0; dy <= r; dy++)
                for (var dx = 0; dx <= r; dx++)
                {
                    if (Math.Max(dx, dy) != r) continue;
                    for (var sy = 1; sy >= (dy == 0 ? 1 : -1); sy -= 2)
                    for (var sx = 1; sx >= (dx == 0 ? 1 : -1); sx -= 2)
                    {
                        var cell = new Vector2Int(desired.x + sx * dx, desired.y + sy * dy);
                        if (!area.Contains(cell) || (isTaken != null && isTaken(cell))) continue;
                        if (!IsClear(isSolid, cell, clearance)) continue;
                        result = cell;
                        return true;
                    }
                }
            }
            result = desired;
            return false;
        }

        public static Vector2Int CellOf(Vector2 world) => new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        public static Vector3 CellCenter(Vector2Int cell) => new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
    }
}
