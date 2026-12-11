using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>Vùng pixel đặc (alpha ≥ ngưỡng) của sprite → hình chữ nhật theo units, gốc = pivot sprite.</summary>
    public static class OpaqueBounds
    {
        /// <summary>Alpha tối thiểu coi là "pixel đặc".</summary>
        public const byte SolidAlpha = 128;

        /// <param name="pixels">Toàn texture, hàng 0 ở dưới (như Texture2D.GetPixels32).</param>
        /// <param name="rect">Vùng cần xét (pixel), ví dụ rect của 1 frame.</param>
        /// <returns>false nếu không có pixel đặc; <paramref name="bounds"/> có xMax/yMax loại trừ.</returns>
        public static bool TryCompute(Color32[] pixels, int textureWidth, RectInt rect, byte alphaThreshold, out RectInt bounds)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            for (var y = rect.yMin; y < rect.yMax; y++)
            for (var x = rect.xMin; x < rect.xMax; x++)
            {
                if (pixels[y * textureWidth + x].a < alphaThreshold) continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            if (maxX < minX)
            {
                bounds = default;
                return false;
            }
            bounds = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
            return true;
        }

        /// <summary>Đổi vùng pixel đặc sang units, gốc = pivot (pivot tính bằng pixel từ góc dưới-trái của rect).</summary>
        public static Rect ToLocalUnits(RectInt solid, RectInt rect, Vector2 pivotPixels, float pixelsPerUnit) =>
            new Rect((solid.xMin - rect.xMin - pivotPixels.x) / pixelsPerUnit,
                (solid.yMin - rect.yMin - pivotPixels.y) / pixelsPerUnit,
                solid.width / pixelsPerUnit, solid.height / pixelsPerUnit);

        /// <summary>
        /// Hình chữ nhật pixel đặc của sprite theo units, gốc toạ độ = pivot sprite
        /// (pivot Bottom Center → y = 0 là đáy ô frame). Đọc PNG gốc nên không cần bật Read/Write.
        /// </summary>
        public static Rect ComputeLocalRect(Sprite sprite)
        {
            var path = AssetDatabase.GetAssetPath(sprite);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path)))
                    throw new InvalidOperationException($"Không đọc được PNG {path}");

                // Texture import có thể bị thu nhỏ (Max Size) → quy rect sprite về pixel PNG gốc.
                var scale = (float)tex.width / sprite.texture.width;
                var r = sprite.rect;
                var rect = new RectInt(Mathf.RoundToInt(r.x * scale), Mathf.RoundToInt(r.y * scale),
                    Mathf.RoundToInt(r.width * scale), Mathf.RoundToInt(r.height * scale));

                if (!TryCompute(tex.GetPixels32(), tex.width, rect, SolidAlpha, out var solid))
                    throw new InvalidOperationException($"Sprite {sprite.name} không có pixel đặc.");

                return ToLocalUnits(solid, rect, sprite.pivot * scale, sprite.pixelsPerUnit * scale);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
    }
}
