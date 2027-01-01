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
        public void EverySeed_SupplyCoversExpectedDemand_OrKeepsEveryFruit(StageType type)
        {
            var demand = EnergyRules.ExpectedDemand(balance.GetStage(type).heightToPortal, balance);
            var supplies = new float[Seeds];
            var fruitCounts = new int[Seeds];
            var checkpointCounts = new int[Seeds];
            var unskippedCounts = new int[Seeds];
            var mustCover = balance.GetStage(type).fruitFillsEnergy;
            for (var seed = 0; seed < Seeds; seed++)
            {
                var biome = catalog.Get(seed % catalog.Count);
                var rules = GenerationRules.FromBalance(balance, type);
                rules.EnemyBehaviors = biome.EnemyBehaviors();
                var layout = StageGenerator.Generate(pool.chunks, type, seed % catalog.Count, rules, seed);
                Assert.IsEmpty(layout.Errors, $"{type} seed {seed}");

                fruitCounts[seed] = layout.SpawnsOf(SpawnKind.Fruit).Count();
                checkpointCounts[seed] = layout.SpawnsOf(SpawnKind.Checkpoint).Count();
                rules.FruitSkipPercent = 0f;
                unskippedCounts[seed] = StageGenerator.Generate(pool.chunks, type, seed % catalog.Count, rules, seed)
                    .SpawnsOf(SpawnKind.Fruit).Count();
                supplies[seed] = EnergyRules.ExpectedSupply(fruitCounts[seed], checkpointCounts[seed], balance);
            }

            TestContext.WriteLine($"[EnergyBudget] {type}: cần {demand:0}, nguồn min {supplies.Min():0} / tb {supplies.Average():0}; " +
                $"quả {fruitCounts.Min()}–{fruitCounts.Max()} (tb {fruitCounts.Average():0.0}), checkpoint {checkpointCounts.Min()}–{checkpointCounts.Max()}");
            for (var seed = 0; seed < Seeds; seed++)
            {
                if (supplies[seed] >= demand) continue;
                Assert.IsFalse(mustCover, $"{type} seed {seed}: thiếu năng lượng ({supplies[seed]:0} / {demand:0}), {fruitCounts[seed]} quả, {checkpointCounts[seed]} checkpoint");
                Assert.AreEqual(unskippedCounts[seed], fruitCounts[seed], $"{type} seed {seed}: đang thiếu năng lượng thì không được bỏ quả nào");
            }
        }

        [Test]
        public void OnlyStageTwo_FillsFruitForEnergy_InAssetAndDefaults()
        {
            var fresh = UnityEngine.ScriptableObject.CreateInstance<GameBalance>();
            try
            {
                foreach (var b in new[] { balance, fresh })
                foreach (var stage in b.stages)
                    Assert.AreEqual(stage.type == StageType.Survival, stage.fruitFillsEnergy, stage.type.ToString());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fresh);
            }
        }

        private StageLayout Survival(int seed, bool fill, out GenerationRules rules)
        {
            rules = GenerationRules.FromBalance(balance, StageType.Survival);
            rules.EnemyBehaviors = catalog.Get(seed % catalog.Count).EnemyBehaviors();
            rules.FruitFillsEnergy = fill;
            return StageGenerator.Generate(pool.chunks, StageType.Survival, seed % catalog.Count, rules, seed);
        }

        private static string Key(LayoutSpawn s) => $"{s.Kind}@{s.Cell.x},{s.Cell.y}:{s.Fruit}:{s.Travel.x},{s.Travel.y}:{s.Tag}:{s.Behavior}";

        [Test]
        public void StageTwo_Fill_OnlyAddsFruit_StaysValid_AwayFromDanger_SameSeedSameResult()
        {
            for (var seed = 0; seed < Seeds; seed++)
            {
                var plain = Survival(seed, false, out _).Spawns.Select(Key).ToList();
                var filled = Survival(seed, true, out var rules);
                var keys = filled.Spawns.Select(Key).ToList();

                CollectionAssert.AreEqual(plain, keys.Take(plain.Count).ToList(), $"seed {seed}: quái/bẫy/coin/quả cũ phải giữ nguyên");
                CollectionAssert.AreEqual(keys, Survival(seed, true, out _).Spawns.Select(Key).ToList(), $"seed {seed}: cùng seed phải ra như nhau");
                Assert.IsEmpty(StageLayoutValidator.Validate(filled, rules), $"seed {seed}");

                var dangers = filled.Spawns.Where(s => SpawnResolver.IsDanger(s.Kind)).ToList();
                foreach (var fruit in filled.Spawns.Skip(plain.Count))
                {
                    Assert.AreEqual(SpawnKind.Fruit, fruit.Kind, $"seed {seed}");
                    foreach (var d in dangers)
                        Assert.IsFalse(System.Math.Abs(fruit.Cell.x - d.Cell.x) <= d.Travel.x + 1 && System.Math.Abs(fruit.Cell.y - d.Cell.y) <= d.Travel.y + 1,
                            $"seed {seed}: quả thêm {fruit.Cell} sát {d.Kind} {d.Cell}");
                }
            }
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
