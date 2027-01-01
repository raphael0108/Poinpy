using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    public class LaunchEnergyTests
    {
        private GameBalance balance;

        [SetUp]
        public void SetUp() => balance = ScriptableObject.CreateInstance<GameBalance>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(balance);

        [Test]
        public void StartsFull()
        {
            var e = new LaunchEnergy(100);
            Assert.AreEqual(100, e.Current);
            Assert.AreEqual(100, e.Max);
            Assert.AreEqual(1f, e.Ratio);
        }

        [Test]
        public void Spend_ReturnsWhetherFullyPaid_AndNeverGoesBelowZero()
        {
            var e = new LaunchEnergy(12);
            Assert.IsTrue(e.Spend(5));
            Assert.IsTrue(e.Spend(5));
            Assert.AreEqual(2, e.Current);
            Assert.IsFalse(e.Spend(5), "thiếu năng lượng: cú phóng yếu");
            Assert.AreEqual(0, e.Current);
            Assert.IsFalse(e.Spend(5));
            Assert.AreEqual(0, e.Current);
        }

        [Test]
        public void Add_ClampsToMax()
        {
            var e = new LaunchEnergy(100);
            e.Spend(30);
            e.Add(15);
            Assert.AreEqual(85, e.Current);
            e.Add(50);
            Assert.AreEqual(100, e.Current);
            e.Add(-10);
            Assert.AreEqual(100, e.Current, "nạp âm bị bỏ qua");
        }

        [Test]
        public void Fill_And_FillAtLeast()
        {
            var e = new LaunchEnergy(100);
            e.Spend(90);
            e.FillAtLeast(50);
            Assert.AreEqual(50, e.Current);
            e.FillAtLeast(30);
            Assert.AreEqual(50, e.Current, "không bao giờ giảm");
            e.FillAtLeast(500);
            Assert.AreEqual(100, e.Current);
            e.Spend(100);
            e.Fill();
            Assert.AreEqual(100, e.Current);
        }

        [Test]
        public void Changed_FiresOnlyWhenValueChanges()
        {
            var e = new LaunchEnergy(100);
            var count = 0;
            e.Changed += () => count++;
            e.Add(10);
            e.Fill();
            Assert.AreEqual(0, count, "đang đầy");
            e.Spend(5);
            e.Add(5);
            e.Spend(0);
            Assert.AreEqual(2, count);
        }

        [Test]
        public void HeightFactor_HalfOnlyWhenCannotPayALaunch()
        {
            Assert.AreEqual(1f, EnergyRules.HeightFactor(100, balance));
            Assert.AreEqual(1f, EnergyRules.HeightFactor(balance.energyCostPerLaunch, balance));
            Assert.AreEqual(0.5f, EnergyRules.HeightFactor(balance.energyCostPerLaunch - 1, balance));
            Assert.AreEqual(0.5f, EnergyRules.HeightFactor(0, balance));
            Assert.AreEqual(1f, EnergyRules.HeightFactor(0, null), "không có balance thì không phạt");
        }

        [Test]
        public void MaxHeight_ScalesButNeverBelowMinLaunchHeight()
        {
            Assert.AreEqual(7f, EnergyRules.MaxHeight(7f, 1f, 1.5f), 1e-5f);
            Assert.AreEqual(3.5f, EnergyRules.MaxHeight(7f, 0.5f, 1.5f), 1e-5f);
            Assert.AreEqual(1.5f, EnergyRules.MaxHeight(2f, 0.5f, 1.5f), 1e-5f, "sàn minLaunchHeight");
        }

        [Test]
        public void IsLow_And_RespawnFloor_UseBalance()
        {
            var e = new LaunchEnergy(balance.energyMax);
            Assert.IsFalse(EnergyRules.IsLow(e, balance));
            e.Spend(balance.energyMax - Mathf.FloorToInt(balance.energyMax * balance.energyLowWarnRatio));
            Assert.IsTrue(EnergyRules.IsLow(e, balance));
            Assert.AreEqual(50, EnergyRules.RespawnFloor(balance));
        }

        [Test]
        public void Defaults_MatchPlan()
        {
            Assert.AreEqual(100, balance.energyMax);
            Assert.AreEqual(15, balance.energyCostPerLaunch);
            Assert.AreEqual(20, balance.energyPerFruit);
            Assert.AreEqual(25, balance.energyPerCheckpoint);
            Assert.IsTrue(balance.energyRefillOnStageStart);
            Assert.AreEqual(0.5f, balance.energyLowHeightFactor);
            Assert.AreEqual(0.5f, balance.energyRespawnMinRatio);
            Assert.AreEqual(3.5f, balance.energyExpectedClimbPerLaunch);
        }

        [Test]
        public void ShippedAsset_StoresEveryEnergyField()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            Assert.IsNotNull(asset);
            foreach (var field in typeof(GameBalance).GetFields())
            {
                if (!field.Name.StartsWith("energy")) continue;
                Assert.AreEqual(field.GetValue(balance), field.GetValue(asset), field.Name);
            }
        }
    }
}
