using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEditor;

namespace Poinpy.Tests
{
    public class EnergyBudgetTests
    {
        private const int Seeds = 300;

        private GameBalance balance;
        private ChunkPool pool;
        private BiomeCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            pool = AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);
            catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            Assert.IsNotNull(balance);
            Assert.IsNotNull(pool, "chạy Poinpy/Build/Starter Chunks");
            Assert.IsNotNull(catalog, "chạy Poinpy/Build/Run Data");
        }

        [TestCase(StageType.SpeedRush)]
        [TestCase(StageType.Survival)]
        [TestCase(StageType.Hybrid)]
        [TestCase(StageType.Boss)]
        public void EverySeed_SupplyCoversExpectedDemand(StageType type)
        {
            var demand = EnergyRules.ExpectedDemand(balance.GetStage(type).heightToPortal, balance);
            var supplies = new float[Seeds];
            var fruitCounts = new int[Seeds];
            var checkpointCounts = new int[Seeds];
            for (var seed = 0; seed < Seeds; seed++)
            {
                var biome = catalog.Get(seed % catalog.Count);
                var rules = GenerationRules.FromBalance(balance, type);
                rules.EnemyBehaviors = biome.EnemyBehaviors();
                var layout = StageGenerator.Generate(pool.chunks, type, seed % catalog.Count, rules, seed);
                Assert.IsEmpty(layout.Errors, $"{type} seed {seed}");

                fruitCounts[seed] = layout.SpawnsOf(SpawnKind.Fruit).Count();
                checkpointCounts[seed] = layout.SpawnsOf(SpawnKind.Checkpoint).Count();
                supplies[seed] = EnergyRules.ExpectedSupply(fruitCounts[seed], checkpointCounts[seed], balance);
            }

            TestContext.WriteLine($"[EnergyBudget] {type}: cần {demand:0}, nguồn min {supplies.Min():0} / tb {supplies.Average():0}; " +
                $"quả {fruitCounts.Min()}–{fruitCounts.Max()} (tb {fruitCounts.Average():0.0}), checkpoint {checkpointCounts.Min()}–{checkpointCounts.Max()}");
            for (var seed = 0; seed < Seeds; seed++)
                Assert.GreaterOrEqual(supplies[seed], demand,
                    $"{type} seed {seed}: {fruitCounts[seed]} quả, {checkpointCounts[seed]} checkpoint");
        }

        [Test]
        public void TwoHalfHeightLaunches_StillClearTheWidestGap()
        {
            var weak = EnergyRules.MaxHeight(balance.maxLaunchHeight, balance.energyLowHeightFactor, balance.minLaunchHeight);
            Assert.GreaterOrEqual(balance.maxLaunches * weak, balance.maxPlatformGap,
                "hết năng lượng vẫn luôn leo được bằng đủ lượt phóng");
            Assert.GreaterOrEqual(2f * balance.energyLowHeightFactor * balance.maxLaunchHeight, balance.maxPlatformGap);
        }

        [Test]
        public void StageTwo_HasMoreFruit_PerQ3()
        {
            var stage = balance.GetStage(StageType.Survival);
            Assert.AreEqual(20f, stage.fruitRate);
            Assert.AreEqual(52f, stage.enemyRate);
            Assert.AreEqual(28f, stage.hazardRate);
        }
    }
}
