using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Vẽ lại sprite quái (thuần, test được): palette swap theo thang sáng (Bird Băng Tuyết), đổi màu "nguy hiểm" cho Flower,
    /// và viền tối 1px quanh mọi quái. Mọi hàm làm việc trên TỪNG frame (hình chữ nhật trong texture, hàng 0 ở dưới) và sửa tại chỗ.
    /// </summary>
    public static class EnemyArtPainter
    {
        public const byte SolidAlpha = 128;

        /// <summary>Bird ở Băng Tuyết: tối → navy, giữa → xanh băng, sáng → trắng xanh (thay vàng ấm).</summary>
        public static readonly Color32[] IceBirdStops =
        {
            new Color32(24, 48, 118, 255), new Color32(98, 162, 230, 255), new Color32(246, 252, 255, 255),
        };

        /// <summary>Cánh hoa Flower quái: tím đen → đỏ thẫm → đỏ tươi (khác hẳn hoa trang trí hồng/tím nhạt).</summary>
        public static readonly Color32[] DangerPetalStops =
        {
            new Color32(36, 4, 40, 255), new Color32(128, 14, 70, 255), new Color32(214, 38, 80, 255),
        };

        public static readonly Color32 DefaultOutline = new Color32(28, 20, 44, 255);
        public static readonly Color32 IceBirdOutline = new Color32(14, 34, 92, 255);
        public static readonly Color32 DangerFlowerOutline = new Color32(30, 4, 26, 255);

        public static float Luminance(Color32 c) => (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;

        /// <summary>Màu trên thang <paramref name="stops"/> (đều nhau theo độ sáng 0..1).</summary>
        public static Color32 Ramp(Color32[] stops, float t)
        {
            t = Mathf.Clamp01(t) * (stops.Length - 1);
            var i = Mathf.Min((int)t, stops.Length - 2);
            return Color32.Lerp(stops[i], stops[i + 1], t - i);
        }

        /// <summary>Thay màu mọi pixel nhìn thấy theo độ sáng của nó (giữ alpha).</summary>
        public static void GradientMap(Color32[] px, int textureWidth, RectInt frame, Color32[] stops)
        {
            ForEach(px, textureWidth, frame, (index, c) =>
            {
                var mapped = Ramp(stops, Luminance(c));
                px[index] = new Color32(mapped.r, mapped.g, mapped.b, c.a);
            });
        }

        /// <summary>
        /// Flower quái: nhụy (vàng/cam bão hoà) giữ nguyên làm điểm nhấn, lá (xanh) tối đi, còn lại (cánh hồng/trắng/tím) → thang đỏ thẫm.
        /// </summary>
        public static void DangerFlower(Color32[] px, int textureWidth, RectInt frame)
        {
            ForEach(px, textureWidth, frame, (index, c) =>
            {
                Color.RGBToHSV(c, out var h, out var s, out var v);
                Color32 result;
                if (h >= 0.06f && h <= 0.2f && s > 0.35f) result = c;                       // nhụy vàng/cam
                else if (h > 0.2f && h < 0.5f && s > 0.2f)                                  // lá xanh → tối
                    result = (Color32)Color.HSVToRGB(h, s * 0.9f, v * 0.6f);
                else result = Ramp(DangerPetalStops, Luminance(c));
                px[index] = new Color32(result.r, result.g, result.b, c.a);
            });
        }

        /// <summary>
        /// Viền 1px (4 hướng) quanh các pixel đặc: pixel trong suốt/mờ (alpha &lt; <see cref="SolidAlpha"/>) kề một pixel đặc → màu viền, đặc hẳn.
        /// Không vượt ra ngoài frame (không tràn sang frame bên cạnh). Trả số pixel viền thêm.
        /// </summary>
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
