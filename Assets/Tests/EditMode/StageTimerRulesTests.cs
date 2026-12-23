using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    public class StageTimerRulesTests
    {
        private static GameBalance Asset => AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);

        [TestCase(StageType.SpeedRush, false)]
        [TestCase(StageType.Survival, false)]
        [TestCase(StageType.Hybrid, true)]
        [TestCase(StageType.Boss, false)]
        public void OnlyStageThree_HasTimer_InTheShippedAsset(StageType type, bool expected)
        {
            Assert.AreEqual(expected, StageTimerRules.HasTimer(type, Asset), type.ToString());
        }

        [Test]
        public void StageOrder_PutsTheTimerOnStageThree()
        {
            var run = new RunState(0, 1, 4, default);
            for (var i = 0; i < 4; i++)
            {
                Assert.AreEqual(i == 2, StageTimerRules.HasTimer(run.CurrentStageType, Asset), $"ải {i + 1}");
                run.CompleteStage(0, 0d);
            }
        }

        [Test]
        public void ShippedAsset_KeepsTheTimerValues()
        {
            var balance = Asset;
            Assert.AreEqual(120f, balance.stageTimeLimitSeconds, "ải 3 cao 300 → 120 giây.");
            Assert.AreEqual(15f, balance.timerReviveBonusSeconds, "hồi sinh hết giờ vẫn +15 giây.");
            Assert.AreEqual(10f, balance.timerWarningSeconds);
        }

        [Test]
        public void NullBalanceOrEmptyList_MeansNoTimer()
        {
            Assert.IsFalse(StageTimerRules.HasTimer(StageType.Hybrid, null));
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            balance.timedStages = new StageType[0];
            Assert.IsFalse(StageTimerRules.HasTimer(StageType.Hybrid, balance));
            balance.timedStages = null;
            Assert.IsFalse(StageTimerRules.HasTimer(StageType.Hybrid, balance));
            Object.DestroyImmediate(balance);
        }
    }
}
