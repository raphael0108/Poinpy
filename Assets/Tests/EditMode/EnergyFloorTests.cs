using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    public class EnergyFloorTests
    {
        private const int Seeds = 300;
        private static readonly StageType[] AllStages = { StageType.SpeedRush, StageType.Survival, StageType.Hybrid, StageType.Boss };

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

        private StageLayout Generate(StageType type, int seed, bool floor, float? skipPercent = null)
        {
            var rules = GenerationRules.FromBalance(balance, type);
            rules.EnemyBehaviors = catalog.Get(seed % catalog.Count).EnemyBehaviors();
            if (!floor) rules.EnergyFloorBalance = null;
            if (skipPercent.HasValue) rules.FruitSkipPercent = skipPercent.Value;
            var layout = StageGenerator.Generate(pool.chunks, type, seed % catalog.Count, rules, seed);
            Assert.IsEmpty(layout.Errors, $"{type} seed {seed}");
            return layout;
        }

        private static string Key(LayoutSpawn s) =>
            $"{s.Kind}@{s.Cell.x},{s.Cell.y}:{s.Anchor}:{s.Position.x:0.###},{s.Position.y:0.###}:{s.Fruit}:{s.Travel.x},{s.Travel.y}:{s.Tag}:{s.Behavior}";

        private static int Count(StageLayout layout, SpawnKind kind) => layout.SpawnsOf(kind).Count();

        [Test]
        public void FromBalance_SetsFloor_ManualAndTutorial_DoNot()
        {
            Assert.AreSame(balance, GenerationRules.FromBalance(balance, StageType.Survival).EnergyFloorBalance);
            Assert.IsNull(new GenerationRules().EnergyFloorBalance);
            Assert.IsNull(TutorialStageLayout.Rules(balance).EnergyFloorBalance);
        }

        [Test]
        public void MinFruits_IsSmallestCountMeetingDemand()
        {
            foreach (var type in AllStages)
            foreach (var ratio in new[] { 0.8f, 1f })
            for (var checkpoints = 0; checkpoints <= 5; checkpoints++)
            {
                var height = balance.GetStage(type).heightToPortal;
                var demand = EnergyRules.ExpectedDemand(height, balance) * ratio;
                var min = EnergyRules.MinFruits(height, checkpoints, 1000, balance, ratio);
                Assert.GreaterOrEqual(EnergyRules.ExpectedSupply(min, checkpoints, balance), demand, $"{type} cp {checkpoints}");
                if (min > 0)
                    Assert.Less(EnergyRules.ExpectedSupply(min - 1, checkpoints, balance), demand, $"{type} cp {checkpoints}");
            }
            Assert.AreEqual(3, EnergyRules.MinFruits(10000f, 0, 2, balance), "không đủ dù giữ hết → maxFruits + 1");
        }

        [Test]
        public void SkipFruits_CappedByMaxSkip_NoTwoInARow()
        {
            for (var cap = 0; cap <= 12; cap++)
            for (var seed = 0; seed < 20; seed++)
            {
                var layout = new StageLayout();
                var candidates = new List<LayoutSpawn>();
                for (var y = 0; y < 25; y++)
                {
                    var spawn = new LayoutSpawn(SpawnKind.Fruit, new Vector2Int(0, y), MarkerAnchor.Air);
                    layout.Spawns.Add(spawn);
                    candidates.Add(spawn);
                }
                SpawnResolver.SkipFruits(layout, candidates, 50f, new SeededRandom(seed), cap);
                var kept = new HashSet<int>(layout.Spawns.Select(s => s.Cell.y));
                Assert.LessOrEqual(25 - kept.Count, cap, $"cap {cap} seed {seed}");
                for (var y = 1; y < 25; y++)
                    Assert.IsFalse(!kept.Contains(y - 1) && !kept.Contains(y), $"cap {cap} seed {seed}: bỏ liền y {y - 1}–{y}");
            }
        }

        [Test]
        public void ThreeHundredSeeds_FloorKeepsEnoughFruit_OtherwiseSameAsOldSkip()
        {
            var table = new StringBuilder("[EnergyFloor] ải | quả tb/min/max | chạm sàn | dưới sàn từ đầu | nguồn min / cần\n");
            foreach (var type in AllStages)
            {
                var demand = EnergyRules.ExpectedDemand(balance.GetStage(type).heightToPortal, balance);
                var counts = new int[Seeds];
                var minSupply = float.PositiveInfinity;
                var touched = 0;
                var belowFromStart = new List<int>();
                for (var seed = 0; seed < Seeds; seed++)
                {
                    var withFloor = Generate(type, seed, true);
                    var old = Generate(type, seed, false);
                    var full = Generate(type, seed, true, 0f);

                    var checkpoints = Count(full, SpawnKind.Checkpoint);
                    var total = Count(full, SpawnKind.Fruit);
                    var min = EnergyRules.MinFruits(balance.GetStage(type).heightToPortal, checkpoints, total, balance);
                    var kept = Count(withFloor, SpawnKind.Fruit);
                    counts[seed] = kept;
                    minSupply = Mathf.Min(minSupply, EnergyRules.ExpectedSupply(kept, Count(withFloor, SpawnKind.Checkpoint), balance));

                    CollectionAssert.AreEqual(old.Spawns.Where(s => s.Kind != SpawnKind.Fruit).Select(Key).ToList(),
                        withFloor.Spawns.Where(s => s.Kind != SpawnKind.Fruit).Select(Key).ToList(), $"{type} seed {seed}: chỉ quả được đổi");
                    Assert.IsTrue(new HashSet<string>(withFloor.SpawnsOf(SpawnKind.Fruit).Select(Key))
                        .IsSubsetOf(full.SpawnsOf(SpawnKind.Fruit).Select(Key)), $"{type} seed {seed}: quả còn lại phải đúng chỗ cũ");

                    if (total < min)
                    {
                        belowFromStart.Add(seed);
                        Assert.AreEqual(total, kept, $"{type} seed {seed}: dưới sàn từ đầu thì không bỏ quả");
                    }
                    else if (Count(old, SpawnKind.Fruit) < min)
                    {
                        touched++;
                        Assert.GreaterOrEqual(kept, min, $"{type} seed {seed}: còn {kept} quả, tối thiểu {min}");
                    }
                    else
                    {
                        CollectionAssert.AreEqual(old.Spawns.Select(Key).ToList(), withFloor.Spawns.Select(Key).ToList(),
                            $"{type} seed {seed}: không chạm sàn phải y như thuật toán cũ");
                    }
                }

                table.AppendLine($"{type} | {counts.Average():0.0}/{counts.Min()}/{counts.Max()} | {touched * 100f / Seeds:0.0}% ({touched}) | " +
                    $"{belowFromStart.Count}{(belowFromStart.Count > 0 ? " [seed " + string.Join(",", belowFromStart) + "]" : "")} | {minSupply:0} / {demand:0}");
            }
            TestContext.WriteLine(table.ToString());
        }
    }
}
