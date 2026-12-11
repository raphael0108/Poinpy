using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Flower (đứng yên, Khu Vườn) và Bird (bay, Băng Tuyết) – luật sinh map không tạo chỗ bất khả thi.</summary>
    public class EnemyBehaviorTests
    {
        private static readonly EnemyBehavior[] Garden = { EnemyBehavior.Patrol, EnemyBehavior.Patrol, EnemyBehavior.Stationary };
        private static readonly EnemyBehavior[] Ice = { EnemyBehavior.Flyer, EnemyBehavior.Flyer, EnemyBehavior.Flyer };

        private ChunkFactory factory;
        private GameBalance balance;

        [SetUp]
        public void SetUp()
        {
            factory = new ChunkFactory();
            balance = ScriptableObject.CreateInstance<GameBalance>();
        }

        [TearDown]
        public void TearDown()
        {
            factory.Dispose();
            Object.DestroyImmediate(balance);
        }

        /// <summary>Sàn + một platform dài <paramref name="platformCells"/> ô (mặt y=5, thân quái ở y=6) trong lòng màn x −5..4.</summary>
        private static StageLayout TightLayout(int platformCells, int tag, out LayoutSpawn enemy)
        {
            var layout = new StageLayout { MinX = -5, MaxX = 4, TotalHeight = 12 };
            for (var x = -5; x <= 4; x++) layout.AddGround(x, 0, TileKind.GroundTop);
            for (var x = 0; x < platformCells; x++) layout.AddGround(-2 + x, 5, TileKind.Platform);
            enemy = new LayoutSpawn(SpawnKind.Enemy, new Vector2Int(-2, 6), MarkerAnchor.Surface) { Tag = tag };
            layout.Spawns.Add(enemy);
            return layout;
        }

        [Test]
        public void Balance_Defaults_AreSet()
        {
            Assert.Greater(balance.birdSpeed, balance.flyerSpeed, "Bird nhanh hơn Bat.");
            Assert.Less(balance.birdWaveAmplitude, balance.flyerWaveAmplitude, "Bird lượn nông hơn Bat.");
            var rules = GenerationRules.FromBalance(balance, StageType.Survival);
            Assert.AreEqual(balance.stationaryExtraLandingCells, rules.StationaryExtraLandingCells);
            Assert.GreaterOrEqual(rules.StationaryExtraLandingCells, 1);
        }

        [Test]
        public void RequiredFreeCells_StationaryNeedsMore()
        {
            var rules = new GenerationRules { SafeLandingCells = 3, StationaryExtraLandingCells = 1 };
            Assert.AreEqual(3, EnemyRules.RequiredFreeCells(EnemyBehavior.Patrol, rules));
            Assert.AreEqual(3, EnemyRules.RequiredFreeCells(EnemyBehavior.Flyer, rules));
            Assert.AreEqual(4, EnemyRules.RequiredFreeCells(EnemyBehavior.Stationary, rules));
        }

        [Test]
        public void IndexFor_UsesTagOrCellHash()
        {
            var tagged = new LayoutSpawn(SpawnKind.Enemy, new Vector2Int(3, 9), MarkerAnchor.Surface) { Tag = 5 };
            Assert.AreEqual(1, EnemyRules.IndexFor(tagged, 3), "Tag 5 → (5−1) % 3.");
            var hashed = new LayoutSpawn(SpawnKind.Enemy, new Vector2Int(-4, 7), MarkerAnchor.Surface);
            Assert.AreEqual((((-4 * 31 + 7) % 3) + 3) % 3, EnemyRules.IndexFor(hashed, 3), "Cùng công thức StageBuilder.Pick.");
        }

        [Test]
        public void Assign_WithoutBehaviors_ChangesNothing()
        {
            var layout = TightLayout(4, 0, out var enemy);
            EnemyRules.Assign(layout, new GenerationRules());
            Assert.AreEqual(0, enemy.Tag);
            Assert.AreEqual(EnemyBehavior.Patrol, enemy.Behavior);
        }

        [Test]
        public void Assign_StationaryOnTightPlatform_IsSwappedForAnotherEnemy()
        {
            var layout = TightLayout(4, 3, out var enemy); // Tag 3 = Flower; platform 4 ô − 1 = 3 ô trống < 4
            var rules = new GenerationRules { EnemyBehaviors = Garden };
            EnemyRules.Assign(layout, rules);
            Assert.AreEqual(EnemyBehavior.Patrol, enemy.Behavior, "Chỗ chật → đổi sang quái đi tuần.");
            Assert.AreNotEqual(3, enemy.Tag);
            Assert.IsFalse(StageLayoutValidator.Validate(layout, rules).Any(e => e.Contains("quái đứng yên")));
        }

        [Test]
        public void Assign_StationaryOnRoomyPlatform_IsKept()
        {
            var layout = TightLayout(6, 3, out var enemy); // 6 − 1 = 5 ô trống ≥ 4
            EnemyRules.Assign(layout, new GenerationRules { EnemyBehaviors = Garden });
            Assert.AreEqual(EnemyBehavior.Stationary, enemy.Behavior);
            Assert.AreEqual(3, enemy.Tag);
        }

        [Test]
        public void Assign_OnlyStationaryAvailable_OnTightPlatform_RemovesEnemy()
        {
            var layout = TightLayout(4, 1, out var enemy);
            EnemyRules.Assign(layout, new GenerationRules { EnemyBehaviors = new[] { EnemyBehavior.Stationary } });
            CollectionAssert.DoesNotContain(layout.Spawns, enemy);
        }

        [Test]
        public void Validator_FlagsStationaryEnemyOnTightPlatform()
        {
            var layout = TightLayout(4, 3, out var enemy);
            enemy.Behavior = EnemyBehavior.Stationary;
            var errors = StageLayoutValidator.Validate(layout, new GenerationRules());
            Assert.IsTrue(errors.Any(e => e.Contains("quái đứng yên")), string.Join("\n", errors));
        }

        [Test]
        public void Generator_AllStages_GardenAndIce_NoErrors_EveryStationaryHasRoom()
        {
            var flowers = 0;
            foreach (var behaviors in new[] { Garden, Ice })
            foreach (var stage in new[] { StageType.SpeedRush, StageType.Survival, StageType.Hybrid, StageType.Boss })
            {
                var rules = GenerationRules.FromBalance(balance, stage);
                rules.EnemyBehaviors = behaviors;
                for (var seed = 0; seed < 60; seed++)
                {
                    var layout = StageGenerator.Generate(factory.StandardPool(), stage, 0, rules, seed);
                    Assert.IsEmpty(layout.Errors, $"{stage} seed {seed}");
                    var errors = StageLayoutValidator.Validate(layout, rules);
                    Assert.IsEmpty(errors, $"{stage} seed {seed}: {string.Join("; ", errors)}");
                    foreach (var enemy in layout.SpawnsOf(SpawnKind.Enemy))
                    {
                        Assert.Greater(enemy.Tag, 0, "Mọi quái đã được gán kiểu.");
                        Assert.AreEqual(behaviors[enemy.Tag - 1], enemy.Behavior);
                        if (enemy.Behavior == EnemyBehavior.Stationary) flowers++;
                    }
                }
            }
            Assert.Greater(flowers, 0, "Khu Vườn phải sinh ra Flower ở đâu đó.");
        }

        [Test]
        public void Generator_SameSeed_SameEnemyKinds()
        {
            var rules = GenerationRules.FromBalance(balance, StageType.Survival);
            rules.EnemyBehaviors = Garden;
            string Kinds(StageLayout l) => string.Join(",", l.SpawnsOf(SpawnKind.Enemy).Select(s => $"{s.Cell.x}/{s.Cell.y}:{s.Tag}"));
            var a = StageGenerator.Generate(factory.StandardPool(), StageType.Survival, 0, rules, 7);
            var b = StageGenerator.Generate(factory.StandardPool(), StageType.Survival, 0, rules, 7);
            Assert.AreEqual(Kinds(a), Kinds(b));
        }
    }
}
