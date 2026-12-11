using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Combo (bảng hệ số lấy từ GameBalance mặc định).</summary>
    public class ComboTrackerTests
    {
        private GameBalance balance;
        private ComboTracker combo;

        [SetUp]
        public void SetUp()
        {
            balance = ScriptableObject.CreateInstance<GameBalance>();
            combo = new ComboTracker(ComboRules.FromBalance(balance));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(balance);

        private void Launch(int times)
        {
            for (var i = 0; i < times; i++) combo.RegisterLaunch();
        }

        [TestCase(0, 1.0f)]
        [TestCase(1, 1.0f)]
        [TestCase(4, 1.0f)]
        [TestCase(5, 1.5f)]
        [TestCase(7, 1.7f)]
        [TestCase(10, 2.0f)]
        [TestCase(15, 2.0f)]
        public void Multiplier_FollowsTable(int launches, float expected)
        {
            Launch(launches);
            Assert.AreEqual(expected, combo.Multiplier, 0.0001f);
        }

        [Test]
        public void FirstLaunchCounts()
        {
            combo.RegisterLaunch();
            Assert.AreEqual(1, combo.Count);
        }

        [Test]
        public void Reset_ClearsCountAndMultiplier()
        {
            Launch(7);
            combo.Reset();
            Assert.AreEqual(0, combo.Count);
            Assert.AreEqual(1f, combo.Multiplier, 0.0001f);
        }

        [Test]
        public void Changed_FiresOnLaunchAndReset_NotOnEmptyReset()
        {
            var calls = 0;
            int lastCount = -1;
            float lastMult = 0f;
            combo.Changed += (c, m) => { calls++; lastCount = c; lastMult = m; };

            combo.Reset();
            Assert.AreEqual(0, calls);

            Launch(5);
            Assert.AreEqual(5, calls);
            Assert.AreEqual(5, lastCount);
            Assert.AreEqual(1.5f, lastMult, 0.0001f);

            combo.Reset();
            Assert.AreEqual(6, calls);
            Assert.AreEqual(0, lastCount);
        }
    }
}
