using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Viền sáng quanh bẫy (thuần, test được). Texture đầu ra rộng/cao hơn gốc <c>2 × pad</c> pixel, hình gốc nằm nguyên vẹn ở giữa
    /// (lệch <c>pad</c>); pixel đặc của gốc (alpha ≥ <see cref="SolidAlpha"/>) không bị đụng tới. Vòng 1 (kề pixel đặc, 4 hướng) đặc hẳn,
    /// vòng 2 mờ một nửa để viền có độ toả nhẹ. Hàng 0 ở dưới (như Texture2D.GetPixels32).
    /// </summary>
    public static class HazardGlowPainter
    {
        public const byte SolidAlpha = 128;
        public const byte Ring2Alpha = 110;
        /// <summary>Số vòng viền → đệm tối thiểu cho mỗi cạnh.</summary>
        public const int Rings = 2;

        /// <summary>Vàng kem sáng: nổi trên cỏ xanh, trời xanh và thân bụi xanh/hồng.</summary>
        public static readonly Color32 GardenGlow = new Color32(255, 244, 150, 255);

        public static Color32[] Paint(Color32[] source, int width, int height, int pad, Color32 glow, out int outWidth, out int outHeight)
        {
            if (pad < Rings) pad = Rings;
            outWidth = width + 2 * pad;
            outHeight = height + 2 * pad;
            var px = new Color32[outWidth * outHeight];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                px[(y + pad) * outWidth + x + pad] = source[y * width + x];

            var ring1 = new bool[px.Length];
            for (var y = 0; y < outHeight; y++)
            for (var x = 0; x < outWidth; x++)
                if (!IsSolid(px, outWidth, x, y) && NearSolid(px, outWidth, outHeight, x, y))
                    ring1[y * outWidth + x] = true;

            var ring2 = new bool[px.Length];
            for (var y = 0; y < outHeight; y++)
            for (var x = 0; x < outWidth; x++)
            {
                var i = y * outWidth + x;
                if (IsSolid(px, outWidth, x, y) || ring1[i]) continue;
                if ((x > 0 && ring1[i - 1]) || (x < outWidth - 1 && ring1[i + 1]) || (y > 0 && ring1[i - outWidth]) || (y < outHeight - 1 && ring1[i + outWidth]))
                    ring2[i] = true;
            }

            for (var i = 0; i < px.Length; i++)
            {
                if (ring1[i]) px[i] = new Color32(glow.r, glow.g, glow.b, 255);
                else if (ring2[i]) px[i] = new Color32(glow.r, glow.g, glow.b, Ring2Alpha);
            }
            return px;
        }

        private static bool IsSolid(Color32[] px, int w, int x, int y) => px[y * w + x].a >= SolidAlpha;

        private static bool NearSolid(Color32[] px, int w, int h, int x, int y) =>
            (x > 0 && IsSolid(px, w, x - 1, y)) || (x < w - 1 && IsSolid(px, w, x + 1, y))
            || (y > 0 && IsSolid(px, w, x, y - 1)) || (y < h - 1 && IsSolid(px, w, x, y + 1));
    }
}
