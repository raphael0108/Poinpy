using System.Linq;
using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    public class BossLanesTests
    {
        [Test]
        public void SlotCount_SplitsInnerWidth()
        {
            Assert.AreEqual(6, BossLanes.SlotCount(10f, 1.6f));
            Assert.AreEqual(1, BossLanes.SlotCount(1f, 1.6f));
        }

        [Test]
        public void SlotCenters_AreSymmetricAroundCenter()
        {
            var first = BossLanes.SlotCenterX(2f, 10f, 1.6f, 0);
            var last = BossLanes.SlotCenterX(2f, 10f, 1.6f, 5);
            Assert.AreEqual(4f, first + last, 1e-4f);
            Assert.AreEqual(1.6f, BossLanes.SlotCenterX(2f, 10f, 1.6f, 3) - BossLanes.SlotCenterX(2f, 10f, 1.6f, 2), 1e-4f);
        }

        [Test]
        public void PickCount_AlwaysLeavesFreeLanes()
        {
            Assert.AreEqual(4, BossLanes.PickCount(6, 6, 2));
            Assert.AreEqual(3, BossLanes.PickCount(3, 6, 2));
            Assert.AreEqual(1, BossLanes.PickCount(5, 2, 2));
        }

        [Test]
        public void PickSlots_DistinctSortedAndInRange()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var rng = new System.Random(seed);
                var picked = BossLanes.PickSlots(6, 4, n => rng.Next(n));
                Assert.AreEqual(4, picked.Length);
                Assert.AreEqual(4, picked.Distinct().Count());
                Assert.IsTrue(picked.All(i => i >= 0 && i < 6));
                CollectionAssert.AreEqual(picked.OrderBy(i => i).ToArray(), picked);
            }
        }

        [Test]
        public void MeteorStartX_PathCrossesTargetAtTargetY()
        {
            const float vx = 2.5f, vy = 8f, startY = 30f, targetY = 18f, targetX = 1f;
            var startX = BossLanes.MeteorStartX(targetX, vx, vy, startY, targetY);
            var t = (startY - targetY) / vy;
            Assert.AreEqual(targetX, startX + vx * t, 1e-4f);
        }

        [Test]
        public void ClampLaneX_KeepsLaneInsideWalls()
        {
            Assert.AreEqual(4.2f, BossLanes.ClampLaneX(50f, 0f, 10f, 1.6f), 1e-4f);
            Assert.AreEqual(-4.2f, BossLanes.ClampLaneX(-50f, 0f, 10f, 1.6f), 1e-4f);
            Assert.AreEqual(1f, BossLanes.ClampLaneX(1f, 0f, 10f, 1.6f), 1e-4f);
        }
    }
}
