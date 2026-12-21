using System.IO;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests
{
    public class TutorialOverlayLayoutTests
    {
        private const float HudTopStart = 0.75f;

        private static readonly float[] Heights = { 0f, 0.3f * TutorialPanelPlacement.MaxHeightFraction, TutorialPanelPlacement.MaxHeightFraction, 0.9f };

        [Test]
        public void Strip_IsJustBelowHud_InTheUpperHalf_InsideScreen()
        {
            foreach (var h in Heights)
            {
                var strip = TutorialPanelPlacement.StripRect(h);
                Assert.LessOrEqual(strip.yMax, HudTopStart, "dải chữ không được che xu/điểm/nhãn ải/combo");
                Assert.GreaterOrEqual(strip.yMax, HudTopStart - 0.02f, "dải chữ nằm ngay dưới hàng HUD");
                Assert.GreaterOrEqual(strip.yMin, 0.5f, $"dải chữ phải ở nửa trên (h={h})");
                Assert.GreaterOrEqual(strip.xMin, 0f);
                Assert.LessOrEqual(strip.xMax, 1f);
            }
            Assert.AreEqual(TutorialPanelPlacement.Strip, TutorialPanelPlacement.StripRect());
        }

        [Test]
        public void Strip_IsAtMostSevenPercentOfTheScreen_SoItDoesNotCoverThePlayArea()
        {
            Assert.LessOrEqual(TutorialPanelPlacement.MaxHeightFraction, 0.07f, "Mentor: khung hướng dẫn chỉ là 1 dải chữ mỏng.");
            Assert.LessOrEqual(TutorialPanelPlacement.MaxPanelHeight, 130f);
        }

        [Test]
        public void ShorterPanel_HugsTheTopEdge_AndTallerOnesAreClamped()
        {
            var small = 0.6f * TutorialPanelPlacement.MaxHeightFraction;
            var top = TutorialPanelPlacement.StripRect(small);
            Assert.AreEqual(TutorialPanelPlacement.TopEdge, top.yMax, 1e-5f);
            Assert.AreEqual(small, top.height, 1e-5f);
            var huge = TutorialPanelPlacement.StripRect(0.9f);
            Assert.AreEqual(TutorialPanelPlacement.MaxHeightFraction, huge.height, 1e-5f, "khung cao quá bị kẹp, không tràn xuống");
        }

        [Test]
        public void ForEveryCatPosition_StripStaysOnTop_AndOnlyFadesWhenCovering()
        {
            var half = new Vector2(0.12f, 0.07f);
            for (var x = 0f; x <= 1.0001f; x += 0.05f)
            for (var y = -0.2f; y <= 1.2001f; y += 0.02f)
            {
                var cat = TutorialPanelPlacement.Around(new Vector2(x, y), half);
                foreach (var h in Heights)
                {
                    var strip = TutorialPanelPlacement.StripRect(h);
                    Assert.GreaterOrEqual(strip.yMin, 0.5f, $"mèo ở ({x:0.00},{y:0.00}): dải chữ xuống nửa dưới");
                    var covers = TutorialPanelPlacement.OverlapArea(strip, cat) > TutorialPanelPlacement.FadeMargin * TutorialPanelPlacement.FadeMargin;
                    Assert.AreEqual(covers, TutorialPanelPlacement.CoversPlayer(cat, h));
                    Assert.AreEqual(covers ? TutorialPanelPlacement.FadedAlpha : 1f, TutorialPanelPlacement.TargetAlpha(cat, h), 1e-5f,
                        $"mèo ở ({x:0.00},{y:0.00}) h={h}");
                }
            }
        }

        [Test]
        public void CatAtTheTop_FadesTheStrip_CatBelow_KeepsItSolid()
        {
            var half = new Vector2(0.12f, 0.07f);
            var onStrip = TutorialPanelPlacement.Around(TutorialPanelPlacement.Strip.center, half);
            Assert.AreEqual(TutorialPanelPlacement.FadedAlpha, TutorialPanelPlacement.TargetAlpha(onStrip), 1e-5f);
            Assert.Less(TutorialPanelPlacement.FadedAlpha, 0.5f, "mờ rõ để thấy mèo");
            Assert.Greater(TutorialPanelPlacement.FadedAlpha, 0f, "chỉ mờ chứ không biến mất");
            Assert.AreEqual(1f, TutorialPanelPlacement.TargetAlpha(TutorialPanelPlacement.Around(new Vector2(0.5f, 0.2f), half)), 1e-5f);
            Assert.AreEqual(1f, TutorialPanelPlacement.TargetAlpha(null), 1e-5f);
        }

        [Test]
        public void GameBalanceAsset_StoresEveryTutorialField()
        {
            var yaml = File.ReadAllText(GameBalance.AssetPath);
            var fields = typeof(GameBalance).GetFields().Select(f => f.Name).Where(n => n.StartsWith("tutorial")).ToList();
            Assert.IsNotEmpty(fields);
            var missing = fields.Where(n => !yaml.Contains($"\n  {n}:")).ToList();
            Assert.IsEmpty(missing,
                $"GameBalance.asset thiếu: {string.Join(", ", missing)} – chạy menu Poinpy/Build/Apply Tutorial Balance (hoặc -executeMethod Poinpy.Editor.Build.TutorialBalanceSync.ApplyBatch).");
        }
    }
}
