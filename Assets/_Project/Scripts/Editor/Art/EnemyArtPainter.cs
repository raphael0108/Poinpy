using UnityEngine;

namespace Poinpy.Editor.Art
{
    public static class EnemyArtPainter
    {
        public const byte SolidAlpha = 128;

        public static readonly Color32[] IceBirdStops =
        {
            new Color32(24, 48, 118, 255), new Color32(98, 162, 230, 255), new Color32(246, 252, 255, 255),
        };

        public static readonly Color32[] DangerPetalStops =
        {
            new Color32(36, 4, 40, 255), new Color32(128, 14, 70, 255), new Color32(214, 38, 80, 255),
        };

        public static readonly Color32 DefaultOutline = new Color32(28, 20, 44, 255);
        public static readonly Color32 IceBirdOutline = new Color32(14, 34, 92, 255);
        public static readonly Color32 DangerFlowerOutline = new Color32(30, 4, 26, 255);

        public static float Luminance(Color32 c) => (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;

        public static Color32 Ramp(Color32[] stops, float t)
        {
            t = Mathf.Clamp01(t) * (stops.Length - 1);
            var i = Mathf.Min((int)t, stops.Length - 2);
            return Color32.Lerp(stops[i], stops[i + 1], t - i);
        }

        public static void GradientMap(Color32[] px, int textureWidth, RectInt frame, Color32[] stops)
        {
            ForEach(px, textureWidth, frame, (index, c) =>
            {
                var mapped = Ramp(stops, Luminance(c));
                px[index] = new Color32(mapped.r, mapped.g, mapped.b, c.a);
            });
        }

        public static void DangerFlower(Color32[] px, int textureWidth, RectInt frame)
        {
            ForEach(px, textureWidth, frame, (index, c) =>
            {
                Color.RGBToHSV(c, out var h, out var s, out var v);
                Color32 result;
                if (h >= 0.06f && h <= 0.2f && s > 0.35f) result = c;
                else if (h > 0.2f && h < 0.5f && s > 0.2f)
                    result = (Color32)Color.HSVToRGB(h, s * 0.9f, v * 0.6f);
                else result = Ramp(DangerPetalStops, Luminance(c));
                px[index] = new Color32(result.r, result.g, result.b, c.a);
            });
        }

        public static int Outline(Color32[] px, int textureWidth, RectInt frame, Color32 colour)
        {
            var added = 0;
            var width = frame.width;
            var height = frame.height;
            var solid = new bool[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                solid[y * width + x] = px[(frame.yMin + y) * textureWidth + frame.xMin + x].a >= SolidAlpha;

            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                if (solid[y * width + x]) continue;
                var near = (x > 0 && solid[y * width + x - 1]) || (x < width - 1 && solid[y * width + x + 1])
                           || (y > 0 && solid[(y - 1) * width + x]) || (y < height - 1 && solid[(y + 1) * width + x]);
                if (!near) continue;
                px[(frame.yMin + y) * textureWidth + frame.xMin + x] = new Color32(colour.r, colour.g, colour.b, 255);
                added++;
            }
            return added;
        }

        private static void ForEach(Color32[] px, int textureWidth, RectInt frame, System.Action<int, Color32> action)
        {
            for (var y = frame.yMin; y < frame.yMax; y++)
            for (var x = frame.xMin; x < frame.xMax; x++)
            {
                var index = y * textureWidth + x;
                if (px[index].a == 0) continue;
                action(index, px[index]);
            }
        }
    }
}
