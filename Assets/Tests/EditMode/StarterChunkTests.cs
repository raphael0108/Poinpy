using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Chunks;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>
    /// Bộ chunk khởi đầu (mô tả bằng code): hợp lệ, sinh được mọi ải × biome × 50 seed qua <see cref="StageLayoutValidator"/>,
    /// và round-trip prefab → Bake giữ nguyên dữ liệu.
    /// </summary>
    public class StarterChunkTests
    {
        private static readonly StageType[] AllStages = { StageType.SpeedRush, StageType.Survival, StageType.Hybrid, StageType.Boss };

        private List<ChunkDefinition> library;
        private GameBalance balance;

        [SetUp]
        public void SetUp()
        {
            library = StarterChunkLibrary.Build();
            balance = ScriptableObject.CreateInstance<GameBalance>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var c in library) Object.DestroyImmediate(c);
            Object.DestroyImmediate(balance);
        }

        [Test]
        public void Library_HasNineteenValidChunks_UniqueIds()
        {
            Assert.AreEqual(19, library.Count);
            Assert.AreEqual(library.Count, library.Select(c => c.Id).Distinct().Count());
            foreach (var chunk in library)
                CollectionAssert.IsEmpty(chunk.Validate(-5, 4), chunk.Id);
        }

        [Test]
        public void MovingHazardChunks_ExistAndNeverUsedInSpeedRush()
        {
            var withMoving = library.Where(c => c.markers.Any(m => m.kind == MarkerKind.MovingHazard)).ToList();
            Assert.GreaterOrEqual(withMoving.Count, 2);
            foreach (var c in withMoving) Assert.IsFalse(c.stageMask.Includes(StageType.SpeedRush), c.Id);

            var rules = GenerationRules.FromBalance(balance, StageType.SpeedRush);
            for (var seed = 0; seed < 50; seed++)
            {
                var layout = StageGenerator.Generate(library, StageType.SpeedRush, 0, rules, seed);
                Assert.IsFalse(layout.Spawns.Any(s => s.Kind == SpawnKind.MovingHazard || s.Kind == SpawnKind.StaticHazard), $"seed {seed}");
            }
        }

        [Test]
        public void Library_CoversEveryRole_AndWallBounce()
        {
            foreach (ChunkRole role in System.Enum.GetValues(typeof(ChunkRole)))
                Assert.IsTrue(library.Any(c => c.role == role), role.ToString());
            Assert.GreaterOrEqual(library.Count(c => c.requiresWallBounce), 2);
        }

        [Test]
        public void Library_EveryStageBiomeSeed_PassesValidator()
        {
            var failures = new List<string>();
            foreach (var stage in AllStages)
            {
                var rules = GenerationRules.FromBalance(balance, stage);
                for (var biome = 0; biome < 3; biome++)
                for (var seed = 0; seed < 50; seed++)
                {
                    var layout = StageGenerator.Generate(library, stage, biome, rules, seed);
                    failures.AddRange(StageLayoutValidator.Validate(layout, rules));
                }
            }
            CollectionAssert.IsEmpty(failures.Take(10).ToList(), $"{failures.Count} lỗi; 10 đầu");
        }

        [Test]
        public void BakedAssets_EveryStageBiomeSeed_PassValidator()
        {
            var pool = AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);
            Assert.IsNotNull(pool, "chạy Poinpy/Build/Starter Chunks");
            Assert.GreaterOrEqual(pool.chunks.Count, 19);

            var failures = new List<string>();
            foreach (var stage in AllStages)
            {
                var rules = GenerationRules.FromBalance(balance, stage);
                for (var biome = 0; biome < 3; biome++)
                for (var seed = 0; seed < 50; seed++)
                {
                    var layout = StageGenerator.Generate(pool.chunks, stage, biome, rules, seed);
                    failures.AddRange(StageLayoutValidator.Validate(layout, rules));
                }
            }
            CollectionAssert.IsEmpty(failures.Take(10).ToList(), $"{failures.Count} lỗi; 10 đầu");
        }

        [Test]
        public void PrefabRoundTrip_KeepsCellsAndMarkers()
        {
            const string path = "Assets/_Project/Prefabs/Chunks/__roundtrip_test.prefab";
            System.IO.Directory.CreateDirectory("Assets/_Project/Prefabs/Chunks");
            var source = library.Single(c => c.Id == "W_Right");
            try
            {
                StarterChunkBuilder.WritePrefab(source, path);
                var root = PrefabUtility.LoadPrefabContents(path);
                var read = ScriptableObject.CreateInstance<ChunkDefinition>();
                try
                {
                    CollectionAssert.IsEmpty(ChunkBaker.Read(root, read));
                    Assert.AreEqual(source.role, read.role);
                    Assert.AreEqual(source.height, read.height);
                    Assert.AreEqual(source.requiresWallBounce, read.requiresWallBounce);
                    CollectionAssert.AreEquivalent(source.cells, read.cells);
                    CollectionAssert.AreEquivalent(source.markers, read.markers);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                    Object.DestroyImmediate(read);
                }
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }
    }
}
