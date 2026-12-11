using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Run
{
    /// <summary>
    /// Palette swap cho biome (Băng Tuyết): thang xám → gradient shadow→light. Hàm <see cref="Map"/> thuần để test;
    /// <see cref="Sprite"/>/<see cref="Tile"/> tạo bản recolor lúc chạy (cache theo biome) nên không cần shader/URP pass riêng.
    /// </summary>
    public static class TileRecolor
    {
        private static readonly Dictionary<string, Object> Cache = new Dictionary<string, Object>();

        public static bool IsActive(TileTheme t) => t != null && t.gradientMap;

        public static Color Map(Color c, TileTheme t)
        {
            var lum = Mathf.Clamp01(0.299f * c.r + 0.587f * c.g + 0.114f * c.b);
            lum = Mathf.Pow(lum, 0.8f); // đẩy sáng
            var o = Color.Lerp(t.gradientShadow, t.gradientLight, lum);
            o.a = c.a;
            return o;
        }

        public static Color[] MapPixels(Color[] src, TileTheme t)
        {
            var dst = new Color[src.Length];
            for (var i = 0; i < src.Length; i++) dst[i] = src[i].a <= 0f ? src[i] : Map(src[i], t);
            return dst;
        }

        public static TileBase Tile(TileBase src, TileTheme t, string key)
        {
            if (!IsActive(t) || !(src is Tile tile) || tile.sprite == null) return src;
            var k = $"T|{key}|{src.GetInstanceID()}";
            if (Cache.TryGetValue(k, out var cached) && cached != null) return (TileBase)cached;
            var copy = ScriptableObject.CreateInstance<Tile>();
            copy.name = src.name + "_" + key;
            copy.sprite = Sprite(tile.sprite, t, key);
            copy.colliderType = tile.colliderType;
            copy.color = tile.color;
            Cache[k] = copy;
            return copy;
        }

        public static Sprite Sprite(Sprite src, TileTheme t, string key)
        {
            if (!IsActive(t) || src == null) return src;
            return Build(src, $"S|{key}|{src.GetInstanceID()}", key, px => MapPixels(px, t));
        }

        /// <summary>Sprite trang trí đã lùi về nền (palette swap nếu có + giảm bão hoà/sáng, <see cref="DecorTone"/>), cache theo biome.</summary>
        public static Sprite DecorSprite(Sprite src, TileTheme t, string key)
        {
            if (src == null || DecorTone.IsIdentity(t)) return src;
            return Build(src, $"D|{key}|{src.GetInstanceID()}", key, px => DecorTone.MapPixels(px, t));
        }

        private static Sprite Build(Sprite src, string k, string key, System.Func<Color[], Color[]> map)
        {
            if (Cache.TryGetValue(k, out var cached) && cached != null) return (Sprite)cached;

            var r = src.textureRect;
            int x = (int)r.x, y = (int)r.y, w = (int)r.width, h = (int)r.height;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(map(ReadPixels(src.texture, x, y, w, h)));
            tex.Apply(false, false);
            var sprite = UnityEngine.Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(src.pivot.x / w, src.pivot.y / h),
                src.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = src.name + "_" + key;
            Cache[k] = sprite;
            return sprite;
        }

        private static Color[] ReadPixels(Texture2D tex, int x, int y, int w, int h)
        {
            if (tex.isReadable) return tex.GetPixels(x, y, w, h);
            // Texture không bật Read/Write: blit qua RenderTexture rồi đọc lại.
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            try
            {
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(x, y, w, h), 0, 0);
                copy.Apply();
                var px = copy.GetPixels();
                if (Application.isPlaying) Object.Destroy(copy);
                else Object.DestroyImmediate(copy);
                return px;
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
