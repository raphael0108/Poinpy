using NUnit.Framework;
using Poinpy.Run;

namespace Poinpy.Tests
{
    public class RunRewardsTests
    {
        [Test]
        public void Loss_NoBuff_CoinsPlusScoreOver100_Floored()
        {
            Assert.AreEqual(5, RunRewards.LossCoins(3, 250d, 0f, 100));
        }

        [Test]
        public void Loss_ScoreFractionNotRoundedSeparately()
        {
            Assert.AreEqual(1, RunRewards.LossCoins(1, 50d, 0f, 100));
            Assert.AreEqual(0, RunRewards.LossCoins(0, 99d, 0f, 100));
            Assert.AreEqual(1, RunRewards.LossCoins(0, 100d, 0f, 100));
            Assert.AreEqual(1, RunRewards.LossCoins(1, 0d, 0f, 100));
        }

        [Test]
        public void Loss_AppliesSkinBuffOnly()
        {
            Assert.AreEqual(11, RunRewards.LossCoins(10, 0d, 0.10f, 100));
            Assert.AreEqual(5, RunRewards.LossCoins(2, 300d, 0.05f, 100));
        }

        [Test]
        public void Loss_Zero_WhenNothingEarned()
        {
            Assert.AreEqual(0, RunRewards.LossCoins(0, 0d, 0.10f, 100));
        }

        [Test]
        public void Win_AddsRoguelikeBuffAndDoubles()
        {
            Assert.AreEqual(34, RunRewards.WinCoins(10, 500d, 0.05f, 0.10f, 100, 2f));
        }

        [Test]
        public void Win_FullRun_DoublesWholeRunTotalAndAddsBadge()
        {
            var rewards = new RunRewards();
            Assert.IsTrue(rewards.TrySettleWin(30, 1200d, 0.05f, 0.40f, 100, 2f, 1, out var coins, out var badges));
            Assert.AreEqual(121, coins);
            Assert.AreEqual(1, badges);
            Assert.IsTrue(rewards.Won);
            Assert.IsTrue(rewards.Settled);
            Assert.AreEqual(121, rewards.CoinsAwarded);
            Assert.AreEqual(1, rewards.BadgesAwarded);
        }

        [Test]
        public void Win_DoublesBeforeFloor_NotAfter()
        {
            Assert.AreEqual(11, RunRewards.LossCoins(7, 350d, 0.10f, 100));
            Assert.AreEqual(23, RunRewards.WinCoins(7, 350d, 0.10f, 0f, 100, 2f));
        }

        [Test]
        public void Win_RoguelikeCoinBonus_OnlyOnWin()
        {
            Assert.AreEqual(5, RunRewards.LossCoins(5, 0d, 0f, 100), "thua không có buff coin roguelike (#22)");
            Assert.AreEqual(12, RunRewards.WinCoins(5, 0d, 0f, 0.20f, 100, 2f), "5 × 1.2 × 2 = 12");
        }

        [Test]
        public void SettleWin_OnlyOnce_NoSecondBadge()
        {
            var rewards = new RunRewards();
            Assert.IsTrue(rewards.TrySettleWin(10, 0d, 0f, 0f, 100, 2f, 1, out _, out _));
            Assert.IsFalse(rewards.TrySettleWin(10, 0d, 0f, 0f, 100, 2f, 1, out var coins, out var badges));
            Assert.AreEqual(0, coins);
            Assert.AreEqual(0, badges);
            Assert.AreEqual(1, rewards.BadgesAwarded);
        }

        [Test]
        public void Settle_WinThenLoss_OrLossThenWin_StillOnlyOnce()
        {
            var a = new RunRewards();
            a.TrySettleWin(1, 0d, 0f, 0f, 100, 2f, 1, out _, out _);
            Assert.IsFalse(a.TrySettleLoss(99, 0d, 0f, 100, out _));

            var b = new RunRewards();
            b.TrySettleLoss(1, 0d, 0f, 100, out _);
            Assert.IsFalse(b.TrySettleWin(99, 0d, 0f, 0f, 100, 2f, 1, out _, out _));
            Assert.IsFalse(b.Won);
            Assert.AreEqual(0, b.BadgesAwarded, "thua không có Huy hiệu");
        }

        [Test]
        public void Settle_OnlyOnce()
        {
            var rewards = new RunRewards();
            Assert.IsTrue(rewards.TrySettleLoss(4, 200d, 0f, 100, out var first));
            Assert.AreEqual(6, first);
            Assert.IsTrue(rewards.Settled);
            Assert.AreEqual(6, rewards.CoinsAwarded);

            Assert.IsFalse(rewards.TrySettleLoss(40, 9000d, 0f, 100, out var second));
            Assert.AreEqual(0, second);
            Assert.AreEqual(6, rewards.CoinsAwarded);
        }
    }
}
