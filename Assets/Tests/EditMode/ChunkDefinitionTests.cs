using System.Linq;
using NUnit.Framework;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Chunk dữ liệu: mặt đáp, khoảng trống trên/dưới và kiểm tra chunk vẽ tay.</summary>
    public class ChunkDefinitionTests
    {
        private ChunkFactory factory;

        [SetUp]
        public void SetUp() => factory = new ChunkFactory();

        [TearDown]
        public void TearDown() => factory.Dispose();

        [Test]
        public void SurfaceGaps_ComputedFromCells()
        {
            var chunk = factory.Normal("N");
            Assert.AreEqual(2, chunk.LowestSurfaceTop);
            Assert.AreEqual(6, chunk.HighestSurfaceTop);
            Assert.AreEqual(2f, chunk.BottomGap);
            Assert.AreEqual(2f, chunk.TopGap);
        }

        [Test]
        public void StackedCells_OnlyTopCellCountsAsSurface()
        {
            var chunk = factory.Start();
            // sàn dày 3 ô (y 0..2): chỉ đỉnh y=3 là mặt đáp, ô fill bên dưới thì không.
            Assert.AreEqual(3, chunk.LowestSurfaceTop);
            Assert.AreEqual(7, chunk.HighestSurfaceTop);
        }

        [Test]
        public void ChunkWithoutCells_HasInfiniteGaps()
        {
            var chunk = factory.Make("Empty", ChunkRole.Normal, 5);
            Assert.IsTrue(float.IsPositiveInfinity(chunk.BottomGap));
            Assert.IsTrue(float.IsPositiveInfinity(chunk.TopGap));
        }

        [Test]
        public void BiomeMask_ZeroMeansAll_ElseBitPerBiome()
        {
            var all = factory.Normal("All");
            var iceOnly = factory.Normal("Ice", biomeMask: 1 << 1);
            Assert.IsTrue(all.AllowsBiome(0) && all.AllowsBiome(2));
            Assert.IsFalse(iceOnly.AllowsBiome(0));
            Assert.IsTrue(iceOnly.AllowsBiome(1));
            Assert.IsFalse(iceOnly.AllowsBiome(2));
        }

        [Test]
        public void StageMask_FiltersByStageType()
        {
            var bossOnly = StageMask.Boss;
            Assert.IsTrue(bossOnly.Includes(Core.StageType.Boss));
            Assert.IsFalse(bossOnly.Includes(Core.StageType.Hybrid));
            Assert.IsTrue(StageMask.All.Includes(Core.StageType.SpeedRush));
        }

        [Test]
        public void StandardChunks_AreAllValid()
        {
            foreach (var chunk in factory.StandardPool())
                Assert.IsEmpty(chunk.Validate(ChunkFactory.MinX, ChunkFactory.MaxX), string.Join("\n", chunk.Validate(ChunkFactory.MinX, ChunkFactory.MaxX)));
        }

        [Test]
        public void Validate_CellOutsideArea_Error()
        {
            var chunk = factory.Normal("N");
            chunk.cells.Add(new ChunkCell(7, 2, TileKind.Platform));
            chunk.cells.Add(new ChunkCell(0, 8, TileKind.Platform)); // y = height
            Assert.AreEqual(2, chunk.Validate(ChunkFactory.MinX, ChunkFactory.MaxX).Count(e => e.Contains("ngoài lòng màn")));
        }

        [Test]
        public void Validate_DuplicateCell_Error()
        {
            var chunk = factory.Normal("N");
            chunk.cells.Add(chunk.cells[0]);
            Assert.That(chunk.Validate(ChunkFactory.MinX, ChunkFactory.MaxX), Has.Some.Contains("hai lần"));
        }

        [Test]
        public void Validate_MarkerInsideSolidOrWithoutSupport_Error()
        {
            var inside = factory.Normal("Inside");
            ChunkFactory.Marker(inside, MarkerKind.Fruit, -4, 1, MarkerAnchor.Air); // ô (−4,1) là platform
            Assert.That(inside.Validate(ChunkFactory.MinX, ChunkFactory.MaxX), Has.Some.Contains("trong ô đặc"));

            var floating = factory.Normal("Floating");
            ChunkFactory.Marker(floating, MarkerKind.Enemy, 3, 3); // dưới (3,2) trống
            Assert.That(floating.Validate(ChunkFactory.MinX, ChunkFactory.MaxX), Has.Some.Contains("mặt đáp"));
        }

        [Test]
        public void Validate_RoleMarkers_Required_AndForbiddenElsewhere()
        {
            var noStart = factory.Make("NoStart", ChunkRole.Start, 6);
            ChunkFactory.Row(noStart, 1, ChunkFactory.MinX, ChunkFactory.MaxX);
            Assert.That(noStart.Validate(ChunkFactory.MinX, ChunkFactory.MaxX), Has.Some.Contains("PlayerStart"));

            var normalWithPortal = factory.Normal("N");
            ChunkFactory.Marker(normalWithPortal, MarkerKind.Portal, 0, 6);
            Assert.That(normalWithPortal.Validate(ChunkFactory.MinX, ChunkFactory.MaxX), Has.Some.Contains("Portal"));
        }

        [Test]
        public void Validate_MovingHazard_NeedsTravel_AndFreePath()
        {
            var noTravel = factory.Normal("NoTravel");
            ChunkFactory.Marker(noTravel, MarkerKind.MovingHazard, 0, 3, MarkerAnchor.Air);
            Assert.That(noTravel.Validate(ChunkFactory.MinX, ChunkFactory.MaxX), Has.Some.Contains("travel"));

            var blocked = factory.Normal("Blocked");
            ChunkFactory.Marker(blocked, MarkerKind.MovingHazard, 0, 5, MarkerAnchor.Air, new Vector2Int(2, 0)); // y=5 có platform x 0..4
            Assert.That(blocked.Validate(ChunkFactory.MinX, ChunkFactory.MaxX), Has.Some.Contains("bị chặn"));
        }
    }
}
