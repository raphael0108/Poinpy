using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Quy tắc "trang trí lùi về nền": hoa/cây của lớp parallax bị giảm bão hoà + tối nhẹ để quái (màu đậm, có viền) luôn nổi hơn.
    /// Thuần (test được): <see cref="MapPixels"/> = palette swap của biome (nếu bật) rồi giảm bão hoà/độ sáng theo <see cref="TileTheme"/>.
    /// </summary>
    public static class DecorTone
    {
        /// <summary>true khi không đổi gì (không gradient, bão hoà ≥ 1, sáng ≥ 1).</summary>
        public static bool IsIdentity(TileTheme t) =>
            t == null || (!t.gradientMap && t.decorSaturation >= 1f && t.decorBrightness >= 1f);

        public static Color Map(Color c, float saturation, float brightness)
        {
            var grey = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            return new Color(Mathf.Lerp(grey, c.r, saturation) * brightness, Mathf.Lerp(grey, c.g, saturation) * brightness,
                Mathf.Lerp(grey, c.b, saturation) * brightness, c.a);
        }

        public static Color[] MapPixels(Color[] src, TileTheme t)
        {
            var dst = new Color[src.Length];
            for (var i = 0; i < src.Length; i++)
            {
                var c = src[i];
                if (c.a <= 0f) { dst[i] = c; continue; }
                if (TileRecolor.IsActive(t)) c = TileRecolor.Map(c, t);
                dst[i] = Map(c, t.decorSaturation, t.decorBrightness);
            }
            return dst;
        }
    }
}
