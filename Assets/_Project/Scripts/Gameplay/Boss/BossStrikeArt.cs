using System;
using UnityEngine;

namespace Poinpy.Gameplay
{
    public enum BossStrikeArtKind { Shockwave, Dive, Rain, Meteor, FireColumn }

    /// <summary>
    /// Hình pixel art của chiêu boss, vẽ bằng code (không thêm file ảnh). Mỗi sprite chỉ tạo MỘT lần rồi dùng lại.
    /// Hình nằm trong object con của vật sát thương nên scale/hộp va chạm của object cha không bị đụng tới.
    /// Cú lao và cột lửa là sprite lặp (tiled) nên pixel không bị kéo giãn.
    /// </summary>
    public static class BossStrikeArt
    {
        public const int PixelsPerUnit = 16;
        private const int Tile = 16;
        private const int WaveHeight = 19; // 19px ≈ 1.2u = cao dải sóng dậm

        private struct Palette
        {
            public Color32 Outline, Dark, Mid, Light, Core;
        }

        // Sóng dậm (Vua Slime, nền trời xanh + cỏ): hồng đậm/trắng viền tím tối, không dùng xanh lá hay xanh dương.
        private static readonly Palette Slime = new Palette
        {
            Outline = new Color32(51, 5, 51, 255), Dark = new Color32(153, 13, 89, 255), Mid = new Color32(255, 51, 140, 255),
            Light = new Color32(255, 153, 204, 255), Core = new Color32(255, 255, 255, 255),
        };

        private static readonly Palette Bat = new Palette
        {
            Outline = new Color32(31, 8, 64, 255), Dark = new Color32(89, 26, 166, 255), Mid = new Color32(166, 77, 255, 255),
            Light = new Color32(217, 166, 255, 255), Core = new Color32(255, 255, 255, 255),
        };

        // Golem (nền Dung Nham đỏ cam): lõi vàng trắng + viền tím đen, tránh cam thuần.
        private static readonly Palette Golem = new Palette
        {
            Outline = new Color32(38, 5, 38, 255), Dark = new Color32(115, 20, 20, 255), Mid = new Color32(255, 153, 26, 255),
            Light = new Color32(255, 230, 77, 255), Core = new Color32(255, 250, 191, 255),
        };

        private static readonly Sprite[] cache = new Sprite[Enum.GetValues(typeof(BossStrikeArtKind)).Length];

        public static bool IsTiled(BossStrikeArtKind kind) => kind == BossStrikeArtKind.Dive || kind == BossStrikeArtKind.FireColumn;

        /// <summary>Sprite dùng chung của một loại chiêu (tạo lần đầu, các lần sau lấy lại).</summary>
        public static Sprite Get(BossStrikeArtKind kind)
        {
            var sprite = cache[(int)kind];
            if (sprite == null)
            {
                sprite = Build(kind);
                cache[(int)kind] = sprite;
            }
            return sprite;
        }

        /// <summary>
        /// Gắn hình vào object con "Art" của <paramref name="parent"/> (đang có localScale = <paramref name="size"/>).
        /// Chỉ object con được xoay/lật; cha giữ nguyên. Trả về child.
        /// </summary>
        public static Transform Attach(Transform parent, BossStrikeArtKind kind, Vector2 size, int sortingOrder, float rotationZ = 0f, bool mirrorX = false)
        {
            var sprite = Get(kind);
            var go = new GameObject("Art");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            var sx = Mathf.Max(0.0001f, parent.localScale.x);
            var sy = Mathf.Max(0.0001f, parent.localScale.y);
            if (IsTiled(kind))
            {
                // Triệt tiêu scale của cha → mỗi ô lặp luôn đúng 1u × 1u; sr.size là kích thước thật (đơn vị thế giới).
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = size;
                go.transform.localScale = new Vector3(1f / sx, 1f / sy, 1f);
            }
            else
            {
                // Vừa khít hộp: scale thế giới = size / kích thước sprite.
                var unit = sprite.bounds.size;
                go.transform.localScale = new Vector3((mirrorX ? -1f : 1f) / unit.x, 1f / unit.y, 1f);
            }
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            return go.transform;
        }

        // ---------- vẽ ----------

        private static Sprite Build(BossStrikeArtKind kind)
        {
            switch (kind)
            {
                case BossStrikeArtKind.Shockwave: return Make(Tile, WaveHeight, Wave, true, Slime.Outline);
                case BossStrikeArtKind.Dive: return Make(Tile, Tile, Dive, false, default);
                case BossStrikeArtKind.Rain: return Make(Tile, Tile, Rain, true, Bat.Outline);
                case BossStrikeArtKind.Meteor: return Make(Tile, Tile, Meteor, true, Golem.Outline);
                default: return Make(Tile, Tile, Column, false, default);
            }
        }

        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        private static Sprite Make(int w, int h, Func<int, int, Color32> paint, bool autoOutline, Color32 outline)
        {
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++) px[y * w + x] = paint(x, y);

            if (autoOutline)
            {
                var src = (Color32[])px.Clone();
                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    if (src[y * w + x].a == 0) continue;
                    if (Empty(src, w, h, x - 1, y) || Empty(src, w, h, x + 1, y) || Empty(src, w, h, x, y - 1) || Empty(src, w, h, x, y + 1))
                        px[y * w + x] = outline;
                }
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "BossStrikeArt", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = "BossStrikeArt";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static bool Empty(Color32[] px, int w, int h, int x, int y) => x < 0 || y < 0 || x >= w || y >= h || px[y * w + x].a == 0;

        /// <summary>Đầu sóng quay sang +x (răng cưa), thân đặc, đuôi mờ dần dạng rải điểm.</summary>
        private static Color32 Wave(int x, int y)
        {
            var reach = 15 - Mathf.Abs(y % 8 - 4);
            if (x > reach || (x < 3 && (x + y) % 2 == 1)) return Clear;
            var d = reach - x;
            return d <= 1 ? Slime.Core : d <= 3 ? Slime.Light : d <= 6 ? Slime.Mid : Slime.Dark;
        }

        /// <summary>Ô lặp: vệt chữ V mũi chỉ xuống; đầu/cuối ô khớp nhau nên lặp ngang liền mạch.</summary>
        private static Color32 Dive(int x, int y)
        {
            var d = (int)Mathf.Abs(x - 7.5f);
            var k = y - (d + 2);
            if (k < 0) return Clear;
            switch (k)
            {
                case 0: case 4: return Bat.Outline;
                case 1: case 3: return Bat.Mid;
                case 2: return Bat.Core;
                default: return k <= 7 && (x + y) % 2 == 0 ? Bat.Dark : Clear;
            }
        }

        /// <summary>Giọt năng lượng rơi xuống: đầu tròn ở dưới, đuôi nhọn ở trên.</summary>
        private static Color32 Rain(int x, int y)
        {
            var dx = x - 7.5f;
            var dy = y - 5.5f;
            var dist = Mathf.Sqrt(dx * dx + dy * dy);
            var inHead = dist <= 5.5f;
            var inTail = y >= 6 && Mathf.Abs(dx) <= (15 - y) * 0.35f + 0.5f;
            if (!inHead && !inTail) return Clear;
            if (inHead) return dist <= 1.5f ? Bat.Core : dist <= 3f ? Bat.Light : dist <= 4.5f ? Bat.Mid : Bat.Dark;
            return y < 11 ? Bat.Mid : Bat.Dark;
        }

        /// <summary>Thiên thạch mũi chỉ xuống (xoay bằng object con): đầu tròn sáng, đuôi lửa thon dần phía trên.</summary>
        private static Color32 Meteor(int x, int y)
        {
            var dx = x - 7.5f;
            var dy = y - 5f;
            var dist = Mathf.Sqrt(dx * dx + dy * dy);
            if (dist <= 5f) return dist <= 2.2f ? Golem.Core : Golem.Light;
            if (y < 6) return Clear;
            var halfWidth = 4.5f - (y - 6) * 0.45f;
            if (Mathf.Abs(dx) > halfWidth || (y > 10 && (x + y) % 3 == 0)) return Clear;
            return y < 9 ? Golem.Light : Golem.Mid;
        }

        /// <summary>Ô lặp: lưỡi lửa lượn sóng theo y (chu kỳ 16 → lặp dọc liền mạch), nền giữa các lưỡi tối để nổi trên Dung Nham.</summary>
        private static Color32 Column(int x, int y)
        {
            var halfWidth = 5f + Mathf.Sin(y * Mathf.PI * 2f / Tile) * 1.5f;
            var dx = Mathf.Abs(x - 7.5f);
            if (dx <= halfWidth * 0.35f) return Golem.Core;
            if (dx <= halfWidth * 0.65f) return Golem.Light;
            if (dx <= halfWidth) return Golem.Mid;
            return dx <= halfWidth + 1f ? Golem.Dark : Golem.Outline;
        }
    }
}
