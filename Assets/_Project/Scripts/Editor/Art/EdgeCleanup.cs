using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>Kết quả dọn một frame.</summary>
    public readonly struct EdgeCleanupResult
    {
        public readonly int FadedPixels;
        public readonly int IslandsRemoved;
        public readonly int IslandPixels;
        public readonly int ProtectedIslands;

        public EdgeCleanupResult(int fadedPixels, int islandsRemoved, int islandPixels, int protectedIslands)
        {
            FadedPixels = fadedPixels;
            IslandsRemoved = islandsRemoved;
            IslandPixels = islandPixels;
            ProtectedIslands = protectedIslands;
        }
    }

    /// <summary>
    /// Dọn viền sprite pixel-art (thuần, test được): (1) pixel alpha &lt; <c>alphaCutoff</c> → trong suốt hẳn; (2) cụm pixel rời (8-liên thông)
    /// nhỏ hơn <c>minIslandPixels</c> và không phải cụm lớn nhất → xoá. Cụm nào chứa pixel quyết định hình chữ nhật đặc
    /// (alpha ≥ <see cref="OpaqueBounds.SolidAlpha"/>) của frame thì được GIỮ → hitbox boss (tính từ hình chữ nhật đặc) không đổi.
    /// </summary>
    public static class EdgeCleanup
    {
        private static readonly Vector2Int[] Neighbours =
        {
            new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1), new Vector2Int(-1, 0),
            new Vector2Int(1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1),
        };

        /// <param name="pixels">Toàn texture (hàng 0 ở dưới). Bị sửa tại chỗ.</param>
        public static EdgeCleanupResult Clean(Color32[] pixels, int textureWidth, RectInt frame, byte alphaCutoff, int minIslandPixels)
        {
            var hasSolid = OpaqueBounds.TryCompute(pixels, textureWidth, frame, OpaqueBounds.SolidAlpha, out var solid);

            // 1) Cắt viền mờ.
            var faded = 0;
            for (var y = frame.yMin; y < frame.yMax; y++)
            for (var x = frame.xMin; x < frame.xMax; x++)
            {
                var p = pixels[y * textureWidth + x];
                if (p.a == 0 || p.a >= alphaCutoff) continue;
                pixels[y * textureWidth + x] = new Color32(0, 0, 0, 0);
                faded++;
            }

            // 2) Cụm rời nhỏ.
            var width = frame.width;
            var height = frame.height;
            var label = new int[width * height];
            var components = new List<List<int>>();
            var stack = new Stack<int>();
            for (var start = 0; start < label.Length; start++)
            {
                if (label[start] != 0 || !Visible(pixels, textureWidth, frame, start)) continue;
                var id = components.Count + 1;
                var members = new List<int>();
                label[start] = id;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    var cur = stack.Pop();
                    members.Add(cur);
                    var cx = cur % width;
                    var cy = cur / width;
                    foreach (var n in Neighbours)
                    {
                        var nx = cx + n.x;
                        var ny = cy + n.y;
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                        var ni = ny * width + nx;
                        if (label[ni] != 0 || !Visible(pixels, textureWidth, frame, ni)) continue;
                        label[ni] = id;
                        stack.Push(ni);
                    }
                }
                components.Add(members);
            }

            var largest = -1;
            for (var i = 0; i < components.Count; i++)
                if (largest < 0 || components[i].Count > components[largest].Count) largest = i;

            int removed = 0, removedPixels = 0, kept = 0;
            for (var i = 0; i < components.Count; i++)
            {
                var members = components[i];
                if (i == largest || members.Count >= minIslandPixels) continue;
                if (hasSolid && DefinesSolidBounds(pixels, textureWidth, frame, members, solid))
                {
                    kept++;
                    continue;
                }
                foreach (var index in members)
                    pixels[(frame.yMin + index / width) * textureWidth + frame.xMin + index % width] = new Color32(0, 0, 0, 0);
                removed++;
                removedPixels += members.Count;
            }
            return new EdgeCleanupResult(faded, removed, removedPixels, kept);
        }

        private static bool Visible(Color32[] pixels, int textureWidth, RectInt frame, int localIndex) =>
            pixels[(frame.yMin + localIndex / frame.width) * textureWidth + frame.xMin + localIndex % frame.width].a > 0;

        /// <summary>Cụm có pixel đặc nằm trên một trong 4 mép của hình chữ nhật đặc ban đầu → xoá nó sẽ làm đổi hitbox.</summary>
        private static bool DefinesSolidBounds(Color32[] pixels, int textureWidth, RectInt frame, List<int> members, RectInt solid)
        {
            foreach (var index in members)
            {
                var x = frame.xMin + index % frame.width;
                var y = frame.yMin + index / frame.width;
                if (pixels[y * textureWidth + x].a < OpaqueBounds.SolidAlpha) continue;
                if (x == solid.xMin || x == solid.xMax - 1 || y == solid.yMin || y == solid.yMax - 1) return true;
            }
            return false;
        }
    }
}
