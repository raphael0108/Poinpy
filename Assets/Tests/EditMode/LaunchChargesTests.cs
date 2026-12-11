using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    /// <summary>Lượt phóng trên không.</summary>
    public class LaunchChargesTests
    {
        [Test]
        public void StartsFull()
        {
            var c = new LaunchCharges(2);
            Assert.AreEqual(2, c.Remaining);
            Assert.IsTrue(c.HasCharge);
        }

        [Test]
        public void TryConsume_UntilEmpty()
        {
            var c = new LaunchCharges(2);
            Assert.IsTrue(c.TryConsume());
            Assert.IsTrue(c.TryConsume());
            Assert.IsFalse(c.TryConsume());
            Assert.AreEqual(0, c.Remaining);
            Assert.IsFalse(c.HasCharge);
        }

        [Test]
        public void Refill_AddsButNeverExceedsMax()
        {
            var c = new LaunchCharges(2);
            c.TryConsume();
            c.Refill(1);
            Assert.AreEqual(2, c.Remaining);
            c.Refill(5);
            Assert.AreEqual(2, c.Remaining);
        }

        [Test]
        public void Refill_IgnoresNonPositive()
        {
            var c = new LaunchCharges(2);
            c.TryConsume();
            c.Refill(0);
            c.Refill(-3);
            Assert.AreEqual(1, c.Remaining);
        }

        [Test]
        public void RefillAll_RestoresMax()
        {
            var c = new LaunchCharges(2);
            c.TryConsume();
            c.TryConsume();
            c.RefillAll();
            Assert.AreEqual(2, c.Remaining);
        }

        [Test]
        public void SetMax_ClampsRemaining_AndAllowsBiggerMax()
        {
            var c = new LaunchCharges(3);
            c.SetMax(1);
            Assert.AreEqual(1, c.Max);
            Assert.AreEqual(1, c.Remaining);

            c.SetMax(3); // buff Legendary +1…
            Assert.AreEqual(1, c.Remaining, "không tự hồi khi tăng max");
            c.RefillAll();
            Assert.AreEqual(3, c.Remaining);
        }

        [Test]
        public void NegativeMax_TreatedAsZero()
        {
            var c = new LaunchCharges(-1);
            Assert.AreEqual(0, c.Max);
            Assert.IsFalse(c.TryConsume());
        }
    }
}
