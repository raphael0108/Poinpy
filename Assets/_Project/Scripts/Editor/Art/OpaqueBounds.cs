using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    public static class OpaqueBounds
    {
        public const byte SolidAlpha = 128;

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

        public static Rect ToLocalUnits(RectInt solid, RectInt rect, Vector2 pivotPixels, float pixelsPerUnit) =>
            new Rect((solid.xMin - rect.xMin - pivotPixels.x) / pixelsPerUnit,
                (solid.yMin - rect.yMin - pivotPixels.y) / pixelsPerUnit,
                solid.width / pixelsPerUnit, solid.height / pixelsPerUnit);

        public static Rect ComputeLocalRect(Sprite sprite)
        {
            var path = AssetDatabase.GetAssetPath(sprite);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path)))
                    throw new InvalidOperationException($"Không đọc được PNG {path}");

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
