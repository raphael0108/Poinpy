using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;

namespace Poinpy.Tests
{
    /// <summary>Ghép chunk thành một ải: thứ tự, gap, checkpoint, nảy tường, tái lập theo seed.</summary>
    public class ChunkSequencerTests
    {
        private ChunkFactory factory;

        [SetUp]
        public void SetUp() => factory = new ChunkFactory();

        [TearDown]
        public void TearDown() => factory.Dispose();

        private static GenerationRules Rules(float height) => new GenerationRules { HeightToPortal = height };

        private ChunkSequencer.Result Build(float height, int seed, StageType stage = StageType.Hybrid, int biome = 0,
            System.Collections.Generic.IReadOnlyList<ChunkDefinition> pool = null) =>
            ChunkSequencer.Build(pool ?? factory.StandardPool(), stage, biome, Rules(height), new SeededRandom(seed));

        [TestCase(150f)]
        [TestCase(250f)]
        [TestCase(300f)]
        public void StartsWithStart_EndsWithTop_ReachesPortalHeight(float height)
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var r = Build(height, seed);
                Assert.IsTrue(r.Succeeded, string.Join("\n", r.Errors));
                Assert.AreEqual(ChunkRole.Start, r.Placements.First().Chunk.role);
                Assert.AreEqual(ChunkRole.Top, r.Placements.Last().Chunk.role);
                Assert.AreEqual(1, r.Placements.Count(p => p.Chunk.role == ChunkRole.Start));
                Assert.AreEqual(1, r.Placements.Count(p => p.Chunk.role == ChunkRole.Top));

                var top = r.Placements.Last();
                top.Chunk.TryGetMarker(MarkerKind.Portal, out var portal);
                var portalHeight = top.OriginY + portal.cell.y - r.StartY;
                Assert.GreaterOrEqual(portalHeight, height, $"seed {seed}");
                Assert.Less(portalHeight, height + 20, $"seed {seed}: Portal không vượt quá nhiều");
            }
        }

        [Test]
        public void Placements_StackWithoutOverlap_TotalHeightIsSum()
        {
            var r = Build(150f, 5);
            var cursor = 0;
            foreach (var p in r.Placements)
            {
                Assert.AreEqual(cursor, p.OriginY);
                cursor += p.Chunk.height;
            }
            Assert.AreEqual(cursor, r.TotalHeight);
        }

        [Test]
        public void AdjacentChunks_AlwaysClimbableWithinMaxPlatformGap()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var r = Build(300f, seed);
                for (var i = 1; i < r.Placements.Count; i++)
                {
                    var gap = r.Placements[i - 1].Chunk.TopGap + r.Placements[i].Chunk.BottomGap;
                    Assert.LessOrEqual(gap, 5f, $"seed {seed}, {r.Placements[i - 1].Chunk.Id} → {r.Placements[i].Chunk.Id}");
                }
            }
        }

        [Test]
        public void SameSeed_SameLayout_DifferentSeed_Differs()
        {
            string Signature(ChunkSequencer.Result r) => string.Join(",", r.Placements.Select(p => p.Chunk.Id));
            Assert.AreEqual(Signature(Build(300f, 123)), Signature(Build(300f, 123)));

            var signatures = Enumerable.Range(0, 20).Select(s => Signature(Build(300f, s))).Distinct().Count();
            Assert.Greater(signatures, 10, "các seed khác nhau cho màn khác nhau");
        }

        [Test]
        public void NoChunkRepeatsImmediately()
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var r = Build(300f, seed);
                for (var i = 1; i < r.Placements.Count; i++)
                    Assert.AreNotSame(r.Placements[i - 1].Chunk, r.Placements[i].Chunk, $"seed {seed} vị trí {i}");
            }
        }

        [TestCase(150f, 2)]
        [TestCase(250f, 4)]
        [TestCase(300f, 5)]
        public void Checkpoints_AboutEveryFiftyUnits(float height, int expected)
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var count = Build(height, seed).Placements.Count(p => p.Chunk.role == ChunkRole.Checkpoint);
                Assert.That(count, Is.InRange(expected - 1, expected + 1), $"seed {seed}");
            }
        }

        [Test]
        public void ShortStage_NeedsNoCheckpoint()
        {
            var r = Build(40f, 1);
            Assert.IsTrue(r.Succeeded);
            Assert.AreEqual(0, r.Placements.Count(p => p.Chunk.role == ChunkRole.Checkpoint));
        }

        [TestCase(150f)]
        [TestCase(300f)]
        public void WallBounceChunk_AtLeastEverySixtyUnits(float height)
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var r = Build(height, seed);
                var marks = new System.Collections.Generic.List<int> { 0 };
                marks.AddRange(r.Placements.Where(p => p.Chunk.requiresWallBounce).Select(p => p.OriginY - r.StartY));
                var last = r.Placements.Last();
                last.Chunk.TryGetMarker(MarkerKind.Portal, out var portal);
                marks.Add(last.OriginY + portal.cell.y - r.StartY);
                Assert.Greater(marks.Count, 2, $"seed {seed}: phải có ≥ 1 chunk nảy tường");
                for (var i = 1; i < marks.Count; i++)
                    Assert.LessOrEqual(marks[i] - marks[i - 1], 60, $"seed {seed}: đoạn {i}");
            }
        }

        [Test]
        public void FiltersByStageMask()
        {
            var pool = factory.StandardPool();
            pool.Add(factory.Top("BossTop", StageMask.Boss));
            pool.Add(factory.Normal("BossOnly", 1, false, StageMask.Boss));

            var hybrid = Build(150f, 3, StageType.Hybrid, pool: pool);
            Assert.IsFalse(hybrid.Placements.Any(p => p.Chunk.Id == "BossTop" || p.Chunk.Id == "BossOnly"));

            var sawBossOnly = false;
            for (var seed = 0; seed < 20; seed++)
                sawBossOnly |= Build(150f, seed, StageType.Boss, pool: pool).Placements.Any(p => p.Chunk.Id == "BossOnly" || p.Chunk.Id == "BossTop");
            Assert.IsTrue(sawBossOnly);
        }

        [Test]
        public void FiltersByBiomeMask()
        {
            var pool = factory.StandardPool();
            pool.Add(factory.Normal("IceOnly", 1, false, StageMask.All, biomeMask: 1 << 1));
            for (var seed = 0; seed < 30; seed++)
                Assert.IsFalse(Build(150f, seed, biome: 0, pool: pool).Placements.Any(p => p.Chunk.Id == "IceOnly"));

            var seen = false;
            for (var seed = 0; seed < 60 && !seen; seed++)
                seen = Build(150f, seed, biome: 1, pool: pool).Placements.Any(p => p.Chunk.Id == "IceOnly");
            Assert.IsTrue(seen);
        }

        [Test]
        public void MissingRoles_ReportErrors()
        {
            var noTop = factory.StandardPool().Where(c => c.role != ChunkRole.Top).ToList();
            Assert.That(Build(150f, 1, pool: noTop).Errors, Has.Some.Contains("Top"));

            var noCheckpoint = factory.StandardPool().Where(c => c.role != ChunkRole.Checkpoint).ToList();
            Assert.That(Build(150f, 1, pool: noCheckpoint).Errors, Has.Some.Contains("Checkpoint"));

            var noWall = factory.StandardPool().Where(c => !c.requiresWallBounce).ToList();
            Assert.That(Build(150f, 1, pool: noWall).Errors, Has.Some.Contains("requiresWallBounce"));
        }

        [Test]
        public void NoConnectingChunk_ReportsError_NotInfiniteLoop()
        {
            // Chunk Normal duy nhất có khoảng trống phía trên quá lớn (28) → sau nó không còn chunk nào nối được.
            var tall = factory.Make("Tall", ChunkRole.Normal, 30);
            ChunkFactory.Row(tall, 1, ChunkFactory.MinX, ChunkFactory.MaxX);
            var pool = factory.StandardPool().Where(c => c.role != ChunkRole.Normal).Concat(new[] { tall }).ToList();
            var r = ChunkSequencer.Build(pool, StageType.Hybrid, 0, Rules(40f), new SeededRandom(1));
            Assert.IsFalse(r.Succeeded);
            Assert.IsNotEmpty(r.Errors);
        }
    }
}
