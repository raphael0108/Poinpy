using System;
using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Tìm khe hở rộng đúng 1 ô trên cùng một hàng, kẹp giữa hai ô đặc (tường–platform hoặc platform–platform).
    /// Khe 1 ô không đủ chỗ nảy ra nhưng đủ để player tựa vào hai góc và bị kẹt. Hợp lệ: khe 0 (sát) hoặc ≥ 2 ô.
    /// </summary>
    public static class NarrowGapFinder
    {
        public const int MinGapCells = 2;

        /// <param name="isSolid">Ô đặc (đã gồm tường).</param>
        /// <param name="wallLeftX">x của tường trái.</param>
        /// <param name="wallRightX">x của tường phải.</param>
        /// <returns>Ô trống (x, y) nằm trong khe hẹp.</returns>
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
