using NUnit.Framework;
using Poinpy.Run;

namespace Poinpy.Tests
{
    public class RunSettlementTests
    {
        private const int Ppc = 100;
        private static BuffRules Rules => new BuffRules(1f, 2.5f, 1, 1, 2, 0.2f, 0.2f);
        private static RunState NewRun() => new RunState(0, 42, 4, Rules);

        [Test]
        public void Loss_InStage3_UsesTotalOfAllStagesPlayed()
        {
            var run = NewRun();
            run.CompleteStage(5, 1000d);
            run.CompleteStage(3, 500d);
            var rewards = new RunRewards();

            Assert.IsTrue(RunSettlement.TrySettle(rewards, run, 2, 250d, 0f, Ppc, 2f, 1, out var coins, out var badges));

            // Thua/thoát: (5+3+2) + (1000+500+250)/100 = 10 + 17.5 → 27
            Assert.AreEqual(27, coins);
            Assert.AreEqual(0, badges);
            Assert.IsFalse(rewards.Won);
        }

        [Test]
        public void Win_DoublesTotal_AndAwardsBadge()
        {
            var run = NewRun();
            for (var i = 0; i < 4; i++) run.CompleteStage(5, 300d);
            Assert.IsTrue(run.Won);
            var rewards = new RunRewards();

            RunSettlement.TrySettle(rewards, run, 0, 0d, 0.05f, Ppc, 2f, 1, out var coins, out var badges);

            // Thắng: (20 + 1200/100) × (1 + 0.05) × 2 = 32 × 2.1 = 67.2 → 67
            Assert.AreEqual(67, coins);
            Assert.AreEqual(1, badges);
            Assert.IsTrue(rewards.Won);
        }

        [Test]
        public void Win_AppliesRoguelikeCoinBonus()
        {
            var run = NewRun();
            run.Buffs.Add(BuffEffect.CoinBonus);
            for (var i = 0; i < 4; i++) run.CompleteStage(10, 0d);
            var rewards = new RunRewards();

            RunSettlement.TrySettle(rewards, run, 0, 0d, 0f, Ppc, 2f, 1, out var coins, out _);

            Assert.AreEqual(96, coins); // 40 × 1.2 × 2
        }

        [Test]
        public void SettlesOnlyOnce()
        {
            var run = NewRun();
            var rewards = new RunRewards();
            RunSettlement.TrySettle(rewards, run, 10, 0d, 0f, Ppc, 2f, 1, out var first, out _);

            Assert.IsFalse(RunSettlement.TrySettle(rewards, run, 10, 0d, 0f, Ppc, 2f, 1, out var second, out _));
            Assert.AreEqual(10, first);
            Assert.AreEqual(0, second);
            Assert.AreEqual(10, rewards.CoinsAwarded);
        }
    }
}
