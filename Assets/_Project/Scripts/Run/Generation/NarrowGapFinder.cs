using System;
using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Run
{
    public static class NarrowGapFinder
    {
        public const int MinGapCells = 2;

        public static List<Vector2Int> Find(Func<Vector2Int, bool> isSolid, int wallLeftX, int wallRightX, int yMin, int yMax)
        {
            var result = new List<Vector2Int>();
            for (var y = yMin; y <= yMax; y++)
            {
                var lastSolid = wallLeftX;
                for (var x = wallLeftX + 1; x <= wallRightX; x++)
                {
                    if (!isSolid(new Vector2Int(x, y))) continue;
                    var gap = x - lastSolid - 1;
                    if (gap > 0 && gap < MinGapCells)
                        for (var gx = lastSolid + 1; gx < x; gx++) result.Add(new Vector2Int(gx, y));
                    lastSolid = x;
                }
            }
            return result;
        }
    }
}
