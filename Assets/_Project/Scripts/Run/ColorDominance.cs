using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Quy tắc nhận diện quái: trang trí KHÔNG được có màu chủ đạo trùng với quái cùng biome.
    /// Màu chủ đạo = trung bình RGB các pixel đặc (alpha ≥ 128), bỏ pixel quá tối (viền) – so sánh theo HSV:
    /// "trùng" khi cả sắc (hue), độ bão hoà và độ sáng đều gần nhau. Chỉ cần một trục đủ xa là đủ phân biệt.
    /// </summary>
    public static class ColorDominance
    {
        public const byte SolidAlpha = 128;
        /// <summary>Pixel có độ sáng (V) dưới mức này coi là viền/bóng đổ, không tính vào màu chủ đạo.</summary>
        public const float OutlineValue = 0.25f;
        public const float HueTolerance = 0.08f;        // 0..1 vòng sắc ≈ 29°
        public const float SaturationTolerance = 0.2f;
        public const float ValueTolerance = 0.2f;
        /// <summary>Dưới mức bão hoà này màu coi là xám/trắng: bỏ qua sắc khi so.</summary>
        public const float GreyBelow = 0.1f;

        /// <summary>Màu chủ đạo của các pixel; (0,0,0,0) nếu không có pixel đặc.</summary>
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

        /// <summary>Khoảng cách từng trục (hue vòng 0..0.5, saturation, value) giữa hai màu chủ đạo.</summary>
        public static void Distance(Color a, Color b, out float hue, out float saturation, out float value)
        {
            Color.RGBToHSV(a, out var ha, out var sa, out var va);
            Color.RGBToHSV(b, out var hb, out var sb, out var vb);
            var dh = Mathf.Abs(ha - hb);
            hue = Mathf.Min(dh, 1f - dh);
            if (sa < GreyBelow && sb < GreyBelow) hue = 0f;      // cả hai xám: sắc không có nghĩa
            else if (sa < GreyBelow || sb < GreyBelow) hue = 0.5f; // một xám một có màu: coi như khác sắc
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
