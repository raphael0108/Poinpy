using NUnit.Framework;
using Poinpy.Run;

namespace Poinpy.Tests
{
    /// <summary>Coin cuối ải và chốt đúng một lần.</summary>
    public class RunRewardsTests
    {
        [Test]
        public void Loss_NoBuff_CoinsPlusScoreOver100_Floored()
        {
            // (3 + 250/100) = 5.5 → 5
            Assert.AreEqual(5, RunRewards.LossCoins(3, 250d, 0f, 100));
        }

        [Test]
        public void Loss_ScoreFractionNotRoundedSeparately()
        {
            // 1 + 0.5 = 1.5 → 1 (làm tròn riêng 50/100 lên 1 sẽ ra 2)
            Assert.AreEqual(1, RunRewards.LossCoins(1, 50d, 0f, 100));
            Assert.AreEqual(0, RunRewards.LossCoins(0, 99d, 0f, 100));
            Assert.AreEqual(1, RunRewards.LossCoins(0, 100d, 0f, 100));
            Assert.AreEqual(1, RunRewards.LossCoins(1, 0d, 0f, 100));
        }

        [Test]
        public void Loss_AppliesSkinBuffOnly()
        {
            // (10 + 0) × 1.10 = 11
            Assert.AreEqual(11, RunRewards.LossCoins(10, 0d, 0.10f, 100));
            // (2 + 3) × 1.05 = 5.25 → 5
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
            // (10 + 5) × (1 + 0.05 + 0.10) × 2 = 34.5 → 34
            Assert.AreEqual(34, RunRewards.WinCoins(10, 500d, 0.05f, 0.10f, 100, 2f));
        }

        [Test]
        public void Win_FullRun_DoublesWholeRunTotalAndAddsBadge()
        {
            // Tổng cả run: 30 coin nhặt + 1200 điểm → (30 + 12) × (1 + 0.05 + 0.40) × 2 = 121.8 → 121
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
            // (7 + 3.5) × 1.1 = 11.55 → thua 11; thắng ×2 = 23.1 → 23 (không phải 11 × 2 = 22).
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
