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
        private static readonly float[] Heights = { 0f, 0.3f * TutorialPanelPlacement.MaxHeightFraction, TutorialPanelPlacement.MaxHeightFraction, 0.9f };

        [Test]
        public void Strip_SitsAtTheBottom_ThirtyPixelsAboveTheEdge_InsideScreen()
        {
            Assert.AreEqual(30f, TutorialPanelPlacement.BottomMargin, 0.01f, "cách mép dưới khoảng 30px ở canvas 1080x1920");
            foreach (var h in Heights)
            {
                var strip = TutorialPanelPlacement.StripRect(h);
                Assert.AreEqual(30f / 1920f, strip.yMin, 1e-5f, $"dải chữ phải sát đáy (h={h})");
                Assert.LessOrEqual(strip.yMax, (30f + 130f) / 1920f + 1e-5f, $"dải chữ phải ở dưới đáy (h={h})");
                Assert.GreaterOrEqual(strip.xMin, 0f);
                Assert.LessOrEqual(strip.xMax, 1f);
            }
            Assert.AreEqual(TutorialPanelPlacement.Strip, TutorialPanelPlacement.StripRect());
            Assert.AreEqual(TutorialPanelPlacement.BottomMargin + TutorialPanelPlacement.MaxPanelHeight, TutorialPanelPlacement.TopPixels, 1e-4f);
        }

        [Test]
        public void Strip_IsAtMostSevenPercentOfTheScreen_SoItDoesNotCoverThePlayArea()
        {
            Assert.LessOrEqual(TutorialPanelPlacement.MaxHeightFraction, 0.07f, "Mentor: khung hướng dẫn chỉ là 1 dải chữ mỏng.");
            Assert.LessOrEqual(TutorialPanelPlacement.MaxPanelHeight, 130f);
        }

        [Test]
        public void ShorterPanel_HugsTheBottomEdge_AndTallerOnesAreClamped()
        {
            var small = 0.6f * TutorialPanelPlacement.MaxHeightFraction;
            var bottom = TutorialPanelPlacement.StripRect(small);
            Assert.AreEqual(TutorialPanelPlacement.BottomEdge, bottom.yMin, 1e-5f);
            Assert.AreEqual(small, bottom.height, 1e-5f);
            var huge = TutorialPanelPlacement.StripRect(0.9f);
            Assert.AreEqual(TutorialPanelPlacement.MaxHeightFraction, huge.height, 1e-5f, "khung cao quá bị kẹp, không tràn xuống");
        }

        [Test]
        public void ForEveryCatPosition_StripStaysAtTheBottom_AndOnlyFadesWhenCovering()
        {
            var half = new Vector2(0.12f, 0.07f);
            for (var x = 0f; x <= 1.0001f; x += 0.05f)
            for (var y = -0.2f; y <= 1.2001f; y += 0.02f)
            {
                var cat = TutorialPanelPlacement.Around(new Vector2(x, y), half);
                foreach (var h in Heights)
                {
                    var strip = TutorialPanelPlacement.StripRect(h);
                    Assert.AreEqual(TutorialPanelPlacement.BottomEdge, strip.yMin, 1e-5f, $"mèo ở ({x:0.00},{y:0.00}): dải chữ rời đáy");
                    var covers = TutorialPanelPlacement.OverlapArea(strip, cat) > TutorialPanelPlacement.FadeMargin * TutorialPanelPlacement.FadeMargin;
                    Assert.AreEqual(covers, TutorialPanelPlacement.CoversPlayer(cat, h));
                    Assert.AreEqual(covers ? TutorialPanelPlacement.FadedAlpha : 1f, TutorialPanelPlacement.TargetAlpha(cat, h), 1e-5f,
                        $"mèo ở ({x:0.00},{y:0.00}) h={h}");
                }
            }
        }

        [Test]
        public void CatOnTheStrip_FadesIt_CatAbove_KeepsItSolid()
        {
            var half = new Vector2(0.12f, 0.07f);
            var onStrip = TutorialPanelPlacement.Around(TutorialPanelPlacement.Strip.center, half);
            Assert.AreEqual(TutorialPanelPlacement.FadedAlpha, TutorialPanelPlacement.TargetAlpha(onStrip), 1e-5f);
            Assert.Less(TutorialPanelPlacement.FadedAlpha, 0.5f, "mờ rõ để thấy mèo");
            Assert.Greater(TutorialPanelPlacement.FadedAlpha, 0f, "chỉ mờ chứ không biến mất");
            Assert.AreEqual(1f, TutorialPanelPlacement.TargetAlpha(TutorialPanelPlacement.Around(new Vector2(0.5f, 0.2f), half)), 1e-5f);
            Assert.AreEqual(1f, TutorialPanelPlacement.TargetAlpha(TutorialPanelPlacement.Around(new Vector2(0.5f, 0.8f), half)), 1e-5f);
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
