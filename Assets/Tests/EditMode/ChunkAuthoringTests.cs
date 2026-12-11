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
    /// <summary>Công cụ vẽ chunk: validator báo lỗi đúng ô, chunk hợp lệ qua, ải thử ghép đúng, tài nguyên (palette/marker) có đủ.</summary>
    public class ChunkAuthoringTests
    {
        private ChunkFactory factory;
        private GenerationRules rules;

        [SetUp]
        public void SetUp()
        {
            factory = new ChunkFactory();
            rules = new GenerationRules();
        }

        [TearDown]
        public void TearDown() => factory.Dispose();

        private ChunkDefinition GoodNormal(string id = "Good")
        {
            var c = factory.Make(id, ChunkRole.Normal, 8);
            ChunkFactory.Row(c, 2, -5, -1);
            ChunkFactory.Row(c, 6, 0, 4);
            return c;
        }

        private ChunkAuthoringValidator.Report Check(ChunkDefinition c, IReadOnlyList<ChunkDefinition> pool = null) =>
            ChunkAuthoringValidator.Check(c, rules, null, pool);

        [Test]
        public void Valid_NormalChunk_HasNoIssues()
        {
            var report = Check(GoodNormal());
            Assert.IsTrue(report.Ok, string.Join("\n", report.Issues.Select(i => i.Message)));
        }

        [Test]
        public void ClimbGap_TooBig_ReportsBothPlatformsCells()
        {
            var c = factory.Make("Gap", ChunkRole.Normal, 14);
            ChunkFactory.Row(c, 2, -5, -1);
            ChunkFactory.Row(c, 10, 0, 4); // mặt y=3 và y=11: cách 8 > 5
            var report = Check(c);
            var issue = report.Issues.FirstOrDefault(i => i.Message.Contains("Không leo được"));
            Assert.NotNull(issue);
            CollectionAssert.Contains(issue.Cells, new Vector2Int(-5, 2));
            CollectionAssert.Contains(issue.Cells, new Vector2Int(0, 10));
        }

        [Test]
        public void EntryTooHigh_Reported()
        {
            var c = factory.Make("High", ChunkRole.Normal, 12);
            ChunkFactory.Row(c, 8, -5, 4); // mặt y=9, đáy chunk cách 9
            Assert.IsTrue(Check(c).Issues.Any(i => i.Message.Contains("Điểm vào quá cao")));
        }

        [Test]
        public void MarkerInsideSolid_ReportsCell()
        {
            var c = GoodNormal();
            ChunkFactory.Marker(c, MarkerKind.Enemy, -3, 2); // ô (−3,2) là đất
            var issue = Check(c).Issues.FirstOrDefault(i => i.Message.Contains("trong ô đặc"));
            Assert.NotNull(issue);
            CollectionAssert.Contains(issue.Cells, new Vector2Int(-3, 2));
        }

        [Test]
        public void StartChunk_WithoutPlayerStart_Reported()
        {
            var c = factory.Make("S", ChunkRole.Start, 8);
            ChunkFactory.Row(c, 2, -5, 4);
            Assert.IsTrue(Check(c).Issues.Any(i => i.Message.Contains("PlayerStart")));
        }

        [Test]
        public void Connections_NoNeighbor_Reported_And_Found()
        {
            var c = GoodNormal("A");
            var far = factory.Make("Far", ChunkRole.Normal, 20);
            ChunkFactory.Row(far, 10, -5, 4); // TopGap 9
            Assert.IsTrue(Check(c, new List<ChunkDefinition> { far }).Issues.Any(i => i.Message.Contains("Điểm vào không khớp")));
            Assert.IsFalse(Check(c, new List<ChunkDefinition> { GoodNormal("B") }).Issues.Any(i => i.Message.Contains("không khớp")));
        }

        [Test]
        public void PlayTestLayout_RepeatsChunkBetweenStartAndTop()
        {
            var start = factory.Start();
            var top = factory.Top();
            var chunk = GoodNormal();
            var layout = ChunkPlayTestLayout.Build(chunk, new List<ChunkDefinition> { start, top }, StageType.Hybrid, rules, 0, 7);
            Assert.AreEqual(0, layout.Errors.Count, string.Join(";", layout.Errors));
            Assert.AreEqual(ChunkPlayTestLayout.Repeat, layout.Placements.Count(p => p.Chunk == chunk));
            Assert.AreSame(start, layout.Placements.First().Chunk);
            Assert.AreSame(top, layout.Placements.Last().Chunk);
            Assert.IsNotNull(layout.FirstSpawn(SpawnKind.PlayerStart));
            Assert.IsNotNull(layout.FirstSpawn(SpawnKind.Portal));
        }

        [Test]
        public void PlayTestLayout_NoStartInPool_ReportsError()
        {
            var layout = ChunkPlayTestLayout.Build(GoodNormal(), new List<ChunkDefinition>(), StageType.Hybrid, rules, 0, 1);
            Assert.AreEqual(1, layout.Errors.Count);
        }

        [Test]
        public void MarkerSnap_CentersInCell()
        {
            Assert.AreEqual(new Vector3(2.5f, -1.5f, 0f), ChunkMarkerSnap.Snap(new Vector3(2.9f, -1.2f, 3f)));
        }

        [Test]
        public void BuiltAssets_PalettesAndMarkers_Exist()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            foreach (var biome in catalog.biomes)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(ChunkAuthoringAssets.PalettePath(biome.biomeId)), $"palette {biome.biomeId}");
            foreach (MarkerKind kind in System.Enum.GetValues(typeof(MarkerKind)))
            {
                if (kind == MarkerKind.TutorialZone) continue;
                var prefab = ChunkAuthoringAssets.MarkerPrefab(kind, MarkerAnchor.Surface, null);
                Assert.IsNotNull(prefab, $"marker {kind}");
                Assert.AreEqual(kind, prefab.GetComponent<ChunkMarkerAuthoring>().kind);
            }
            Assert.IsTrue(System.IO.File.Exists(ChunkAuthoringScene.ScenePath));
        }

        [Test]
        public void ExistingStarterChunks_PassAuthoringValidator()
        {
            var pool = AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            foreach (var chunk in pool.chunks)
            {
                var biome = catalog.Get(Mathf.Max(0, chunk.biomeMask == 0 ? 0 : (int)System.Math.Log(chunk.biomeMask & -chunk.biomeMask, 2)));
                var report = ChunkAuthoringValidator.Check(chunk, rules, biome.EnemyBehaviors(), pool.chunks);
                Assert.IsTrue(report.Ok, $"{chunk.Id}: " + string.Join(" | ", report.Issues.Select(i => i.Message)));
            }
        }
    }
}
