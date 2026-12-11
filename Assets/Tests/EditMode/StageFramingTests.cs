using NUnit.Framework;
using Poinpy.Run;

namespace Poinpy.Tests
{
    public class StageFramingTests
    {
        [Test]
        public void KillZoneAndCameraBottom_SitBelowStartFloor()
        {
            var f = StageFraming.For(0f, 150f, 160f);
            Assert.Less(f.KillZoneY, 0f);
            Assert.AreEqual(f.CameraBottom, f.KillZoneY);
            Assert.AreEqual(-StageFraming.BottomBelowStart, f.CameraBottom, 1e-4);
        }

        [Test]
        public void CameraTop_LeavesRoomAbovePortal()
        {
            var f = StageFraming.For(0f, 150f, 152f);
            Assert.GreaterOrEqual(f.CameraTop, 150f + StageFraming.TopAbovePortal);
        }

        [Test]
        public void CameraTop_NeverBelowWorldTop()
        {
            var f = StageFraming.For(0f, 100f, 200f);
            Assert.AreEqual(200f, f.CameraTop, 1e-4);
        }

        [Test]
        public void TargetHeight_IsPortalMinusStart_NeverNegative()
        {
            Assert.AreEqual(148f, StageFraming.For(2f, 150f, 160f).TargetHeight, 1e-4);
            Assert.AreEqual(0f, StageFraming.For(10f, 5f, 20f).TargetHeight, 1e-4);
        }
    }
}
