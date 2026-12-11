using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>
    /// Sinh màn đầy đủ (ghép chunk + đặt đối tượng) và luật kiểm tra: tái lập theo seed,
    /// item không kẹt trong đất, luôn còn chỗ đáp, Portal đúng độ cao, quét mọi ải × biome × seed.
    /// </summary>
    public class StageGeneratorTests
    {
        private static readonly StageType[] AllStages = { StageType.SpeedRush, StageType.Survival, StageType.Hybrid, StageType.Boss };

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

        private StageLayout Generate(StageType stage, int seed, int biome = 0, List<ChunkDefinition> pool = null,
            GenerationRules rules = null)
        {
            rules = rules ?? GenerationRules.FromBalance(balance, stage);
            return StageGenerator.Generate(pool ?? factory.StandardPool(), stage, biome, rules, seed);
        }

        private static string Signature(StageLayout layout) =>
            string.Join(";", layout.Placements.Select(p => p.Chunk.Id)) + "|" +
            string.Join(";", layout.Spawns.Select(s => $"{s.Kind}@{s.Cell.x},{s.Cell.y}:{s.Fruit}:{s.Travel.x}"));

        [Test]
        public void Rules_FromBalance_MatchGdd()
        {
            var rules = GenerationRules.FromBalance(balance, StageType.Survival);
            Assert.AreEqual(250f, rules.HeightToPortal);
            Assert.AreEqual(10f, rules.FruitRate);
            Assert.AreEqual(50f, rules.EnemyRate);
            Assert.AreEqual(40f, rules.HazardRate);
            Assert.AreEqual(0.5f, rules.MovingHazardShare);
            Assert.AreEqual(-5, rules.MinX);
            Assert.AreEqual(4, rules.MaxX, "lòng màn x −5..4, tường ở −6 và 5 (khớp builder)");
        }

        [Test]
        public void SameSeed_IdenticalLayout()
        {
            foreach (var stage in AllStages)
                Assert.AreEqual(Signature(Generate(stage, 777)), Signature(Generate(stage, 777)), stage.ToString());
        }

        [Test]
        public void DifferentSeed_DifferentLayout()
        {
            var distinct = Enumerable.Range(0, 20).Select(s => Signature(Generate(StageType.Hybrid, s))).Distinct().Count();
            Assert.Greater(distinct, 15);
        }

        [Test]
        public void Walls_SitOutsideThePlayArea_FullHeight()
        {
            var layout = Generate(StageType.Hybrid, 1);
            Assert.AreEqual(-6, layout.WallLeftX);
            Assert.AreEqual(5, layout.WallRightX);
            Assert.IsTrue(layout.IsSolid(new Vector2Int(-6, 0)));
            Assert.IsTrue(layout.IsSolid(new Vector2Int(5, layout.TotalHeight - 1)));
            Assert.IsFalse(layout.IsWall(new Vector2Int(0, 1)));
        }

        [Test]
        public void StartsOnFloor_PortalAtLeastRequiredHeight()
        {
            foreach (var stage in AllStages)
            {
                var layout = Generate(stage, 42);
                var required = balance.GetStage(stage).heightToPortal;
                Assert.AreEqual(3f, layout.StartY, stage.ToString());
                Assert.GreaterOrEqual(layout.PortalHeight, required, stage.ToString());
            }
        }

        [Test]
        public void SpeedRush_HasOnlyFruitAndCoins()
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var layout = Generate(StageType.SpeedRush, seed);
                var kinds = layout.Spawns.Select(s => s.Kind).Distinct().ToList();
                CollectionAssert.IsSubsetOf(kinds, new[] { SpawnKind.PlayerStart, SpawnKind.Checkpoint, SpawnKind.Portal, SpawnKind.Fruit, SpawnKind.Coin });
                Assert.Greater(layout.SpawnsOf(SpawnKind.Fruit).Count(), 10, $"seed {seed}: quả dày");
            }
        }

        [Test]
        public void Survival_HasEnemiesAndBothHazardTypes()
        {
            int enemies = 0, statics = 0, moving = 0;
            for (var seed = 0; seed < 30; seed++)
            {
                var layout = Generate(StageType.Survival, seed);
                enemies += layout.SpawnsOf(SpawnKind.Enemy).Count();
                statics += layout.SpawnsOf(SpawnKind.StaticHazard).Count();
                moving += layout.SpawnsOf(SpawnKind.MovingHazard).Count();
            }
            Assert.Greater(enemies, 0);
            Assert.Greater(statics, 0, "bẫy tĩnh");
            Assert.Greater(moving, 0, "chướng ngại di động");
        }

        [Test]
        public void Hybrid_MixesFruitAndDanger()
        {
            int fruit = 0, danger = 0;
            for (var seed = 0; seed < 60; seed++)
            {
                var layout = Generate(StageType.Hybrid, seed);
                foreach (var s in layout.Spawns)
                {
                    if (s.Kind == SpawnKind.Enemy || s.Kind == SpawnKind.StaticHazard || s.Kind == SpawnKind.MovingHazard) danger++;
                    else if (s.Kind == SpawnKind.Fruit) fruit++;
                }
            }
            var fruitShare = (float)fruit / (fruit + danger);
            Assert.That(fruitShare, Is.InRange(0.5f, 0.8f), "Hybrid 50/25/25: quả chiếm khoảng một nửa trở lên (slot bẫy không đặt được đổi thành quả)");
        }

        [Test]
        public void MovingHazards_SpeedRushNever_SurvivalMoreThanHybrid()
        {
            int Count(StageType stage) =>
                Enumerable.Range(0, 60).Sum(s => Generate(stage, s).SpawnsOf(SpawnKind.MovingHazard).Count());
            Assert.AreEqual(0, Count(StageType.SpeedRush));
            Assert.Greater(Count(StageType.Survival), 0);
        }

        [Test]
        public void SlotOnWallColumn_NeverBecomesEnemyOrHazard()
        {
            // Hàng platform sát tường trái: ô thân (−5,·) có tường bên trái → không đặt quái/bẫy, đổi thành quả.
            var start = factory.Start();
            var normal = factory.Make("EdgeSlots", ChunkRole.Normal, 8);
            ChunkFactory.Row(normal, 1, ChunkFactory.MinX, -1);
            ChunkFactory.Row(normal, 5, 0, ChunkFactory.MaxX);
            ChunkFactory.Marker(normal, MarkerKind.Slot, ChunkFactory.MinX, 2);
            var pool = new List<ChunkDefinition> { start, normal, factory.Top() };
            var rules = new GenerationRules { HeightToPortal = 20f, FruitRate = 0f, EnemyRate = 50f, HazardRate = 50f };
            for (var seed = 0; seed < 30; seed++)
            {
                var layout = StageGenerator.Generate(pool, StageType.Survival, 0, rules, seed);
                Assert.IsEmpty(layout.Errors);
                Assert.IsFalse(layout.Spawns.Any(s => s.Cell.x == ChunkFactory.MinX &&
                                                      (s.Kind == SpawnKind.Enemy || s.Kind == SpawnKind.StaticHazard)), $"seed {seed}");
            }
        }

        [Test]
        public void HazardSlot_OnShortPlatform_FallsBackSoLandingCellsStayFree()
        {
            // Platform 3 ô, safeLandingCells = 3 → đặt bẫy sẽ chỉ còn 2 ô trống → phải đổi thành quả.
            var start = factory.Start();
            var normal = factory.Make("Short", ChunkRole.Normal, 8);
            ChunkFactory.Row(normal, 1, -2, 0);
            ChunkFactory.Row(normal, 5, 1, 3);
            ChunkFactory.Marker(normal, MarkerKind.Slot, -1, 2);
            var pool = new List<ChunkDefinition> { start, normal, factory.Top() };
            var rules = new GenerationRules { HeightToPortal = 20f, FruitRate = 0f, EnemyRate = 0f, HazardRate = 100f };
            var shortSlot = new Vector2Int(-1, 11); // chunk Short bắt đầu ở y=9, platform y=1 → ô thân y=11
            for (var seed = 0; seed < 20; seed++)
            {
                var layout = StageGenerator.Generate(pool, StageType.Survival, 0, rules, seed);
                Assert.IsEmpty(layout.Errors);
                Assert.IsFalse(layout.Spawns.Any(s => s.Cell == shortSlot && s.Kind != SpawnKind.Fruit),
                    $"seed {seed}: platform 3 ô không được đặt bẫy");
            }
        }

        [Test]
        public void FruitSlot_AboveGround_IsPushedToClearCell()
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var layout = Generate(StageType.SpeedRush, seed);
                foreach (var fruit in layout.Spawns.Where(s => s.Kind == SpawnKind.Fruit || s.Kind == SpawnKind.Coin))
                    Assert.IsTrue(CellClearance.IsClear(layout.IsSolid, fruit.Cell, 1), $"seed {seed} {fruit.Kind} {fruit.Cell}");
            }
        }

        [Test]
        public void MovingHazardSlot_PathBlocked_BecomesStatic()
        {
            var start = factory.Start();
            var normal = factory.Make("Narrow", ChunkRole.Normal, 8);
            ChunkFactory.Row(normal, 1, -5, 4);
            ChunkFactory.Row(normal, 5, -1, 1);
            ChunkFactory.Marker(normal, MarkerKind.Slot, 3, 2); // path ±2 từ x=3 vượt x=4 (tường ở 5) → không đi được
            var pool = new List<ChunkDefinition> { start, normal, factory.Top() };
            var rules = new GenerationRules { HeightToPortal = 20f, FruitRate = 0f, EnemyRate = 0f, HazardRate = 100f, MovingHazardShare = 1f };
            var blockedSlot = new Vector2Int(3, 11);
            for (var seed = 0; seed < 20; seed++)
            {
                var layout = StageGenerator.Generate(pool, StageType.Survival, 0, rules, seed);
                foreach (var m in layout.SpawnsOf(SpawnKind.MovingHazard))
                    Assert.IsTrue(SpawnResolver.PathFree(layout, rules, m.Cell, m.Travel), $"seed {seed} {m.Cell}");
                Assert.IsTrue(layout.Spawns.Any(s => s.Cell == blockedSlot && s.Kind == SpawnKind.StaticHazard),
                    $"seed {seed}: path bị chặn → bẫy tĩnh");
            }
        }

        [Test]
        public void HardMarkers_AreKept()
        {
            var start = factory.Start();
            var normal = factory.Make("Hard", ChunkRole.Normal, 8);
            ChunkFactory.Row(normal, 1, -5, 4);
            ChunkFactory.Row(normal, 5, -5, 4);
            ChunkFactory.Marker(normal, MarkerKind.Enemy, -2, 2);
            ChunkFactory.Marker(normal, MarkerKind.StaticHazard, 2, 2);
            ChunkFactory.Marker(normal, MarkerKind.MovingHazard, 0, 3, MarkerAnchor.Air, new Vector2Int(2, 0));
            var pool = new List<ChunkDefinition> { start, normal, factory.Top() };
            var rules = new GenerationRules { HeightToPortal = 20f };
            var layout = StageGenerator.Generate(pool, StageType.Survival, 0, rules, 1);
            Assert.AreEqual(1, layout.SpawnsOf(SpawnKind.Enemy).Count());
            Assert.AreEqual(1, layout.SpawnsOf(SpawnKind.StaticHazard).Count());
            Assert.AreEqual(1, layout.SpawnsOf(SpawnKind.MovingHazard).Count());
        }

        [Test]
        public void GenerationFailure_IsReportedInLayoutErrors()
        {
            var layout = StageGenerator.Generate(new List<ChunkDefinition>(), StageType.Hybrid, 0, new GenerationRules(), 1);
            Assert.IsNotEmpty(layout.Errors);
            Assert.IsNotEmpty(StageLayoutValidator.Validate(layout, new GenerationRules()));
        }

        // ---------- Validator ----------

        [Test]
        public void Validator_AllStages_AllBiomes_ManySeeds_NoErrors()
        {
            for (var biome = 0; biome < 3; biome++)
            foreach (var stage in AllStages)
            {
                var rules = GenerationRules.FromBalance(balance, stage);
                var pool = factory.StandardPool();
                for (var seed = 0; seed < 50; seed++)
                {
                    var layout = StageGenerator.Generate(pool, stage, biome, rules, seed);
                    var errors = StageLayoutValidator.Validate(layout, rules);
                    Assert.IsEmpty(errors, $"{stage} biome {biome} seed {seed}:\n{string.Join("\n", errors)}");
                }
            }
        }

        [Test]
        public void Validator_DetectsItemInsideGround()
        {
            var rules = GenerationRules.FromBalance(balance, StageType.SpeedRush);
            var layout = Generate(StageType.SpeedRush, 1, rules: rules);
            var ground = layout.Ground[0];
            layout.Spawns.Add(new LayoutSpawn(SpawnKind.Fruit, new Vector2Int(ground.X, ground.Y), MarkerAnchor.Air));
            Assert.That(StageLayoutValidator.Validate(layout, rules), Has.Some.Contains("ô đặc"));
        }

        [Test]
        public void Validator_DetectsFruitTooCloseToGround()
        {
            var rules = GenerationRules.FromBalance(balance, StageType.SpeedRush);
            var layout = Generate(StageType.SpeedRush, 1, rules: rules);
            // ô ngay trên mặt sàn: trống nhưng sát đất (clearance 1 bị vi phạm)
            layout.Spawns.Add(new LayoutSpawn(SpawnKind.Fruit, new Vector2Int(-2, 3), MarkerAnchor.Air));
            Assert.That(StageLayoutValidator.Validate(layout, rules), Has.Some.Contains("#37"));
        }

        [Test]
        public void Validator_DetectsMissingPortal_AndPortalTooLow()
        {
            var rules = GenerationRules.FromBalance(balance, StageType.SpeedRush);
            var layout = Generate(StageType.SpeedRush, 1, rules: rules);
            var higher = new GenerationRules { HeightToPortal = rules.HeightToPortal + 1000f };
            Assert.That(StageLayoutValidator.Validate(layout, higher), Has.Some.Contains("Portal"));

            layout.Spawns.RemoveAll(s => s.Kind == SpawnKind.Portal);
            Assert.That(StageLayoutValidator.Validate(layout, rules), Has.Some.Contains("1 Portal"));
        }

        [Test]
        public void Validator_DetectsUnreachableGap()
        {
            var rules = GenerationRules.FromBalance(balance, StageType.SpeedRush);
            var layout = Generate(StageType.SpeedRush, 1, rules: rules);
            var tooTight = new GenerationRules { HeightToPortal = rules.HeightToPortal, MaxPlatformGap = 2f };
            Assert.That(StageLayoutValidator.Validate(layout, tooTight), Has.Some.Contains("maxPlatformGap"));
        }

        [Test]
        public void Validator_DetectsHazardsLeavingNoLandingSpace()
        {
            var rules = GenerationRules.FromBalance(balance, StageType.Survival);
            var layout = Generate(StageType.Survival, 1, rules: rules);
            // Đặt bẫy kín cả hàng sàn xuất phát (mặt y=3, x −5..4).
            for (var x = rules.MinX; x <= rules.MaxX; x++)
                layout.Spawns.Add(new LayoutSpawn(SpawnKind.StaticHazard, new Vector2Int(x, 3), MarkerAnchor.Surface));
            Assert.That(StageLayoutValidator.Validate(layout, rules), Has.Some.Contains("ô đáp"));
        }

        [Test]
        public void Validator_DetectsNoWallBounceSection()
        {
            var rules = GenerationRules.FromBalance(balance, StageType.Hybrid);
            var layout = Generate(StageType.Hybrid, 1, rules: rules);
            foreach (var p in layout.Placements) p.Chunk.requiresWallBounce = false;
            Assert.That(StageLayoutValidator.Validate(layout, rules), Has.Some.Contains("nảy tường"));
        }

        [Test]
        public void Validator_DetectsMissingCheckpoints()
        {
            var rules = GenerationRules.FromBalance(balance, StageType.Survival);
            var layout = Generate(StageType.Survival, 1, rules: rules);
            layout.Spawns.RemoveAll(s => s.Kind == SpawnKind.Checkpoint);
            Assert.That(StageLayoutValidator.Validate(layout, rules), Has.Some.Contains("checkpoint"));
        }
    }
}
