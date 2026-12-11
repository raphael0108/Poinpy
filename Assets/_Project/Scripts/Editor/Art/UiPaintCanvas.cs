using System;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Bảng vẽ pixel thuần (không phụ thuộc AssetDatabase) cho <see cref="UiSkinPainter"/>: bo góc bằng SDF, khử răng cưa 1px.
    /// Gốc toạ độ ở góc dưới-trái (cùng quy ước Texture2D). Màu trộn theo alpha thẳng (straight alpha).
    /// </summary>
    public sealed class UiPaintCanvas
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color[] Pixels;

        /// <summary>Viền 9-slice (trái, dưới, phải, trên) – cùng thứ tự <c>TextureImporter.spriteBorder</c>.</summary>
        public Vector4 Border;

        public UiPaintCanvas(int width, int height, Vector4 border)
        {
            Width = width;
            Height = height;
            Border = border;
            Pixels = new Color[width * height];
        }

        public static Func<float, Color> Solid(Color color) => _ => color;

        /// <summary>Màu theo chiều cao y (px, từ đáy): <paramref name="top"/> tại <paramref name="yTop"/>, <paramref name="bottom"/> tại <paramref name="yBottom"/>.</summary>
        public static Func<float, Color> Vertical(Color top, Color bottom, float yTop, float yBottom) => y =>
        {
            var t = Mathf.Approximately(yTop, yBottom) ? 0f : Mathf.Clamp01((y - yBottom) / (yTop - yBottom));
            return Color.Lerp(bottom, top, t);
        };

        public void FillRoundRect(float x0, float y0, float x1, float y1, float radius, Func<float, Color> colorAtY)
        {
            if (x1 <= x0 || y1 <= y0) return;
            radius = Mathf.Min(radius, (x1 - x0) * 0.5f, (y1 - y0) * 0.5f);
            var cx = (x0 + x1) * 0.5f;
            var cy = (y0 + y1) * 0.5f;
            var hx = (x1 - x0) * 0.5f - radius;
            var hy = (y1 - y0) * 0.5f - radius;

            var xMin = Mathf.Max(0, Mathf.FloorToInt(x0) - 1);
            var xMax = Mathf.Min(Width - 1, Mathf.CeilToInt(x1) + 1);
            var yMin = Mathf.Max(0, Mathf.FloorToInt(y0) - 1);
            var yMax = Mathf.Min(Height - 1, Mathf.CeilToInt(y1) + 1);
            for (var y = yMin; y <= yMax; y++)
            for (var x = xMin; x <= xMax; x++)
            {
                var qx = Mathf.Abs(x + 0.5f - cx) - hx;
                var qy = Mathf.Abs(y + 0.5f - cy) - hy;
                var outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                var sd = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                var coverage = Mathf.Clamp01(0.5f - sd);
                if (coverage > 0f) Blend(x, y, colorAtY(y + 0.5f), coverage);
            }
        }

        public void FillCircle(float cx, float cy, float radius, Func<float, Color> colorAtY) =>
            FillRoundRect(cx - radius, cy - radius, cx + radius, cy + radius, radius, colorAtY);

        /// <summary>Vành tròn (khử răng cưa cả mép trong lẫn mép ngoài) giữa hai bán kính.</summary>
        public void FillRing(float cx, float cy, float outerRadius, float innerRadius, Color color)
        {
            for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                var distance = new Vector2(x + 0.5f - cx, y + 0.5f - cy).magnitude;
                var coverage = Mathf.Clamp01(outerRadius - distance + 0.5f) * Mathf.Clamp01(distance - innerRadius + 0.5f);
                if (coverage > 0f) Blend(x, y, color, coverage);
            }
        }

        /// <summary>Đoạn thẳng đầu tròn (nét vẽ icon).</summary>
        public void FillSegment(Vector2 a, Vector2 b, float halfWidth, Color color)
        {
            var ab = b - a;
            var lengthSq = ab.sqrMagnitude;
            for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                var t = lengthSq > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSq) : 0f;
                var distance = (p - (a + ab * t)).magnitude;
                var coverage = Mathf.Clamp01(halfWidth - distance + 0.5f);
                if (coverage > 0f) Blend(x, y, color, coverage);
            }
        }

        public int OpaquePixelCount(float threshold = 0.5f)
        {
            var count = 0;
            foreach (var pixel in Pixels)
                if (pixel.a >= threshold) count++;
            return count;
        }

        private void Blend(int x, int y, Color src, float coverage)
        {
            var index = y * Width + x;
            var dst = Pixels[index];
            var sa = src.a * coverage;
            var outA = sa + dst.a * (1f - sa);
            if (outA <= 0f)
            {
                Pixels[index] = Color.clear;
                return;
            }
            var rgb = (new Vector3(src.r, src.g, src.b) * sa + new Vector3(dst.r, dst.g, dst.b) * (dst.a * (1f - sa))) / outA;
            Pixels[index] = new Color(rgb.x, rgb.y, rgb.z, outA);
        }
    }
}
