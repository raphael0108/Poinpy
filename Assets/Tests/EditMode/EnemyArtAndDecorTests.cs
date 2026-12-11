using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Poinpy.Editor.Art;
using Poinpy.Editor.Build;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>
    /// Quái dễ nhận diện hơn trang trí. Painter (viền 1px / tô lại Bird băng + Flower đỏ thẫm), bản variant trên đĩa
    /// (giữ bản gốc, hitbox y nguyên), prefab dùng variant + luôn có animation, trang trí lùi về nền (giảm bão hoà + tối) và QUY TẮC: trang trí không
    /// dùng chung sprite / màu chủ đạo với bất kỳ quái nào cùng biome.
    /// </summary>
    public class EnemyArtAndDecorTests
    {
        private const int W = 16;
        private const int H = 16;
        private static readonly RectInt Frame = new RectInt(0, 0, W, H);

        private static Color32[] Blank() => new Color32[W * H];

        private static void Fill(Color32[] px, int x0, int y0, int w, int h, Color32 color)
        {
            for (var y = y0; y < y0 + h; y++)
            for (var x = x0; x < x0 + w; x++) px[y * W + x] = color;
        }

        private static Color32[] Load(string path, out int width, out int height)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(path)), path);
                width = tex.width;
                height = tex.height;
                return tex.GetPixels32();
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }

        private static float Hue(Color c)
        {
            Color.RGBToHSV(c, out var h, out _, out _);
            return h;
        }

        // ---------- EnemyArtPainter ----------

        [Test]
        public void Outline_AddsOnePixelFourWayRing_AroundSolidPixels_AndNothingElse()
        {
            var px = Blank();
            Fill(px, 5, 5, 3, 3, new Color32(200, 180, 40, 255));
            var ring = new Color32(10, 20, 80, 255);
            var added = EnemyArtPainter.Outline(px, W, Frame, ring);
            Assert.AreEqual(12, added, "3×3 → 4 cạnh × 3 pixel (4 góc chéo không có viền).");
            Assert.AreEqual(ring, px[5 * W + 4], "Viền trái.");
            Assert.AreEqual(ring, px[4 * W + 6], "Viền dưới.");
            Assert.AreEqual(0, px[4 * W + 4].a, "Góc chéo không tô (viền 4 hướng).");
            Assert.AreEqual(0, px[5 * W + 3].a, "Chỉ dày 1px.");
            Assert.AreEqual(new Color32(200, 180, 40, 255), px[6 * W + 6], "Thân giữ nguyên.");
        }

        [Test]
        public void Outline_StaysInsideItsFrame_NeverBleedsIntoTheNextCell()
        {
            const int Wide = 32; // hai frame 16×16 cạnh nhau
            var px = new Color32[Wide * H];
            for (var y = 4; y < 8; y++)
            for (var x = 12; x < 16; x++) px[y * Wide + x] = new Color32(255, 0, 0, 255); // chạm mép phải frame 0
            EnemyArtPainter.Outline(px, Wide, new RectInt(0, 0, 16, 16), new Color32(0, 0, 0, 255));
            for (var y = 0; y < H; y++) Assert.AreEqual(0, px[y * Wide + 16].a, $"Frame 1 không được dính viền (hàng {y}).");
            Assert.AreEqual(255, px[5 * Wide + 11].a, "Mép trái thân có viền.");
        }

        [Test]
        public void Outline_ReplacesSemiTransparentEdgePixels_ButKeepsSolidOnes()
        {
            var px = Blank();
            Fill(px, 5, 5, 3, 3, new Color32(200, 40, 40, 255));
            px[5 * W + 4] = new Color32(200, 40, 40, 60); // viền mờ kề thân
            EnemyArtPainter.Outline(px, W, Frame, new Color32(0, 0, 0, 255));
            Assert.AreEqual(255, px[5 * W + 4].a, "Pixel mờ kề thân → viền đặc.");
            Assert.AreEqual(0, px[5 * W + 4].r);
        }

        [Test]
        public void GradientMap_MapsDarkToFirstStop_LightToLast_KeepsAlpha()
        {
            var px = Blank();
            px[0] = new Color32(0, 0, 0, 255);
            px[1] = new Color32(255, 255, 255, 200);
            EnemyArtPainter.GradientMap(px, W, Frame, EnemyArtPainter.IceBirdStops);
            Assert.AreEqual(EnemyArtPainter.IceBirdStops[0].r, px[0].r);
            Assert.AreEqual(EnemyArtPainter.IceBirdStops[2].b, px[1].b);
            Assert.AreEqual(200, px[1].a, "Alpha giữ nguyên.");
            Assert.AreEqual(0, px[2].a, "Pixel trong suốt không bị tô.");
        }

        [Test]
        public void DangerFlower_PetalsGoCrimson_CentreStays_LeavesDarken()
        {
            var px = Blank();
            px[0] = new Color32(250, 170, 220, 255); // cánh hồng nhạt
            px[1] = new Color32(255, 214, 40, 255);  // nhụy vàng
            px[2] = new Color32(70, 190, 90, 255);   // lá xanh
            EnemyArtPainter.DangerFlower(px, W, Frame);

            Color.RGBToHSV(px[0], out var h, out var s, out var v);
            Assert.IsTrue(h > 0.88f || h < 0.03f, $"Cánh phải đỏ thẫm/tím hồng, hue {h:0.00}.");
            Assert.Greater(s, 0.6f, "Đậm, bão hoà cao – khác hoa trang trí nhạt.");
            Assert.Less(v, 0.9f);
            Assert.AreEqual(new Color32(255, 214, 40, 255), px[1], "Nhụy vàng giữ làm điểm nhấn.");
            Assert.Less(Luma(px[2]), Luma(new Color32(70, 190, 90, 255)), "Lá tối đi.");
        }

        private static float Luma(Color32 c) => EnemyArtPainter.Luminance(c);

        // ---------- Bản variant trên đĩa ----------

        [Test]
        public void Variants_ExistForEveryEnemyStrip_SameSizeAsOriginal_OriginalsStillThere()
        {
            foreach (var spec in EnemyVariantBuilder.Specs)
            {
                var strips = EnemyVariantBuilder.OriginalStrips(spec.Name);
                Assert.AreEqual(5, strips.Count, $"{spec.Name}: Idle/Move/Attack/Hurt/Die.");
                foreach (var original in strips)
                {
                    Assert.IsTrue(File.Exists(original.AssetPath), $"Mất bản gốc {original.AssetPath}.");
                    var variant = EnemyVariantBuilder.VariantPathOf(original.AssetPath);
                    Assert.IsTrue(File.Exists(variant), $"Thiếu variant {variant} – chạy Poinpy/Art/Build Enemy Variants.");
                    Assert.IsTrue(File.Exists(variant + ".meta"), $"Thiếu .meta của {variant}.");
                    Load(original.AssetPath, out var ow, out var oh);
                    Load(variant, out var vw, out var vh);
                    Assert.AreEqual((ow, oh), (vw, vh), $"{variant}: kích thước phải bằng bản gốc.");
                }
            }
        }

        [Test]
        public void Variants_EveryFrame_HasOneDarkOutlinePixelAroundTheOriginalBody_AndOriginalBodyIsKept()
        {
            foreach (var spec in EnemyVariantBuilder.Specs)
            foreach (var original in EnemyVariantBuilder.OriginalStrips(spec.Name))
            {
                var before = Load(original.AssetPath, out var w, out var h);
                var after = Load(EnemyVariantBuilder.VariantPathOf(original.AssetPath), out _, out _);
                foreach (var frame in BossEdgeCleaner.FrameRects(original.AssetPath, w, h))
                {
                    var hadSolid = OpaqueBounds.TryCompute(before, w, frame, OpaqueBounds.SolidAlpha, out var bodyBefore);
                    var hasSolid = OpaqueBounds.TryCompute(after, w, frame, OpaqueBounds.SolidAlpha, out var bodyAfter);
                    Assert.AreEqual(hadSolid, hasSolid, original.AssetPath);
                    if (!hadSolid) continue;

                    // Thân gốc: pixel đặc vẫn đặc (alpha giữ), và nếu không tô lại màu thì giống hệt.
                    var outline = 0;
                    for (var y = frame.yMin; y < frame.yMax; y++)
                    for (var x = frame.xMin; x < frame.xMax; x++)
                    {
                        var b = before[y * w + x];
                        var a = after[y * w + x];
                        if (b.a >= OpaqueBounds.SolidAlpha)
                        {
                            Assert.AreEqual(b.a, a.a, $"{spec.Name} {original.FileName} ({x},{y}): alpha thân đổi.");
                            if (spec.Recolor == EnemyVariantBuilder.Recolor.None)
                                Assert.AreEqual(b, a, $"{spec.Name} ({x},{y}): quái không tô lại màu thì thân phải y nguyên.");
                        }
                        else if (a.a == 255 && a.r == spec.Outline.r && a.g == spec.Outline.g && a.b == spec.Outline.b) outline++;
                    }
                    Assert.Greater(outline, 0, $"{spec.Name} {original.FileName}: không có viền.");

                    // Vùng đặc chỉ nở thêm tối đa 1px mỗi phía (viền 1px) và không bao giờ co.
                    Assert.LessOrEqual(bodyAfter.xMin, bodyBefore.xMin);
                    Assert.GreaterOrEqual(bodyAfter.xMin, System.Math.Max(frame.xMin, bodyBefore.xMin - 1));
                    Assert.LessOrEqual(bodyAfter.xMax, System.Math.Min(frame.xMax, bodyBefore.xMax + 1));
                    Assert.GreaterOrEqual(bodyAfter.xMax, bodyBefore.xMax);
                    Assert.LessOrEqual(bodyAfter.yMin, bodyBefore.yMin);
                    Assert.GreaterOrEqual(bodyAfter.yMin, System.Math.Max(frame.yMin, bodyBefore.yMin - 1));
                    Assert.LessOrEqual(bodyAfter.yMax, System.Math.Min(frame.yMax, bodyBefore.yMax + 1));
                    Assert.GreaterOrEqual(bodyAfter.yMax, bodyBefore.yMax);
                }
            }
        }

        [Test]
        public void OutlineColours_AreDark()
        {
            foreach (var spec in EnemyVariantBuilder.Specs)
            {
                Color.RGBToHSV(spec.Outline, out _, out _, out var v);
                Assert.Less(v, 0.4f, $"{spec.Name}: màu viền phải tối.");
            }
        }

        [Test]
        public void BirdVariant_IsIceBlueWhite_OriginalStaysWarmYellow()
        {
            var original = EnemyVariantBuilder.OriginalStrips("Bird").First(e => e.AssetPath.Contains("_Idle_"));
            var variantPath = EnemyVariantBuilder.VariantPathOf(original.AssetPath);
            var warm = Dominant(original.AssetPath);
            var ice = Dominant(variantPath);
            Assert.IsTrue(Hue(warm) > 0.08f && Hue(warm) < 0.2f, $"Bản gốc phải còn vàng ấm, hue {Hue(warm):0.00}.");
            Assert.IsTrue(Hue(ice) > 0.5f && Hue(ice) < 0.7f, $"Bird băng phải xanh nhạt, hue {Hue(ice):0.00}.");
            Color.RGBToHSV(ice, out _, out _, out var v);
            Assert.Greater(v, 0.7f, "Sáng (xanh nhạt / trắng).");
        }

        [Test]
        public void FlowerVariant_IsDeepRedPurple_AndFarMoreSaturatedThanTheOriginal()
        {
            var original = EnemyVariantBuilder.OriginalStrips("Flower").First(e => e.AssetPath.Contains("_Idle_"));
            var pink = Dominant(original.AssetPath);
            var danger = Dominant(EnemyVariantBuilder.VariantPathOf(original.AssetPath));
            Color.RGBToHSV(pink, out _, out var sPink, out var vPink);
            Color.RGBToHSV(danger, out var hDanger, out var sDanger, out var vDanger);
            Assert.IsTrue(hDanger > 0.85f || hDanger < 0.04f, $"Flower quái đỏ thẫm/tím, hue {hDanger:0.00}.");
            Assert.Greater(sDanger, sPink + 0.15f, "Đậm màu hơn hẳn bản hồng nhạt.");
            Assert.Less(vDanger, vPink, "Tối hơn bản hồng nhạt.");
        }

        private static Color Dominant(string pngPath)
        {
            var px = Load(pngPath, out var w, out var h);
            var frame = BossEdgeCleaner.FrameRects(pngPath, w, h)[0];
            var cell = new List<Color32>();
            for (var y = frame.yMin; y < frame.yMax; y++)
            for (var x = frame.xMin; x < frame.xMax; x++) cell.Add(px[y * w + x]);
            return ColorDominance.Dominant(cell.ToArray());
        }

        // ---------- Prefab quái ----------

        [Test]
        public void EnemyPrefabs_UseVariantSprites_AndVariantAnimators()
        {
            foreach (var spec in GameplayPrefabBuilder.Enemies)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
                Assert.IsNotNull(prefab, spec.Name);
                var sr = prefab.GetComponentInChildren<SpriteRenderer>();
                StringAssert.StartsWith(EnemyVariantBuilder.VariantRoot, AssetDatabase.GetAssetPath(sr.sprite), $"{spec.Name}: sprite phải là bản variant (viền + màu biome).");
                var controller = prefab.GetComponentInChildren<Animator>().runtimeAnimatorController;
                Assert.AreEqual(EnemyVariantBuilder.OverridePath(spec.Name), AssetDatabase.GetAssetPath(controller), $"{spec.Name}: controller variant.");
            }
        }

        [Test]
        public void EveryEnemy_HasALoopingAnimation_ThatActuallyChangesSprites()
        {
            foreach (var spec in GameplayPrefabBuilder.Enemies)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
                var controller = prefab.GetComponentInChildren<Animator>().runtimeAnimatorController;
                var clips = controller.animationClips;
                var restClip = spec.Behavior == Poinpy.Core.EnemyBehavior.Patrol || spec.Behavior == Poinpy.Core.EnemyBehavior.Flyer ? "_Move" : "_Idle";
                var clip = clips.FirstOrDefault(c => c != null && c.name.EndsWith(restClip));
                Assert.IsNotNull(clip, $"{spec.Name}: thiếu clip {restClip}.");
                Assert.IsTrue(clip.isLooping, $"{spec.Name}: {clip.name} phải lặp.");
                var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).First();
                var frames = AnimationUtility.GetObjectReferenceCurve(clip, binding).Select(k => k.value as Sprite).Where(s => s != null).Distinct().Count();
                Assert.GreaterOrEqual(frames, 2, $"{spec.Name}: {clip.name} phải có ≥ 2 frame khác nhau.");
                StringAssert.StartsWith(EnemyVariantBuilder.VariantRoot, AssetDatabase.GetAssetPath(AnimationUtility.GetObjectReferenceCurve(clip, binding)[0].value),
                    $"{spec.Name}: clip phải trỏ frame variant.");
            }
        }

        [Test]
        public void EnemyColliders_AreStillBuiltFromTheOriginalBody_NotTheOutline()
        {
            foreach (var name in new[] { "Flower", "Bird", "Snail", "Bat", "Ghost", "Mushroom", "Cactus" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.EnemyPrefabPath(name));
                var capsule = prefab.GetComponent<CapsuleCollider2D>();
                var original = SpriteRoles.RequireStrip($"Enemies/{name}/{Path.GetFileName(EnemyVariantBuilder.OriginalStrips(name).First(e => e.AssetPath.Contains("_Idle_")).AssetPath)}")[0];
                var body = OpaqueBounds.ComputeLocalRect(original);
                Assert.AreEqual(body.size.x * 0.85f, capsule.size.x, 0.001f, $"{name}: hitbox rộng đổi (viền không được làm to hitbox).");
                Assert.AreEqual(body.size.y * 0.85f, capsule.size.y, 0.001f, $"{name}: hitbox cao đổi.");
            }
        }

        // ---------- Flower nhún ----------

        [Test]
        public void StationaryBob_IsNeutralAtZeroAndHalfPhase_StretchesThenSquashes_BaseStaysPut()
        {
            Assert.AreEqual(Vector3.one, StationaryEnemy.BobScale(0f, 0.14f));
            Assert.AreEqual(1f, StationaryEnemy.BobScale(0.5f, 0.14f).y, 1e-5f);
            var up = StationaryEnemy.BobScale(0.25f, 0.14f);
            var down = StationaryEnemy.BobScale(0.75f, 0.14f);
            Assert.AreEqual(1.14f, up.y, 1e-4f);
            Assert.Less(up.x, 1f, "Cao lên thì hẹp lại.");
            Assert.AreEqual(0.86f, down.y, 1e-4f);
            Assert.Greater(down.x, 1f, "Bẹp thì rộng ra.");
            Assert.AreEqual(1f, up.z);
        }

        [Test]
        public void StationaryEnemy_MovesTheVisualOnly_NotColliderOrRoot()
        {
            var source = File.ReadAllText("Assets/_Project/Scripts/Gameplay/Enemy/StationaryEnemy.cs");
            StringAssert.Contains("spriteRenderer.transform.localScale", source, "Chỉ nhún scale của child hình.");
            StringAssert.DoesNotContain("transform.localScale = ", source.Replace("spriteRenderer.transform.localScale = ", string.Empty),
                "Không được đổi scale root (collider/vật lý).");
        }

        // ---------- Trang trí lùi về nền ----------

        [Test]
        public void DecorTone_DesaturatesAndDarkens_KeepsAlpha_TransparentUntouched()
        {
            var c = new Color(0.9f, 0.3f, 0.5f, 0.8f);
            var grey = DecorTone.Map(c, 0f, 1f);
            Assert.AreEqual(grey.r, grey.g, 1e-5f);
            Assert.AreEqual(grey.g, grey.b, 1e-5f);
            Assert.AreEqual(0.8f, grey.a);

            var soft = DecorTone.Map(c, 0.5f, 0.8f);
            Color.RGBToHSV(c, out _, out var s0, out var v0);
            Color.RGBToHSV(soft, out _, out var s1, out var v1);
            Assert.Less(s1, s0);
            Assert.Less(v1, v0);

            var theme = new TileTheme { decorSaturation = 0.5f, decorBrightness = 0.8f };
            var mapped = DecorTone.MapPixels(new[] { c, new Color(0f, 0f, 0f, 0f) }, theme);
            Assert.AreEqual(0f, mapped[1].a);
            Assert.AreEqual(0.8f, mapped[0].a);
        }

        [Test]
        public void DecorTone_Identity_OnlyWhenNothingChanges()
        {
            Assert.IsTrue(DecorTone.IsIdentity(null));
            Assert.IsTrue(DecorTone.IsIdentity(new TileTheme { decorSaturation = 1f, decorBrightness = 1f }));
            Assert.IsFalse(DecorTone.IsIdentity(new TileTheme { decorSaturation = 0.9f, decorBrightness = 1f }));
            Assert.IsFalse(DecorTone.IsIdentity(new TileTheme { decorSaturation = 1f, decorBrightness = 1f, gradientMap = true }));
        }

        [Test]
        public void ColorDominance_Rules()
        {
            var red = new Color(0.8f, 0.1f, 0.2f);
            Assert.IsTrue(ColorDominance.TooSimilar(red, new Color(0.75f, 0.15f, 0.22f)));
            Assert.IsFalse(ColorDominance.TooSimilar(red, new Color(0.2f, 0.7f, 0.3f)), "Khác sắc.");
            Assert.IsFalse(ColorDominance.TooSimilar(red, new Color(0.85f, 0.6f, 0.65f)), "Cùng sắc nhưng nhạt hơn hẳn (bão hoà).");
            Assert.IsFalse(ColorDominance.TooSimilar(red, new Color(0.35f, 0.04f, 0.08f)), "Cùng sắc nhưng tối hơn hẳn.");

            var px = new[]
            {
                new Color32(200, 20, 40, 255), new Color32(200, 20, 40, 255),
                new Color32(5, 5, 8, 255),       // viền tối: bỏ
                new Color32(20, 200, 40, 60),    // mờ: bỏ
            };
            var dominant = ColorDominance.Dominant(px);
            Assert.AreEqual(200f / 255f, dominant.r, 1e-3f);
            Assert.AreEqual(0f, ColorDominance.Dominant(new Color32[4]).a, "Không có pixel đặc.");
        }

        [Test]
        public void EveryBiome_DecorRecededOnPurpose()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            Assert.AreEqual(3, catalog.Count);
            foreach (var biome in catalog.biomes)
            {
                Assert.Less(biome.tiles.decorSaturation, 1f, $"{biome.biomeId}: trang trí phải giảm bão hoà – chạy Poinpy/Build/Run Data.");
                Assert.Less(biome.tiles.decorBrightness, 1f, $"{biome.biomeId}: trang trí phải tối nhẹ.");
                Assert.Greater(biome.tiles.decorSaturation, 0.2f, $"{biome.biomeId}: không xám hẳn.");
            }
        }

        [Test]
        public void EveryBiome_DecorNeverSharesSpriteOrDominantColourWithAnEnemy()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            var all = new List<string>();
            foreach (var biome in catalog.biomes)
            {
                all.AddRange(DecorEnemyValidator.Check(biome, out var report));
                TestContext.Out.WriteLine(string.Join("\n", report));
            }
            Assert.IsEmpty(all, "Vi phạm quy tắc 'trang trí khác quái':\n" + string.Join("\n", all));
        }

        [Test]
        public void Validator_FlagsDecorThatReusesAnEnemySprite_OrItsColour()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            var garden = Object.Instantiate(catalog.biomes[0]);
            try
            {
                // Dùng chính frame Idle của Flower làm "trang trí" → trùng sprite lẫn màu.
                var flowerIdle = garden.enemyPrefabs.First(p => p.name == "Flower").GetComponentInChildren<SpriteRenderer>().sprite;
                garden.parallaxNear = new[] { flowerIdle };
                garden.parallaxNearTint = Color.white;
                garden.tiles = new TileTheme { decorSaturation = 1f, decorBrightness = 1f };
                var problems = DecorEnemyValidator.Check(garden, out _);
                Assert.IsTrue(problems.Any(p => p.Contains("dùng chung sprite")), string.Join("\n", problems));
                Assert.IsTrue(problems.Any(p => p.Contains("trùng màu chủ đạo")), string.Join("\n", problems));
            }
            finally
            {
                Object.DestroyImmediate(garden);
            }
        }
    }
}
