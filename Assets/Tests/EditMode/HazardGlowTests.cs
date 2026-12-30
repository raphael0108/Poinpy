using NUnit.Framework;
using Poinpy.Editor.Art;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    public class HazardGlowTests
    {
        private const float ShrinkInBuilder = 0.75f;

        private static Color32 Solid(byte r = 40, byte g = 160, byte b = 60) => new Color32(r, g, b, 255);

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
            var src = new[] { Solid() };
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

        [Test]
        public void GlowIsSeparateAsset_OriginalPngNotOverwritten()
        {
            var original = HazardGlowBuilder.GardenOriginal();
            var glow = HazardGlowBuilder.GardenGlow();
            Assert.IsNotNull(glow, "Chưa có bản viền – khôi phục Hazard_Garden_Glow.png từ Git.");

            var originalPath = AssetDatabase.GetAssetPath(original);
            var glowPath = AssetDatabase.GetAssetPath(glow);
            Assert.AreNotEqual(originalPath, glowPath);
            StringAssert.StartsWith(ArtPaths.ArtRoot, originalPath, "PNG gốc phải còn ở Assets/Art/Poinpy.");
            StringAssert.StartsWith(HazardGlowBuilder.Root, glowPath);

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

            var box = prefab.GetComponent<BoxCollider2D>();
            var expected = (Vector2)original.bounds.size * ShrinkInBuilder;
            Assert.AreEqual(expected.x, box.size.x, 1e-4f, $"{prefabName}: bề rộng collider");
            Assert.AreEqual(expected.y, box.size.y, 1e-4f, $"{prefabName}: chiều cao collider");
            Assert.AreEqual(original.bounds.size.y * 0.5f, box.offset.y, 1e-4f, $"{prefabName}: tâm collider");
            Assert.Less(box.size.x, glow.bounds.size.x, $"{prefabName}: collider không được tính từ sprite có viền");
            Assert.Less(box.size.y, glow.bounds.size.y);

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

        [TestCase("Hazard_Garden", "Garden")]
        [TestCase("Hazard_Ice", "Ice")]
        [TestCase("Hazard_Lava", "Lava")]
        [TestCase("MovingHazard_Garden", "Garden")]
        [TestCase("MovingHazard_Ice", "Ice")]
        [TestCase("MovingHazard_Lava", "Lava")]
        public void Hazard_ShowsTrapArt_CenteredOnCollider(string prefabName, string biome)
        {
            var art = HazardGlowBuilder.TrapArt(biome);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Gameplay/{prefabName}.prefab");
            Assert.IsNotNull(prefab, prefabName);

            var sr = prefab.GetComponentInChildren<SpriteRenderer>(true);
            var box = prefab.GetComponent<BoxCollider2D>();
            Assert.AreEqual(art, sr.sprite, $"{prefabName}: sai hình bẫy – chạy Poinpy/Build/Gameplay Prefabs.");
            Assert.AreEqual(Vector3.one, sr.transform.localScale, $"{prefabName}: hình bẫy bị co giãn");

            var center = (Vector2)sr.transform.localPosition + (Vector2)art.bounds.center;
            Assert.AreEqual(box.offset.x, center.x, 1e-3f, $"{prefabName}: tâm ngang lệch vùng va chạm");
            Assert.AreEqual(box.offset.y, center.y, 1e-3f, $"{prefabName}: tâm dọc lệch vùng va chạm");
            Assert.Less(box.size.x, art.bounds.size.x, $"{prefabName}: vùng va chạm rộng hơn hình");
            Assert.Less(box.size.y, art.bounds.size.y, $"{prefabName}: vùng va chạm cao hơn hình");
        }
    }
}
