using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Phần thuần của UI Gacha: thanh pity, tỷ lệ hiển thị, kích thước máy, frame lật thẻ.</summary>
    public class GachaUiRulesTests
    {
        [TestCase(0, 50, 0, 50, false)]
        [TestCase(37, 50, 37, 50, false)]
        [TestCase(48, 50, 48, 50, false)]
        [TestCase(49, 50, 49, 50, true)]
        [TestCase(80, 50, 50, 50, true)]
        [TestCase(-3, 50, 0, 50, false)]
        public void PityInfo_ClampsAndFlagsNextGuaranteed(int pity, int max, int expectedCurrent, int expectedMax, bool next)
        {
            var info = new GachaPityInfo(pity, max);
            Assert.AreEqual(expectedCurrent, info.Current);
            Assert.AreEqual(expectedMax, info.Max);
            Assert.AreEqual(next, info.NextIsGuaranteed);
            Assert.IsTrue(info.Enabled);
            Assert.AreEqual((float)expectedCurrent / expectedMax, info.Fill, 1e-5f);
        }

        [Test]
        public void PityInfo_DisabledWhenPityPullsZero()
        {
            var info = new GachaPityInfo(10, 0);
            Assert.IsFalse(info.Enabled);
            Assert.IsFalse(info.NextIsGuaranteed);
            Assert.AreEqual(0f, info.Fill);
        }

        [Test]
        public void Percentages_NormalizeAndSkipEmptyRarities()
        {
            var config = new GachaConfig(500, 4500, 10, new[] { 70f, 20f, 9f, 1f }, 50, 0.5f);
            var ids = new[] { new[] { "a" }, new[] { "b" }, new[] { "c" }, new[] { "d" } };
            var pct = RateTablePopup.Percentages(config, ids);
            Assert.AreEqual(70f, pct[0], 1e-4f);
            Assert.AreEqual(1f, pct[3], 1e-4f);

            var noLegendary = new[] { new[] { "a" }, new[] { "b" }, new[] { "c" }, new string[0] };
            pct = RateTablePopup.Percentages(config, noLegendary);
            Assert.AreEqual(0f, pct[3]);
            Assert.AreEqual(100f, pct[0] + pct[1] + pct[2], 1e-3f);
        }

        [TestCase(1f, "1%")]
        [TestCase(70f, "70%")]
        [TestCase(9.5f, "9.5%")]
        public void FormatPercent_DropsTrailingZeros(float value, string expected) =>
            Assert.AreEqual(expected, RateTablePopup.FormatPercent(value));

        [Test]
        public void MachineSize_SameScaleForAllSprites_TallestFillsFrame()
        {
            // Idle 122×147, Shake 154×153, Spin 156×153 trong khung cao 600: cùng một tỉ lệ → không nhảy kích thước.
            const float frame = 600f;
            var idle = GachaMachineView.SizeFor(new Vector2(122f, 147f), 153f, frame);
            var shake = GachaMachineView.SizeFor(new Vector2(154f, 153f), 153f, frame);
            Assert.AreEqual(frame, shake.y, 1e-3f);
            Assert.AreEqual(idle.x / 122f, shake.x / 154f, 1e-5f);
            Assert.AreEqual(idle.y / 147f, shake.y / 153f, 1e-5f);
            Assert.Less(idle.y, shake.y, "Idle thấp hơn Shake thì phải thấp hơn thật, không bị kéo giãn.");
        }

        private static GachaPull P(Rarity rarity, bool isNew = true) => new GachaPull("s", rarity, isNew, isNew ? 0 : 225, false);

        [Test]
        public void FlipOrder_KeepsPullOrder_LegendaryLast()
        {
            var pulls = new[]
            {
                P(Rarity.Common), P(Rarity.Legendary), P(Rarity.Rare), P(Rarity.Common), P(Rarity.Legendary),
                P(Rarity.Epic), P(Rarity.Common), P(Rarity.Common), P(Rarity.Rare), P(Rarity.Common)
            };
            CollectionAssert.AreEqual(new[] { 0, 2, 3, 5, 6, 7, 8, 9, 1, 4 }, GachaResultGrid.FlipOrder(pulls));
        }

        [Test]
        public void FlipOrder_NoLegendary_IsIdentity() =>
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, GachaResultGrid.FlipOrder(new[] { P(Rarity.Common), P(Rarity.Epic), P(Rarity.Rare) }));

        [Test]
        public void BestNewIndex_HighestRarityNew_FirstOnTies()
        {
            var pulls = new[] { P(Rarity.Common), P(Rarity.Epic, false), P(Rarity.Rare), P(Rarity.Rare), P(Rarity.Legendary, false) };
            Assert.AreEqual(2, GachaResultGrid.BestNewIndex(pulls));
            Assert.AreEqual(-1, GachaResultGrid.BestNewIndex(new[] { P(Rarity.Rare, false), P(Rarity.Epic, false) }));
            Assert.AreEqual(3, GachaResultGrid.CountNew(pulls));
        }

        [Test]
        public void RadialGlow_FadesSmoothlyFromCenterToZeroAtEdge()
        {
            Assert.AreEqual(1f, RadialGlow.AlphaAt(0f), 1e-5f);
            Assert.AreEqual(0f, RadialGlow.AlphaAt(1f), 1e-5f);
            Assert.AreEqual(0f, RadialGlow.AlphaAt(1.7f), 1e-5f);
            var prev = 1f;
            for (var r = 0.05f; r < 1f; r += 0.05f)
            {
                var a = RadialGlow.AlphaAt(r);
                Assert.LessOrEqual(a, prev + 1e-6f, $"Alpha phải giảm dần theo bán kính (r={r})");
                prev = a;
            }
            Assert.Greater(RadialGlow.AlphaAt(0.5f), 0.3f);
            Assert.Less(RadialGlow.AlphaAt(0.5f), 0.7f);
        }

        [Test]
        public void RadialGlow_Texture_IsCircularAndTransparentAtCorners()
        {
            var tex = RadialGlow.Sprite.texture;
            var n = tex.width;
            Assert.Greater(tex.GetPixel(n / 2, n / 2).a, 0.95f);
            Assert.AreEqual(0f, tex.GetPixel(0, 0).a, 1e-3f);
            Assert.AreEqual(0f, tex.GetPixel(n - 1, n - 1).a, 1e-3f);
            Assert.AreEqual(0f, tex.GetPixel(0, n / 2).a, 0.02f);
        }

        [TestCase(0f, 12f, 10, 0)]
        [TestCase(0.09f, 12f, 10, 1)]
        [TestCase(0.5f, 12f, 10, 6)]
        [TestCase(5f, 12f, 10, 9)]   // kẹp frame cuối, không lặp vòng
        [TestCase(-1f, 12f, 10, 0)]
        [TestCase(1f, 0f, 10, 0)]
        public void RevealFrameAt_ClampsToLastFrame(float time, float fps, int count, int expected) =>
            Assert.AreEqual(expected, GachaCardView.RevealFrameAt(time, fps, count));
    }
}
