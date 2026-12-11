using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Sprite hạt vẽ bằng code (trắng, nhuộm màu lúc phát) – không phụ thuộc art: ô vuông pixel, chấm mềm, vòng, sao 4 cánh.
    /// Mỗi sprite có kích thước thế giới 1 unit (nhân localScale để đổi cỡ).
    /// </summary>
    public static class VfxSprites
    {
        private static Sprite square;
        private static Sprite dot;
        private static Sprite ring;
        private static Sprite star;

        public static Sprite Square => square != null ? square : square = Build(2, FilterMode.Point, (x, y, n) => 1f);

        public static Sprite Dot => dot != null ? dot : dot = Build(16, FilterMode.Bilinear, (x, y, n) =>
        {
            var d = Dist(x, y, n);
            return Mathf.Clamp01((0.5f - d) * 6f);
        });

        public static Sprite Ring => ring != null ? ring : ring = Build(64, FilterMode.Bilinear, (x, y, n) =>
        {
            var d = Dist(x, y, n);
            var outer = Mathf.Clamp01((0.5f - d) * 40f);
            var inner = Mathf.Clamp01((d - 0.4f) * 40f);
            return outer * inner;
        });

        /// <summary>Sao lấp lánh 4 cánh (hai đường chéo mảnh giao nhau).</summary>
        public static Sprite Star => star != null ? star : star = Build(16, FilterMode.Point, (x, y, n) =>
        {
            var dx = Mathf.Abs(x - (n - 1) * 0.5f) / (n * 0.5f);
            var dy = Mathf.Abs(y - (n - 1) * 0.5f) / (n * 0.5f);
            return dx + dy < 1f && Mathf.Min(dx, dy) < 0.22f ? 1f : 0f;
        });

        private static float Dist(int x, int y, int n)
        {
            var dx = (x + 0.5f) / n - 0.5f;
            var dy = (y + 0.5f) / n - 0.5f;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private const int CloudWidth = 56;
        private const int CloudHeight = 20;
        private const float CloudPixelsPerUnit = 16f;

        // Mỗi vòng (tâm x, tâm y, bán kính) tính theo pixel của ảnh 56×20; đáy cắt phẳng ở CloudBaseRow.
        private static readonly float[][][] CloudShapes =
        {
            new[] { new[] { 13f, 8f, 6f }, new[] { 25f, 11f, 8f }, new[] { 38f, 9f, 7f }, new[] { 47f, 7f, 5f } },
            new[] { new[] { 10f, 7f, 5f }, new[] { 21f, 9f, 6f }, new[] { 33f, 12f, 8f }, new[] { 46f, 8f, 6f } },
        };
        private const int CloudBaseRow = 3;
        private static readonly Sprite[] pixelClouds = new Sprite[2];

        /// <summary>Số kiểu mây pixel-art (<see cref="PixelCloud"/>).</summary>
        public static int PixelCloudVariants => pixelClouds.Length;

        /// <summary>
        /// Mây pixel-art (Point filter, cạnh cứng không khử răng cưa, 2 tông: thân trắng + 2 hàng đáy xanh nhạt) – cùng "chất" với pixel-art của gói,
        /// gói không có sprite mây. Kích thước 56×20 px = 3.5×1.25 unit; độ mờ đặt bằng màu của SpriteRenderer.
        /// </summary>
        public static Sprite PixelCloud(int variant)
        {
            variant = Mathf.Abs(variant) % pixelClouds.Length;
            if (pixelClouds[variant] != null) return pixelClouds[variant];
            var tex = new Texture2D(CloudWidth, CloudHeight, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
                name = "PixelCloud" + variant,
            };
            var body = new Color32(255, 255, 255, 255);
            var shade = new Color32(205, 224, 245, 255);
            var clear = new Color32(255, 255, 255, 0);
            var shape = CloudShapes[variant];
            var pixels = new Color32[CloudWidth * CloudHeight];
            for (var y = 0; y < CloudHeight; y++)
            for (var x = 0; x < CloudWidth; x++)
            {
                var inside = false;
                if (y >= CloudBaseRow)
                    foreach (var c in shape)
                    {
                        var dx = x + 0.5f - c[0];
                        var dy = y + 0.5f - c[1];
                        if (dx * dx + dy * dy <= c[2] * c[2]) { inside = true; break; }
                    }
                pixels[y * CloudWidth + x] = !inside ? clear : y < CloudBaseRow + 2 ? shade : body;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, CloudWidth, CloudHeight), new Vector2(0.5f, 0.5f), CloudPixelsPerUnit);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return pixelClouds[variant] = sprite;
        }

        private static Sprite Build(int size, FilterMode filter, System.Func<int, int, int, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
                name = "VfxSprite",
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha(x, y, size));
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
