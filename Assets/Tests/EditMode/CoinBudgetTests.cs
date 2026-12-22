using System;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEditor;

namespace Poinpy.Tests
{
    public class CoinBudgetTests
    {
        private const int Seeds = 50;
        private const float FirstGateMinAverage = 6f;
        private const float FirstGateMaxAverage = 8f;
        private const int FirstGateMin = 4;
        private const int SecondGateMin = 10;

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

        private int ExpectedCoins(int runSeed, int stageIndex, out int coins, out int enemies)
        {
            var type = (StageType)stageIndex;
            var biomeIndex = runSeed % catalog.Count;
            var rules = GenerationRules.FromBalance(balance, type);
            rules.EnemyBehaviors = catalog.Get(biomeIndex).EnemyBehaviors();
            var layout = StageGenerator.Generate(pool.chunks, type, biomeIndex, rules, SeededRandom.SubSeed(runSeed, stageIndex));
            Assert.IsEmpty(layout.Errors, $"{type} seed {runSeed}");
            coins = layout.SpawnsOf(SpawnKind.Coin).Count();
            enemies = layout.SpawnsOf(SpawnKind.Enemy).Count();
            return (int)Math.Floor(CoinRules.ExpectedCoins(coins, enemies, balance) + 1e-4);
        }

        private int[] GateCoins(int gate)
        {
            var result = new int[Seeds];
            for (var seed = 0; seed < Seeds; seed++)
            for (var stage = 0; stage < gate; stage++)
                result[seed] += ExpectedCoins(seed, stage, out _, out _);
            return result;
        }

        [TestCase(StageType.SpeedRush)]
        [TestCase(StageType.Survival)]
        [TestCase(StageType.Hybrid)]
        [TestCase(StageType.Boss)]
        public void PerStage_Report(StageType type)
        {
            var expected = new int[Seeds];
            var coins = new int[Seeds];
            var enemies = new int[Seeds];
            for (var seed = 0; seed < Seeds; seed++)
                expected[seed] = ExpectedCoins(seed, (int)type, out coins[seed], out enemies[seed]);
            TestContext.WriteLine($"[CoinBudget] {type}: coin rải {coins.Min()}–{coins.Max()} (tb {coins.Average():0.0}), " +
                $"quái {enemies.Min()}–{enemies.Max()} (tb {enemies.Average():0.0}); nhặt {balance.coinExpectedPickupRatio:P0} → " +
                $"min {expected.Min()} / tb {expected.Average():0.0}");
            Assert.Greater(expected.Average(), 0d, $"{type}: ải nào cũng phải có coin");
        }

        [Test]
        public void FirstGate_AverageSixToEight_MinFour()
        {
            var gate = GateCoins(1);
            TestContext.WriteLine($"[CoinBudget] Cổng 1: min {gate.Min()} / tb {gate.Average():0.0} / max {gate.Max()}");
            Assert.GreaterOrEqual(gate.Average(), FirstGateMinAverage);
            Assert.LessOrEqual(gate.Average(), FirstGateMaxAverage);
            Assert.GreaterOrEqual(gate.Min(), FirstGateMin);
        }

        [Test]
        public void AfterStageTwo_TotalAtLeastTen()
        {
            var gate = GateCoins(2);
            TestContext.WriteLine($"[CoinBudget] Cổng 2 (tổng đã nhặt): min {gate.Min()} / tb {gate.Average():0.0} / max {gate.Max()}");
            Assert.GreaterOrEqual(gate.Min(), SecondGateMin);
        }

        [Test]
        public void FirstGate_AverageAffordsMoreThanTheCheapestBuff()
        {
            var cheapest = balance.buffPrices.Min();
            var second = balance.buffPrices.OrderBy(p => p).Skip(1).First();
            Assert.GreaterOrEqual(GateCoins(1).Average(), cheapest + second, "trung bình mua được 2 thẻ rẻ nhất");
        }

        [Test]
        public void Tutorial_IgnoresStageCoinRate_KeepsExactlyItsOwnCoins()
        {
            Assert.Greater(balance.GetStage(StageType.SpeedRush).coinRate, 0f);
            Assert.AreEqual(0f, TutorialStageLayout.Rules(balance).CoinRate);
        }

        [Test]
        public void CoinRateZero_KeepsTheOldRandomStream()
        {
            var rules = GenerationRules.FromBalance(balance, StageType.Survival);
            rules.CoinRate = 0f;
            var a = new SeededRandom(7);
            var b = new SeededRandom(7);
            Assert.IsFalse(SpawnResolver.RollsCoin(rules, a));
            Assert.AreEqual(b.Value, a.Value);
        }

        [Test]
        public void CoinSlots_NeverTakeLandingCells()
        {
            for (var stage = 0; stage < balance.stagesPerRun; stage++)
            for (var seed = 0; seed < Seeds; seed++)
            {
                var type = (StageType)stage;
                var rules = GenerationRules.FromBalance(balance, type);
                rules.EnemyBehaviors = catalog.Get(seed % catalog.Count).EnemyBehaviors();
                var layout = StageGenerator.Generate(pool.chunks, type, seed % catalog.Count, rules, seed);
                foreach (var coin in layout.SpawnsOf(SpawnKind.Coin))
                {
                    Assert.AreEqual(MarkerAnchor.Air, coin.Anchor, $"{type} seed {seed}");
                    Assert.IsFalse(layout.IsSolid(coin.Cell), $"{type} seed {seed}: coin trong ô đặc {coin.Cell}");
                }
                Assert.IsEmpty(StageLayoutValidator.Validate(layout, rules), $"{type} seed {seed}");
            }
        }
    }
}
