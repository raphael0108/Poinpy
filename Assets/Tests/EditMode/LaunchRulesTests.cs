using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    /// <summary>Chi phí phóng: phóng từ đất trừ lượt, tổng = maxLaunches.</summary>
    public class LaunchRulesTests
    {
        [Test]
        public void GroundLaunch_ConsumesCharge()
        {
            var c = new LaunchCharges(2);
            Assert.IsTrue(LaunchRules.TryPay(true, true, c));
            Assert.AreEqual(1, c.Remaining);
        }

        [Test]
        public void TotalLaunches_IncludeGroundLaunch()
        {
            var c = new LaunchCharges(2);
            Assert.IsTrue(LaunchRules.TryPay(true, true, c), "phóng từ đất");
            Assert.IsTrue(LaunchRules.TryPay(false, true, c), "1 lần trên không");
            Assert.IsFalse(LaunchRules.CanLaunch(false, true, c), "hết lượt");
            Assert.IsFalse(LaunchRules.TryPay(false, true, c));
        }

        [Test]
        public void Legendary_HasOneMoreLaunch()
        {
            var c = new LaunchCharges(3);
            for (var i = 0; i < 3; i++) Assert.IsTrue(LaunchRules.TryPay(i == 0, true, c));
            Assert.IsFalse(LaunchRules.CanLaunch(false, true, c));
        }

        [Test]
        public void GroundLaunch_WithNoCharges_IsBlocked_WhenGroundConsumes()
        {
            var c = new LaunchCharges(0);
            Assert.IsFalse(LaunchRules.CanLaunch(true, true, c));
        }

        [Test]
        public void OldMode_GroundLaunchFree_StillSupported()
        {
            var c = new LaunchCharges(2);
            Assert.IsTrue(LaunchRules.TryPay(true, false, c));
            Assert.AreEqual(2, c.Remaining);
        }
    }
}
