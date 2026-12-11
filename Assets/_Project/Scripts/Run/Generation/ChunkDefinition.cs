using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Một đoạn màn theo chiều dọc, chỉnh tay được (prefab chunk → menu Bake → asset này).
    /// Toạ độ ô cục bộ: x trong lòng màn (không gồm tường), y từ 0 ở đáy chunk. Các chunk xếp chồng lên nhau;
    /// <see cref="BottomGap"/> + <see cref="TopGap"/> của hai chunk liền kề phải ≤ <c>maxPlatformGap</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Chunk Definition", fileName = "Chunk_")]
    public class ChunkDefinition : ScriptableObject
    {
        public string chunkId;
        public ChunkRole role = ChunkRole.Normal;
        [Tooltip("Ải nào được dùng chunk này.")]
        public StageMask stageMask = StageMask.All;
        [Tooltip("Bit i = biome thứ i được dùng; 0 = mọi biome.")]
        public int biomeMask;
        [Range(1, 3)] public int difficulty = 1;
        [Tooltip("Trọng số rút ngẫu nhiên.")]
        public float weight = 1f;
        [Tooltip("Chiều cao chunk (ô).")]
        public int height = 10;
        [Tooltip("Cần nảy tường mới tới được tầng kế (hàng 'cách xa' + tấm chắn giữa).")]
        public bool requiresWallBounce;
        public List<ChunkCell> cells = new List<ChunkCell>();
        public List<ChunkMarker> markers = new List<ChunkMarker>();

        public string Id => string.IsNullOrEmpty(chunkId) ? name : chunkId;

        public bool AllowsBiome(int biomeIndex) => biomeMask == 0 || (biomeMask & (1 << biomeIndex)) != 0;

        /// <summary>Độ cao (đỉnh mặt đáp, ô) của mặt đáp thấp nhất; -1 nếu không có.</summary>
        public int LowestSurfaceTop => SurfaceTop(true);

        /// <summary>Độ cao (đỉnh mặt đáp, ô) của mặt đáp cao nhất; -1 nếu không có.</summary>
        public int HighestSurfaceTop => SurfaceTop(false);

        /// <summary>Khoảng trống từ đáy chunk tới mặt đáp thấp nhất (vô cực nếu không có mặt đáp).</summary>
        public float BottomGap => LowestSurfaceTop < 0 ? float.PositiveInfinity : LowestSurfaceTop;

        /// <summary>Khoảng trống từ mặt đáp cao nhất tới đỉnh chunk (vô cực nếu không có mặt đáp).</summary>
        public float TopGap => HighestSurfaceTop < 0 ? float.PositiveInfinity : height - HighestSurfaceTop;

        public bool TryGetMarker(MarkerKind kind, out ChunkMarker marker)
        {
            foreach (var m in markers)
            {
                if (m.kind != kind) continue;
                marker = m;
                return true;
            }
            marker = default;
            return false;
        }

        public int CountMarkers(MarkerKind kind)
        {
            var n = 0;
            foreach (var m in markers)
                if (m.kind == kind) n++;
            return n;
        }

        private HashSet<Vector2Int> SolidSet()
        {
            var set = new HashSet<Vector2Int>();
            foreach (var c in cells) set.Add(new Vector2Int(c.x, c.y));
            return set;
        }

        private int SurfaceTop(bool lowest)
        {
            var solid = SolidSet();
            var best = -1;
            foreach (var c in solid)
            {
                if (solid.Contains(new Vector2Int(c.x, c.y + 1))) continue; // ô có ô đặc phía trên không phải mặt đáp
                var top = c.y + 1;
                if (best < 0 || (lowest ? top < best : top > best)) best = top;
            }
            return best;
        }

        /// <summary>
        /// Kiểm tra chunk (khi bake / test): ô và marker trong lòng màn, marker đứng trên mặt đáp, marker bắt buộc theo vai trò.
        /// </summary>
        /// <returns>Danh sách lỗi; rỗng = hợp lệ.</returns>
        public List<string> Validate(int minX, int maxX)
        {
            var errors = new List<string>();
            var id = Id;

            if (height <= 0) errors.Add($"[{id}] height phải > 0.");
            if (weight <= 0f) errors.Add($"[{id}] weight phải > 0.");

            var solid = new HashSet<Vector2Int>();
            foreach (var c in cells)
            {
                if (c.x < minX || c.x > maxX || c.y < 0 || c.y >= height)
                    errors.Add($"[{id}] ô ({c.x},{c.y}) nằm ngoài lòng màn x[{minX},{maxX}] y[0,{height - 1}].");
                if (!solid.Add(new Vector2Int(c.x, c.y)))
                    errors.Add($"[{id}] ô ({c.x},{c.y}) bị khai báo hai lần.");
            }
            if (HighestSurfaceTop < 0) errors.Add($"[{id}] không có mặt đáp nào.");

            var gaps = NarrowGapFinder.Find(p => solid.Contains(p) || p.x == minX - 1 || p.x == maxX + 1, minX - 1, maxX + 1, 0, height - 1);
            if (gaps.Count > 0)
                errors.Add($"[{id}] khe hẹp 1 ô giữa tường/platform tại {gaps[0]} (+{gaps.Count - 1} ô); khe phải là 0 hoặc ≥ {NarrowGapFinder.MinGapCells} ô.");

            foreach (var m in markers)
            {
                var cell = m.cell;
                if (cell.x < minX || cell.x > maxX || cell.y < 0 || cell.y >= height)
                {
                    errors.Add($"[{id}] marker {m.kind} {cell} nằm ngoài lòng màn.");
                    continue;
                }
                if (solid.Contains(cell)) errors.Add($"[{id}] marker {m.kind} {cell} nằm trong ô đặc.");

                if (NeedsSupport(m) && !solid.Contains(cell + Vector2Int.down))
                    errors.Add($"[{id}] marker {m.kind} {cell} phải đứng trên mặt đáp (ô dưới trống).");

                if (m.kind != MarkerKind.MovingHazard) continue;
                if (m.travel == Vector2Int.zero)
                {
                    errors.Add($"[{id}] MovingHazard {cell} chưa có travel.");
                    continue;
                }
                for (var dx = -m.travel.x; dx <= m.travel.x; dx++)
                for (var dy = -m.travel.y; dy <= m.travel.y; dy++)
                {
                    var p = new Vector2Int(cell.x + dx, cell.y + dy);
                    if (p.x < minX || p.x > maxX || p.y < 0 || p.y >= height || solid.Contains(p))
                        errors.Add($"[{id}] đường đi MovingHazard {cell} bị chặn tại {p}.");
                }
            }

            CheckRoleMarker(errors, id, ChunkRole.Start, MarkerKind.PlayerStart);
            CheckRoleMarker(errors, id, ChunkRole.Checkpoint, MarkerKind.Checkpoint);
            CheckRoleMarker(errors, id, ChunkRole.Top, MarkerKind.Portal);
            return errors;
        }

        private static bool NeedsSupport(ChunkMarker m)
        {
            switch (m.kind)
            {
                case MarkerKind.PlayerStart:
                case MarkerKind.Checkpoint:
                case MarkerKind.Portal:
                case MarkerKind.Enemy:
                case MarkerKind.StaticHazard:
                    return true;
                case MarkerKind.Slot:
                case MarkerKind.MovingHazard:
                    return m.anchor == MarkerAnchor.Surface;
                default:
                    return false; // Fruit / Coin lơ lửng
            }
        }

        private void CheckRoleMarker(List<string> errors, string id, ChunkRole requiredRole, MarkerKind kind)
        {
            var count = CountMarkers(kind);
            if (role == requiredRole && count != 1)
                errors.Add($"[{id}] chunk {role} cần đúng 1 marker {kind} (đang có {count}).");
            else if (role != requiredRole && count > 0)
                errors.Add($"[{id}] marker {kind} chỉ được có ở chunk {requiredRole}.");
        }
    }
}
