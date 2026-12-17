using NUnit.Framework;
using Poinpy.Editor.Art;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>
    /// Viền sáng bụi gai Khu Vườn (cách a): PNG gốc không bị ghi đè, hình có viền là bản dẫn xuất,
    /// còn hộp va chạm của Hazard_Garden / MovingHazard_Garden vẫn tính từ sprite GỐC.
    /// </summary>
    public class HazardGlowTests
    {
        private const float ShrinkInBuilder = 0.75f; // = GameplayPrefabBuilder.HazardTriggerShrink

        private static Color32 Solid(byte r = 40, byte g = 160, byte b = 60) => new Color32(r, g, b, 255);

        // ---------- vẽ (thuần) ----------

        [Test]
        public void Paint_PadsCanvas_AndKeepsOriginalPixelsIntact()
        {
            const int W = 4, H = 3, Pad = 3;
            var src = new Color32[W * H];
            for (var i = 0; i < src.Length; i++) src[i] = Solid((byte)(10 + i), 100, 50);

            var px = HazardGlowPainter.Paint(src, W, H, Pad, HazardGlowPainter.GardenGlow, out var w, out var h);

            Assert.AreEqual(W + 2 * Pad, w);
            Assert.AreEqual(H + 2 * Pad, h);
            for (var y = 0; y < H; y++)
            for (var x = 0; x < W; x++)
                Assert.AreEqual(src[y * W + x], px[(y + Pad) * w + x + Pad], $"pixel gốc ({x},{y}) bị đổi");
        }

        [Test]
        public void Paint_RingOneIsOpaqueGlow_RingTwoIsSoft_RestStaysClear()
        {
            const int Pad = 3;
            var src = new[] { Solid() }; // 1 pixel đặc
            var glow = HazardGlowPainter.GardenGlow;

            var px = HazardGlowPainter.Paint(src, 1, 1, Pad, glow, out var w, out var h);
            Color32 At(int dx, int dy) => px[(Pad + dy) * w + Pad + dx];

            foreach (var d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                Assert.AreEqual(new Color32(glow.r, glow.g, glow.b, 255), At(d.x, d.y), $"vòng 1 {d}");
            Assert.AreEqual(HazardGlowPainter.Ring2Alpha, At(2, 0).a, "vòng 2 phải mờ");
            Assert.AreEqual(HazardGlowPainter.Ring2Alpha, At(0, -2).a, "vòng 2 phải mờ");
            Assert.AreEqual(0, At(3, 0).a, "ngoài vòng 2 phải trong suốt");
            Assert.AreEqual(0, px[0].a, "góc canvas phải trong suốt");
            Assert.AreEqual(Solid(), At(0, 0));
            Assert.AreEqual(h, w);
        }

        [Test]
        public void Paint_NeverPaintsOverSolidPixels()
        {
            // Hình chữ L: ô trũng bên trong có pixel đặc ở hai phía → không được đè lên pixel đặc nào.
            const int W = 5, H = 5, Pad = 3;
            var src = new Color32[W * H];
            for (var y = 0; y < H; y++)
            for (var x = 0; x < W; x++)
                if (x == 0 || y == 0) src[y * W + x] = Solid();

            var px = HazardGlowPainter.Paint(src, W, H, Pad, HazardGlowPainter.GardenGlow, out var w, out _);

            for (var y = 0; y < H; y++)
            for (var x = 0; x < W; x++)
                if (src[y * W + x].a == 255) Assert.AreEqual(Solid(), px[(y + Pad) * w + x + Pad], $"({x},{y})");
        }

        // ---------- PNG gốc không bị ghi đè ----------

        [Test]
        public void GlowIsSeparateAsset_OriginalPngNotOverwritten()
        {
            var original = HazardGlowBuilder.GardenOriginal();
            var glow = HazardGlowBuilder.GardenGlow();
            Assert.IsNotNull(glow, "Chưa có bản viền – chạy Poinpy/Art/Build Hazard Glow.");

            var originalPath = AssetDatabase.GetAssetPath(original);
            var glowPath = AssetDatabase.GetAssetPath(glow);
            Assert.AreNotEqual(originalPath, glowPath);
            StringAssert.StartsWith(ArtPaths.ArtRoot, originalPath, "PNG gốc phải còn ở Assets/Art/Poinpy.");
            StringAssert.StartsWith(HazardGlowBuilder.Root, glowPath);

            // PNG gốc vẫn là kích thước gốc (không bị đệm) và không chứa màu viền ở mép.
            Assert.AreEqual(glow.texture.width, original.texture.width + 2 * HazardGlowBuilder.Pad);
            Assert.AreEqual(glow.texture.height, original.texture.height + 2 * HazardGlowBuilder.Pad);
            var png = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(png.LoadImage(System.IO.File.ReadAllBytes(originalPath)));
                Assert.AreEqual(original.texture.width, png.width);
                var edge = HazardGlowPainter.GardenGlow;
                foreach (var p in png.GetPixels32())
                    Assert.IsFalse(p.a == 255 && p.r == edge.r && p.g == edge.g && p.b == edge.b, "PNG gốc đã bị tô viền sáng.");
            }
            finally
            {
                Object.DestroyImmediate(png);
            }
        }

        [Test]
        public void GlowSprite_KeepsOriginalContentInPlace()
        {
            var original = HazardGlowBuilder.GardenOriginal();
            var glow = HazardGlowBuilder.GardenGlow();
            Assert.IsNotNull(glow);
            Assert.AreEqual(original.pixelsPerUnit, glow.pixelsPerUnit, 1e-4f);
            Assert.AreEqual(original.pivot.x + HazardGlowBuilder.Pad, glow.pivot.x, 1e-3f);
            Assert.AreEqual(original.pivot.y + HazardGlowBuilder.Pad, glow.pivot.y, 1e-3f);
        }

        // ---------- prefab ----------

        [TestCase("Hazard_Garden")]
        [TestCase("MovingHazard_Garden")]
        public void GardenHazard_ShowsGlow_ButColliderComesFromOriginalSprite(string prefabName)
        {
            var original = HazardGlowBuilder.GardenOriginal();
            var glow = HazardGlowBuilder.GardenGlow();
            Assert.IsNotNull(glow);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Gameplay/{prefabName}.prefab");
            Assert.IsNotNull(prefab, prefabName);

            var sr = prefab.GetComponentInChildren<SpriteRenderer>(true);
            Assert.AreEqual(glow, sr.sprite, $"{prefabName}: hình hiển thị phải là bản có viền – chạy Poinpy/Build/Gameplay Prefabs.");

            // Hộp va chạm: đúng bằng bản gốc, KHÔNG phình theo viền.
            var box = prefab.GetComponent<BoxCollider2D>();
            var expected = (Vector2)original.bounds.size * ShrinkInBuilder;
            Assert.AreEqual(expected.x, box.size.x, 1e-4f, $"{prefabName}: bề rộng collider");
            Assert.AreEqual(expected.y, box.size.y, 1e-4f, $"{prefabName}: chiều cao collider");
            Assert.AreEqual(original.bounds.size.y * 0.5f, box.offset.y, 1e-4f, $"{prefabName}: tâm collider");
            Assert.Less(box.size.x, glow.bounds.size.x, $"{prefabName}: collider không được tính từ sprite có viền");
            Assert.Less(box.size.y, glow.bounds.size.y);

            // Hình gốc vẫn nằm đúng chỗ cũ: chân bụi gai ở y = 0, tâm ngang ở x = 0; viền chỉ nhô ra Pad pixel mỗi phía.
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var b = instance.GetComponentInChildren<SpriteRenderer>(true).bounds;
                var pad = HazardGlowBuilder.Pad / original.pixelsPerUnit;
                Assert.AreEqual(-pad, b.min.y, 1e-3f, $"{prefabName}: chân bụi gai bị lệch");
                Assert.AreEqual(original.bounds.size.y + pad, b.max.y, 1e-3f, $"{prefabName}: đỉnh bị lệch");
                Assert.AreEqual(0f, b.center.x, 1e-3f, $"{prefabName}: tâm ngang bị lệch");
                Assert.AreEqual(original.bounds.size.x + 2f * pad, b.size.x, 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
