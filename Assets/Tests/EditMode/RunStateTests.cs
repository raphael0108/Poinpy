using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;

namespace Poinpy.Tests
{
    /// <summary>Trạng thái run 4 ải: chuyển ải, cộng dồn điểm/coin, seed con, thắng/thua.</summary>
    public class RunStateTests
    {
        private static BuffRules Rules => new BuffRules(1f, 2.5f, 1, 1, 2, 0.2f, 0.2f);

        private static RunState NewRun(int seed = 42) => new RunState(0, seed, 4, Rules);

        [Test]
        public void Starts_AtSpeedRush_StageZero()
        {
            var run = NewRun();
            Assert.AreEqual(0, run.StageIndex);
            Assert.AreEqual(StageType.SpeedRush, run.CurrentStageType);
            Assert.IsFalse(run.IsLastStage);
            Assert.IsFalse(run.Finished);
        }

        [Test]
        public void StageOrder_SpeedRush_Survival_Hybrid_Boss()
        {
            var run = NewRun();
            var seen = new[] { run.CurrentStageType, StageType.Boss, StageType.Boss, StageType.Boss };
            for (var i = 1; i < 4; i++)
            {
                Assert.IsTrue(run.CompleteStage(0, 0d));
                seen[i] = run.CurrentStageType;
            }
            CollectionAssert.AreEqual(
                new[] { StageType.SpeedRush, StageType.Survival, StageType.Hybrid, StageType.Boss }, seen);
            Assert.IsTrue(run.IsLastStage);
        }

        [Test]
        public void BuffOffered_AfterStages1To3_NotAfterBoss()
        {
            var run = NewRun();
            for (var i = 0; i < 3; i++)
            {
                Assert.IsTrue(run.OffersBuffAfterCurrentStage, $"sau ải {i + 1}");
                run.CompleteStage(0, 0d);
            }
            Assert.IsFalse(run.OffersBuffAfterCurrentStage, "sau ải 4 không chọn buff");
        }

        [Test]
        public void CompleteLastStage_FinishesRunAsWon()
        {
            var run = NewRun();
            for (var i = 0; i < 3; i++) run.CompleteStage(1, 100d);
            Assert.IsFalse(run.CompleteStage(5, 250d));
            Assert.IsTrue(run.Finished);
            Assert.IsTrue(run.Won);
            Assert.AreEqual(8, run.CompletedCoins);
            Assert.AreEqual(550d, run.CompletedScore, 1e-6);
        }

        [Test]
        public void Totals_IncludeCurrentStage()
        {
            var run = NewRun();
            run.CompleteStage(3, 120.5d);
            Assert.AreEqual(5, run.TotalCoins(2));
            Assert.AreEqual(170.5d, run.TotalScore(50d), 1e-6);
        }

        [Test]
        public void Fail_FinishesRunAsLost_AndIgnoresFurtherProgress()
        {
            var run = NewRun();
            run.CompleteStage(2, 10d);
            run.Fail();
            Assert.IsTrue(run.Finished);
            Assert.IsFalse(run.Won);
            Assert.IsFalse(run.CompleteStage(9, 9d));
            Assert.AreEqual(2, run.CompletedCoins);
        }

        [Test]
        public void StageSeeds_Reproducible_AndDistinct()
        {
            var a = NewRun(7);
            var b = NewRun(7);
            for (var i = 0; i < 4; i++) Assert.AreEqual(a.StageSeed(i), b.StageSeed(i));
            Assert.AreNotEqual(a.StageSeed(0), a.StageSeed(1));
            Assert.AreNotEqual(NewRun(7).StageSeed(0), NewRun(8).StageSeed(0));
        }

        [Test]
        public void CurrentStageSeed_FollowsStageIndex()
        {
            var run = NewRun(3);
            var first = run.CurrentStageSeed;
            run.CompleteStage(0, 0d);
            Assert.AreEqual(run.StageSeed(1), run.CurrentStageSeed);
            Assert.AreNotEqual(first, run.CurrentStageSeed);
        }
    }
}
