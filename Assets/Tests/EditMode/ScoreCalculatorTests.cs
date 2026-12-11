using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Công thức điểm.</summary>
    public class ScoreCalculatorTests
    {
        private GameBalance balance;
        private ScoreCalculator score;
        private ComboTracker combo;

        [SetUp]
        public void SetUp()
        {
            balance = ScriptableObject.CreateInstance<GameBalance>();
            score = new ScoreCalculator(ScoreRules.FromBalance(balance));
            combo = new ComboTracker(ComboRules.FromBalance(balance));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(balance);

        private void Launch(int times)
        {
            for (var i = 0; i < times; i++) combo.RegisterLaunch();
        }

        [Test]
        public void Fruit_Is10_Enemy_Is25_AtComboOne()
        {
            Assert.AreEqual(10d, score.AddFruit(combo.Multiplier), 0.0001);
            Assert.AreEqual(25d, score.AddEnemyKill(combo.Multiplier), 0.0001);
            Assert.AreEqual(35d, score.Total, 0.0001);
        }

        [Test]
        public void Enemy_UsesComboAtThatMoment()
        {
            Launch(5); // ×1.5
            Assert.AreEqual(37.5d, score.AddEnemyKill(combo.Multiplier), 0.0001);
        }

        [Test]
        public void LaterComboIncrease_DoesNotChangePointsAlreadyAdded()
        {
            Launch(5);
            score.AddFruit(combo.Multiplier); // 15
            Launch(5);                         // combo 10 → ×2.0
            Assert.AreEqual(15d, score.ActionPoints, 0.0001);
        }

        [Test]
        public void FractionalPointsKept_DisplayFloors()
        {
            Launch(5);
            score.AddEnemyKill(combo.Multiplier); // 25 × 1.5 = 37.5
            Assert.AreEqual(37.5d, score.Total, 0.0001);
            Assert.AreEqual(37, score.DisplayScore);
        }

        [Test]
        public void Fruit_AtMultiplier1_9_Is19_NotFloatError18()
        {
            score.AddFruit(1.9f);
            Assert.AreEqual(19d, score.ActionPoints, 0.0001);
            Assert.AreEqual(19, score.DisplayScore);
        }

        [Test]
        public void FruitCoin_GivesNoPoints()
        {
            Launch(10);
            Assert.AreEqual(0d, score.AddFruitCoin(), 0.0001);
            Assert.AreEqual(0, score.DisplayScore);
        }

        [Test]
        public void Height_UsesMaxOnly_AndFloors()
        {
            Assert.IsTrue(score.UpdateHeight(12.7f));
            Assert.AreEqual(12, score.HeightPoints);

            Assert.IsFalse(score.UpdateHeight(5f), "rơi xuống không đổi điểm");
            Assert.AreEqual(12, score.HeightPoints);

            Assert.IsFalse(score.UpdateHeight(12.9f), "vẫn dưới 13 → điểm không đổi");
            Assert.IsTrue(score.UpdateHeight(13.2f));
            Assert.AreEqual(13, score.HeightPoints);
        }

        [Test]
        public void Height_IsNotMultipliedByCombo()
        {
            Launch(10);
            score.UpdateHeight(20f);
            Assert.AreEqual(20, score.DisplayScore);
        }

        [Test]
        public void Total_MatchesGddFormula()
        {
            // (10×1.0 quả + 25×1.5 quái) + 20 điểm độ cao = 67.5 → hiển thị 67
            score.AddFruit(1f);
            score.AddEnemyKill(1.5f);
            score.UpdateHeight(20f);
            Assert.AreEqual(67.5d, score.Total, 0.0001);
            Assert.AreEqual(67, score.DisplayScore);
        }
    }
}
