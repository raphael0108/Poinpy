using UnityEngine;

namespace Poinpy.Run
{
    public static class ColorDominance
    {
        public const byte SolidAlpha = 128;
        public const float OutlineValue = 0.25f;
        public const float HueTolerance = 0.08f;
        public const float SaturationTolerance = 0.2f;
        public const float ValueTolerance = 0.2f;
        public const float GreyBelow = 0.1f;

        public static Color Dominant(Color32[] pixels)
        {
            double r = 0, g = 0, b = 0;
            var n = 0;
            foreach (var p in pixels)
            {
                if (p.a < SolidAlpha) continue;
                Color.RGBToHSV(p, out _, out _, out var v);
                if (v < OutlineValue) continue;
                r += p.r; g += p.g; b += p.b;
                n++;
            }
            if (n == 0) return new Color(0f, 0f, 0f, 0f);
            return new Color((float)(r / n / 255.0), (float)(g / n / 255.0), (float)(b / n / 255.0), 1f);
        }

        public static void Distance(Color a, Color b, out float hue, out float saturation, out float value)
        {
            Color.RGBToHSV(a, out var ha, out var sa, out var va);
            Color.RGBToHSV(b, out var hb, out var sb, out var vb);
            var dh = Mathf.Abs(ha - hb);
            hue = Mathf.Min(dh, 1f - dh);
            if (sa < GreyBelow && sb < GreyBelow) hue = 0f;
            else if (sa < GreyBelow || sb < GreyBelow) hue = 0.5f;
            saturation = Mathf.Abs(sa - sb);
            value = Mathf.Abs(va - vb);
        }

        public static bool TooSimilar(Color a, Color b)
        {
            Distance(a, b, out var h, out var s, out var v);
            return h <= HueTolerance && s <= SaturationTolerance && v <= ValueTolerance;
        }
    }
}
