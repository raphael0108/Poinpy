using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Poinpy.Editor.Art;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Dọn viền boss (logic thuần + hitbox không đổi trên PNG thật) và lựa chọn icon buff/khiên (một chỗ: IconChoices.csv).</summary>
    public class ArtCleanupAndChoicesTests
    {
        private const int W = 64;
        private const int H = 32;
        private static readonly RectInt Frame = new RectInt(32, 0, 32, 32); // frame thứ hai của ảnh 64×32

        private static Color32[] Blank() => new Color32[W * H];

        private static void Fill(Color32[] px, int x0, int y0, int w, int h, byte alpha)
        {
            for (var y = y0; y < y0 + h; y++)
            for (var x = x0; x < x0 + w; x++)
                px[y * W + x] = new Color32(200, 40, 40, alpha);
        }

        private static int Alpha(Color32[] px, int x, int y) => px[y * W + x].a;

        // ---------- EdgeCleanup ----------

        [Test]
        public void Clean_FadesOnlyPixelsBelowCutoff()
        {
            var px = Blank();
            Fill(px, 40, 8, 10, 10, 255);
            px[10 * W + 39] = new Color32(200, 40, 40, 30);   // viền mờ, liền thân
            px[10 * W + 50] = new Color32(200, 40, 40, 100);  // viền vừa, trên ngưỡng
            var result = EdgeCleanup.Clean(px, W, Frame, 48, 16);
            Assert.AreEqual(1, result.FadedPixels);
            Assert.AreEqual(0, Alpha(px, 39, 10));
            Assert.AreEqual(100, Alpha(px, 50, 10), "Alpha ≥ ngưỡng giữ nguyên.");
            Assert.AreEqual(255, Alpha(px, 45, 12));
        }

        [Test]
        public void Clean_RemovesSmallIslandInsideBounds_KeepsBodyAndBigIslands()
        {
            var px = Blank();
            Fill(px, 40, 4, 16, 20, 255);   // thân 320px, hình chữ nhật đặc x40..55, y4..23
            Fill(px, 44, 10, 1, 1, 255);    // 1px nằm trong... (dính thân) – không phải cụm rời
            Fill(px, 58, 12, 4, 4, 255);    // cụm 16px = minIsland → giữ (không nhỏ hơn)
            Fill(px, 42, 27, 2, 2, 255);    // chấm 4px phía trên thân → điểm cao nhất → được giữ để hitbox đứng yên
            var result = EdgeCleanup.Clean(px, W, Frame, 48, 16);
            Assert.AreEqual(255, Alpha(px, 45, 12), "Thân còn.");
            Assert.AreEqual(255, Alpha(px, 59, 13), "Cụm đủ lớn còn.");
            Assert.AreEqual(255, Alpha(px, 42, 27), "Chấm định hình hitbox còn.");
            Assert.AreEqual(1, result.ProtectedIslands);
        }

        [Test]
        public void Clean_RemovesIslandThatDoesNotDefineBounds()
        {
            var px = Blank();
            Fill(px, 36, 4, 24, 24, 255);     // thân lớn, hình chữ nhật đặc x36..59, y4..27
            Fill(px, 34, 2, 1, 1, 255);       // cụm 1px bên ngoài → là điểm xa nhất → giữ (định hình hitbox)
            // Chấm nhỏ thứ hai nằm trong khoảng hình chữ nhật đặc nhưng rời thân bằng khe trong suốt: tạo bằng thân có lỗ.
            for (var y = 14; y < 18; y++)
            for (var x = 44; x < 50; x++) px[y * W + x] = new Color32(0, 0, 0, 0);
            Fill(px, 46, 15, 2, 2, 255);      // đảo 4px giữa lỗ, không chạm thân (khe 2px) và không ở mép
            var result = EdgeCleanup.Clean(px, W, Frame, 48, 16);
            Assert.AreEqual(0, Alpha(px, 46, 15), "Đảo nhỏ bên trong phải bị xoá.");
            Assert.AreEqual(1, result.IslandsRemoved);
            Assert.AreEqual(4, result.IslandPixels);
        }

        [Test]
        public void Clean_NeverChangesSolidBounds_EvenWhenSmallIslandSetsTheExtreme()
        {
            var px = Blank();
            Fill(px, 40, 8, 12, 12, 255);
            Fill(px, 60, 10, 2, 2, 255); // chấm 4px nhưng là điểm xa nhất bên phải → quyết định hitbox
            Assert.IsTrue(OpaqueBounds.TryCompute(px, W, Frame, OpaqueBounds.SolidAlpha, out var before));
            var result = EdgeCleanup.Clean(px, W, Frame, 48, 16);
            Assert.IsTrue(OpaqueBounds.TryCompute(px, W, Frame, OpaqueBounds.SolidAlpha, out var after));
            Assert.AreEqual(before, after, "Hitbox (hình chữ nhật đặc) không được đổi.");
            Assert.AreEqual(1, result.ProtectedIslands);
            Assert.AreEqual(0, result.IslandsRemoved);
        }

        [Test]
        public void Clean_OnlyTouchesTheGivenFrame()
        {
            var px = Blank();
            Fill(px, 4, 4, 2, 2, 255); // chấm trong frame thứ nhất (x 0..31)
            Fill(px, 40, 8, 12, 12, 255);
            EdgeCleanup.Clean(px, W, Frame, 48, 16);
            Assert.AreEqual(255, Alpha(px, 4, 4), "Frame khác không bị đụng.");
        }

        // ---------- Boss thật ----------

        [Test]
        public void BossMetaFiles_StillExist()
        {
            foreach (var path in BossEdgeCleaner.StripPaths())
                Assert.IsTrue(File.Exists(path + ".meta"), $"Mất .meta của {path}.");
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

        // ---------- Icon choices ----------

        [Test]
        public void Candidates_Numbered_AllFilesExist_Unique()
        {
            Assert.AreEqual(43, IconCandidates.Count);
            Assert.AreEqual("Items_Fruits/ITM_R1_C1", IconCandidates.SourceOf(1));
            Assert.AreEqual("Items_Fruits/ITM_R2_C5", IconCandidates.SourceOf(12));
            Assert.AreEqual("Items_Fruits/ITM_R4_C7", IconCandidates.SourceOf(28));
            Assert.AreEqual("Extra_v1/Items/01_apple", IconCandidates.SourceOf(29));
            Assert.AreEqual("Extra_v1/More_Effects/06_portal_ring", IconCandidates.SourceOf(43));
            Assert.AreEqual(IconCandidates.Count, IconCandidates.All.Distinct().Count());
            for (var n = 1; n <= IconCandidates.Count; n++)
                Assert.IsTrue(File.Exists(IconCandidates.AssetPathOf(n)), $"#{n}: thiếu {IconCandidates.AssetPathOf(n)}");
        }

        [Test]
        public void IconChoices_Parse_ReportsBadRows()
        {
            var problems = new List<string>();
            var map = IconChoices.Parse("slot,candidate,notes\nA,3,x\nB,0,bad\nC,abc,bad\nD,44,bad\n,5,noslot\n", problems);
            Assert.AreEqual(1, map.Count);
            Assert.AreEqual(3, map["A"]);
            Assert.AreEqual(3, problems.Count);
        }

        [Test]
        public void IconChoices_DefaultCsv_CoversEveryBuffAndShield_AllValid()
        {
            var problems = new List<string>();
            var map = IconChoices.Load(problems);
            Assert.IsEmpty(problems, string.Join("\n", problems));
            foreach (var id in IconChoiceSheets.BuffIds) Assert.IsTrue(map.ContainsKey(IconChoices.BuffSlot(id)), $"Thiếu slot buff {id}.");
            Assert.IsTrue(map.ContainsKey(IconChoices.ShieldSlot), "Thiếu slot Shield.");
        }

        [Test]
        public void SoloBuffIcons_AreDistinct()
        {
            var map = IconChoices.Load();
            var solo = new[] { "LaunchHeight", "FruitMagnet", "ExtraLife", "ExtraLaunch", "CoinBonus" };
            var numbers = solo.Select(id => map[IconChoices.BuffSlot(id)]).ToList();
            Assert.AreEqual(numbers.Count, numbers.Distinct().Count(), "5 buff Solo phải có 5 icon khác nhau (dễ phân biệt).");
        }

        [Test]
        public void BuffAssets_UseTheChosenIcons()
        {
            foreach (var id in IconChoiceSheets.BuffIds)
            {
                var asset = AssetDatabase.LoadAssetAtPath<RoguelikeBuff>($"Assets/_Project/Data/Buffs/Buff_{id}.asset");
                Assert.IsNotNull(asset, $"Thiếu Buff_{id}.asset");
                Assert.AreSame(IconChoices.Require(IconChoices.BuffSlot(id)), asset.icon,
                    $"Buff_{id}: icon khác lựa chọn – chạy Poinpy/Art/Apply Icon Choices.");
            }
        }
    }
}
