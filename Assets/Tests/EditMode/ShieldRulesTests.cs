using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    /// <summary>Khiên Legendary: loại chết chặn được + số khiên mỗi ải.</summary>
    public class ShieldRulesTests
    {
        [TestCase(DeathCause.Enemy, true)]
        [TestCase(DeathCause.Hazard, true)]
        [TestCase(DeathCause.BossProjectile, true)]
        [TestCase(DeathCause.Fall, false)]
        [TestCase(DeathCause.TimeUp, false)]
        public void CanBlock_DefaultBalance(DeathCause cause, bool expected) =>
            Assert.AreEqual(expected, ShieldRules.CanBlock(cause, shieldBlocksFall: false));

        [Test]
        public void CanBlock_FallOnlyWhenBalanceAllows()
        {
            Assert.IsTrue(ShieldRules.CanBlock(DeathCause.Fall, true));
            Assert.IsFalse(ShieldRules.CanBlock(DeathCause.TimeUp, true), "hết giờ không bao giờ chặn được.");
        }

        [Test]
        public void Charges_StartEmpty()
        {
            var c = new ShieldCharges();
            Assert.AreEqual(0, c.Max);
            Assert.IsFalse(c.HasShield);
            Assert.IsFalse(c.TryConsume());
        }

        [Test]
        public void Reset_RefillsToMax_AndRaisesChanged()
        {
            var c = new ShieldCharges();
            var changed = 0;
            c.Changed += () => changed++;
            c.Reset(2);
            Assert.AreEqual((2, 2), (c.Remaining, c.Max));
            Assert.AreEqual(1, changed);
            c.Reset(2);
            Assert.AreEqual(1, changed, "không đổi thì không báo.");
        }

        [Test]
        public void TryConsume_UntilEmpty_ThenResetRestores()
        {
            var c = new ShieldCharges();
            c.Reset(1);
            Assert.IsTrue(c.TryConsume());
            Assert.IsFalse(c.HasShield);
            Assert.IsFalse(c.TryConsume());
            c.Reset(1);
            Assert.AreEqual(1, c.Remaining, "sang ải mới hồi đầy.");
        }

        [Test]
        public void Reset_NegativeClampsToZero()
        {
            var c = new ShieldCharges();
            c.Reset(-3);
            Assert.AreEqual(0, c.Max);
        }
    }
}
