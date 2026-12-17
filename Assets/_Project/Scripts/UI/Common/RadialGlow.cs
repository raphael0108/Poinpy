using UnityEngine;

namespace Poinpy.UI
{
    public static class RadialGlow
    {
        public const int TextureSize = 128;

        private static Sprite sprite;

        public static float AlphaAt(float r)
        {
            if (r <= 0f) return 1f;
            if (r >= 1f) return 0f;
            var k = 1f - r;
            return k * k * (3f - 2f * k);
        }

        public static Sprite Sprite
        {
            get
            {
                if (sprite != null) return sprite;
                var tex = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
                {
                    name = "RadialGlow",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                var pixels = new Color32[TextureSize * TextureSize];
                var half = (TextureSize - 1) * 0.5f;
                for (var y = 0; y < TextureSize; y++)
                for (var x = 0; x < TextureSize; x++)
                {
                    var dx = (x - half) / half;
                    var dy = (y - half) / half;
                    var a = AlphaAt(Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
                tex.SetPixels32(pixels);
                tex.Apply(false, false);
                sprite = Sprite.Create(tex, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), 100f);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                return sprite;
            }
        }
    }
}
