using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Tests
{
    /// <summary>StageBuilder dựng ải từ layout (chunk thật + biome thật): tilemap đủ ô, collider bake ngay, Clear sạch, chữ ký tái lập.</summary>
    public class StageBuilderTests
    {
        private GameObject host;
        private StageBuilder builder;
        private BiomeCatalog catalog;
        private ChunkPool pool;
        private GameBalance balance;

        [SetUp]
        public void SetUp()
        {
            catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            pool = AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);
            balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            Assert.IsNotNull(catalog, "chạy Poinpy/Build/Run Data");
            Assert.IsNotNull(pool, "chạy Poinpy/Build/Starter Chunks");

            host = new GameObject("StageBuilderTest");
            builder = host.AddComponent<StageBuilder>();
            builder.Configure(new StagePrefabs
            {
                fruits = new[] { "Strawberry", "Grape", "Orange", "Watermelon" }
                    .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{GameplayPrefabBuilder.PrefabDir}/Fruit_{n}.prefab")).ToArray(),
                fruitCoin = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.FruitCoinPrefab),
                checkpoint = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.CheckpointPrefab),
            }, AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(GameplayPrefabBuilder.WallMaterial));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(host);

        private StageLayout Layout(StageType stage, int seed, out GenerationRules rules)
        {
            rules = GenerationRules.FromBalance(balance, stage);
            return StageGenerator.Generate(pool.chunks, stage, 0, rules, seed);
        }

        [Test]
        public void Build_Garden_DrawsEveryGroundCell_AndShiftsStartToZero()
        {
            var layout = Layout(StageType.Hybrid, 123, out _);
            var result = builder.Build(layout, catalog.biomes[0]);

            var ground = builder.Root.GetComponentsInChildren<Tilemap>().Single(t => t.name == "Ground");
            var count = 0;
            foreach (var pos in ground.cellBounds.allPositionsWithin)
                if (ground.HasTile(pos)) count++;
            Assert.AreEqual(layout.Ground.Count, count);
            Assert.AreEqual(0f, result.PlayerStart.y, 1e-3f);
            Assert.AreEqual(layout.PortalHeight, result.PortalPosition.y, 1.1f);
            Assert.AreEqual(layout.SpawnsOf(SpawnKind.Checkpoint).Count(), result.Checkpoints.Count);
        }

        [Test]
        public void Build_BakesCollidersImmediately_GroundOneWay_WallsSolid()
        {
            builder.Build(Layout(StageType.Survival, 7, out _), catalog.biomes[0]);

            var maps = builder.Root.GetComponentsInChildren<Tilemap>();
            var ground = maps.Single(t => t.name == "Ground");
            var walls = maps.Single(t => t.name == "Walls");
            Assert.Greater(ground.GetComponent<CompositeCollider2D>().shapeCount, 0);
            Assert.Greater(walls.GetComponent<CompositeCollider2D>().shapeCount, 0);
            Assert.IsTrue(ground.GetComponent<PlatformEffector2D>().useOneWay);
            Assert.IsNull(walls.GetComponent<PlatformEffector2D>());
            Assert.AreEqual(LayerMask.NameToLayer(StageBuilder.GroundLayerName), ground.gameObject.layer);
            Assert.AreEqual(LayerMask.NameToLayer(StageBuilder.WallLayerName), walls.gameObject.layer);
        }

        [Test]
        public void Build_Walls_CoverFullHeightOnBothSides()
        {
            var layout = Layout(StageType.SpeedRush, 5, out _);
            builder.Build(layout, catalog.biomes[0]);
            var walls = builder.Root.GetComponentsInChildren<Tilemap>().Single(t => t.name == "Walls");

            for (var y = 0; y < layout.TotalHeight; y++)
            {
                Assert.IsTrue(walls.HasTile(new Vector3Int(layout.WallLeftX, y, 0)), $"trái y={y}");
                Assert.IsTrue(walls.HasTile(new Vector3Int(layout.WallRightX, y, 0)), $"phải y={y}");
            }
        }

        [Test]
        public void Build_AppliesBiomeTint()
        {
            builder.Build(Layout(StageType.Hybrid, 1, out _), catalog.biomes[1]);
            var ground = builder.Root.GetComponentsInChildren<Tilemap>().Single(t => t.name == "Ground");
            Assert.AreEqual(catalog.biomes[1].tiles.tint, ground.color);
        }

        [Test]
        public void Build_Twice_ReplacesOldStage()
        {
            builder.Build(Layout(StageType.Hybrid, 1, out _), catalog.biomes[0]);
            builder.Build(Layout(StageType.Hybrid, 2, out _), catalog.biomes[0]);
            Assert.AreEqual(1, host.transform.childCount);
            builder.Clear();
            Assert.AreEqual(0, host.transform.childCount);
        }

        [Test]
        public void Signature_SameSeedSame_DifferentSeedDiffers_AllStagesStable()
        {
            foreach (StageType stage in System.Enum.GetValues(typeof(StageType)))
            {
                Assert.AreEqual(StageSignature.Of(Layout(stage, 123, out _)), StageSignature.Of(Layout(stage, 123, out _)), stage.ToString());
            }
            Assert.AreNotEqual(StageSignature.Of(Layout(StageType.Hybrid, 123, out _)), StageSignature.Of(Layout(StageType.Hybrid, 124, out _)));
        }
    }
}
