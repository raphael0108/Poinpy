using NUnit.Framework;
using Poinpy.Run;

namespace Poinpy.Tests
{
    /// <summary>Đồng hồ Speed Rush 90s và +15s khi xem quảng cáo.</summary>
    public class StageTimerTests
    {
        [Test]
        public void Counts_Down_AndExpiresOnce()
        {
            var timer = new StageTimer(90f);
            Assert.IsFalse(timer.Tick(60f));
            Assert.AreEqual(30f, timer.Remaining, 1e-4f);
            Assert.IsFalse(timer.IsExpired);

            Assert.IsTrue(timer.Tick(31f), "lần Tick làm hết giờ báo true");
            Assert.IsTrue(timer.IsExpired);
            Assert.AreEqual(0f, timer.Remaining);
            Assert.IsFalse(timer.Tick(1f), "đã hết giờ thì không báo lần nữa");
        }

        [Test]
        public void Extend_AfterExpiry_GivesExactlyBonusSeconds()
        {
            var timer = new StageTimer(90f);
            timer.Tick(200f);
            timer.Extend(15f);
            Assert.IsFalse(timer.IsExpired);
            Assert.AreEqual(15f, timer.Remaining, 1e-4f);
            Assert.IsTrue(timer.Tick(15f));
        }

        [Test]
        public void Extend_BeforeExpiry_AddsToRemaining()
        {
            var timer = new StageTimer(90f);
            timer.Tick(80f);
            timer.Extend(15f);
            Assert.AreEqual(25f, timer.Remaining, 1e-4f);
        }

        [Test]
        public void Tick_IgnoresNonPositiveDelta()
        {
            var timer = new StageTimer(10f);
            timer.Tick(0f);
            timer.Tick(-5f);
            Assert.AreEqual(10f, timer.Remaining);
        }

        [Test]
        public void Warning_WhenRemainingAtOrBelowThreshold_NotWhenExpired()
        {
            var timer = new StageTimer(30f);
            Assert.IsFalse(timer.IsWarning(10f));
            timer.Tick(20f);
            Assert.IsTrue(timer.IsWarning(10f));
            timer.Tick(20f);
            Assert.IsFalse(timer.IsWarning(10f));
        }

        [TestCase(90f, "1:30")]
        [TestCase(59.2f, "1:00")]
        [TestCase(9.01f, "0:10")]
        [TestCase(0.2f, "0:01")]
        [TestCase(0f, "0:00")]
        [TestCase(-3f, "0:00")]
        public void Format_RoundsUp(float seconds, string expected)
        {
            Assert.AreEqual(expected, StageTimer.Format(seconds));
        }
    }
}
