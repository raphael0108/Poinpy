using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    public class SafeStartTests
    {
        private const int Seeds = 50;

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

        private GenerationRules Rules(StageType type, int biome)
        {
            var rules = GenerationRules.FromBalance(balance, type);
            rules.EnemyBehaviors = catalog.Get(biome).EnemyBehaviors();
            return rules;
        }

        private static bool DangerInZone(StageLayout layout, float height) =>
            layout.Spawns.Any(s => SpawnResolver.IsDanger(s.Kind) && s.Cell.y - Mathf.Abs(s.Travel.y) - layout.StartY < height);

        [Test]
        public void Balance_SafeStartHeight_IsEightUnits()
        {
            Assert.AreEqual(8f, balance.safeStartHeight);
            Assert.AreEqual(balance.safeStartHeight, GenerationRules.FromBalance(balance, StageType.Hybrid).SafeStartHeight);
            Assert.AreEqual(0f, TutorialStageLayout.Rules(balance).SafeStartHeight, "Tutorial tự đặt quái/bẫy để dạy, không áp vùng an toàn");
        }

        [TestCase(StageType.SpeedRush)]
        [TestCase(StageType.Survival)]
        [TestCase(StageType.Hybrid)]
        [TestCase(StageType.Boss)]
        public void EverySeedAndBiome_NoTrapOrEnemyInTheSafeStartZone(StageType type)
        {
            var height = balance.safeStartHeight;
            var items = 0;
            for (var biome = 0; biome < catalog.Count; biome++)
            for (var seed = 0; seed < Seeds; seed++)
            {
                var rules = Rules(type, biome);
                var layout = StageGenerator.Generate(pool.chunks, type, biome, rules, seed);
                Assert.IsEmpty(layout.Errors, $"{type} biome {biome} seed {seed}");
                foreach (var s in layout.Spawns)
                {
                    var rise = s.Cell.y - Mathf.Abs(s.Travel.y) - layout.StartY;
                    if (rise >= height) continue;
                    Assert.IsFalse(SpawnResolver.IsDanger(s.Kind), $"{type} biome {biome} seed {seed}: {s.Kind} {s.Cell} cao {rise:0.#}u < {height}u trên điểm xuất phát");
                    if (s.Kind == SpawnKind.Fruit || s.Kind == SpawnKind.Coin) items++;
                }
                Assert.IsEmpty(StageLayoutValidator.Validate(layout, rules), $"{type} biome {biome} seed {seed}");
            }
            Assert.Greater(items, 0, $"{type}: vùng an toàn vẫn có quả/coin");
        }

        [Test]
        public void WithoutTheRule_SomeSeedsWouldSpawnDangerAtTheStart_SoTheRuleIsWhatProtects()
        {
            var height = balance.safeStartHeight;
            var hits = 0;
            for (var stage = 0; stage < balance.stagesPerRun; stage++)
            for (var biome = 0; biome < catalog.Count; biome++)
            for (var seed = 0; seed < Seeds; seed++)
            {
                var rules = Rules((StageType)stage, biome);
                rules.SafeStartHeight = 0f;
                var layout = StageGenerator.Generate(pool.chunks, (StageType)stage, biome, rules, seed);
                if (DangerInZone(layout, height)) hits++;
            }
            Assert.Greater(hits, 0, "không tái hiện được lỗi cũ: chưa ải nào sinh quái/bẫy ở đầu ải khi tắt luật");
        }

        [Test]
        public void Validator_FlagsDangerInsideTheZone()
        {
            var rules = Rules(StageType.Survival, 0);
            rules.SafeStartHeight = 0f;
            for (var seed = 0; seed < Seeds; seed++)
            {
                var layout = StageGenerator.Generate(pool.chunks, StageType.Survival, 0, rules, seed);
                if (!DangerInZone(layout, balance.safeStartHeight)) continue;
                var strict = Rules(StageType.Survival, 0);
                Assert.IsTrue(StageLayoutValidator.Validate(layout, strict).Any(e => e.Contains("vùng an toàn")), $"seed {seed}");
                return;
            }
            Assert.Inconclusive("không có seed nào có quái/bẫy ở đầu ải khi tắt luật");
        }

        [Test]
        public void PlacedMarkers_AndSlots_InTheZone_BecomeFruit_AboveStayDangerous()
        {
            using (var factory = new ChunkFactory())
            {
                var start = factory.Make("SafeStart", ChunkRole.Start, 16);
                ChunkFactory.Row(start, 0, ChunkFactory.MinX, ChunkFactory.MaxX, TileKind.GroundFill);
                ChunkFactory.Row(start, 1, ChunkFactory.MinX, ChunkFactory.MaxX, TileKind.GroundFill);
                ChunkFactory.Row(start, 2, ChunkFactory.MinX, ChunkFactory.MaxX, TileKind.GroundTop);
                ChunkFactory.Row(start, 6, ChunkFactory.MinX, ChunkFactory.MaxX);
                ChunkFactory.Row(start, 12, ChunkFactory.MinX, ChunkFactory.MaxX);
                ChunkFactory.Marker(start, MarkerKind.PlayerStart, -4, 3);
                ChunkFactory.Marker(start, MarkerKind.Enemy, 2, 3);
                ChunkFactory.Marker(start, MarkerKind.StaticHazard, 0, 7);
                ChunkFactory.Marker(start, MarkerKind.MovingHazard, -2, 9, MarkerAnchor.Air, new Vector2Int(1, 0));
                ChunkFactory.Marker(start, MarkerKind.Slot, 3, 7);
                ChunkFactory.Marker(start, MarkerKind.Enemy, 2, 13);
                ChunkFactory.Marker(start, MarkerKind.StaticHazard, -2, 13);

                var layout = new StageLayout { MinX = ChunkFactory.MinX, MaxX = ChunkFactory.MaxX, TotalHeight = start.height };
                layout.Placements.Add(new ChunkPlacement(start, 0));
                foreach (var c in start.cells) layout.AddGround(c.x, c.y, c.kind);
                var rules = new GenerationRules { SafeStartHeight = 8f, FruitRate = 0f, EnemyRate = 50f, HazardRate = 50f };
                SpawnResolver.Resolve(layout, rules, new SeededRandom(3));

                var low = layout.Spawns.Where(s => s.Cell.y - layout.StartY < 8f && s.Kind != SpawnKind.PlayerStart).ToList();
                Assert.IsFalse(low.Any(s => SpawnResolver.IsDanger(s.Kind)), string.Join(", ", low.Select(s => $"{s.Kind}{s.Cell}")));
                Assert.GreaterOrEqual(low.Count(s => s.Kind == SpawnKind.Fruit), 4, "3 marker + 1 slot trong vùng đều thành quả");
                Assert.AreEqual(1, layout.SpawnsOf(SpawnKind.Enemy).Count(), "quái phía trên vùng an toàn giữ nguyên");
                Assert.AreEqual(1, layout.SpawnsOf(SpawnKind.StaticHazard).Count(), "bẫy phía trên vùng an toàn giữ nguyên");
            }
        }
    }
}
