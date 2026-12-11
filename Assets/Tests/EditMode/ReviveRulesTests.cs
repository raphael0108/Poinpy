using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;

namespace Poinpy.Tests
{
    /// <summary>Bảng hồi sinh.</summary>
    public class ReviveRulesTests
    {
        [Test]
        public void AdRevive_OncePerRun()
        {
            Assert.IsTrue(ReviveRules.CanOfferAdRevive(0, 1));
            Assert.IsFalse(ReviveRules.CanOfferAdRevive(1, 1));
            Assert.IsFalse(ReviveRules.CanOfferAdRevive(0, 0));
        }

        [Test]
        public void Countdown_NeverNegative_ExpiresAtZero()
        {
            Assert.AreEqual(3f, ReviveRules.Remaining(5f, 2f), 1e-4f);
            Assert.AreEqual(0f, ReviveRules.Remaining(5f, 9f));
            Assert.IsFalse(ReviveRules.IsExpired(5f, 4.9f));
            Assert.IsTrue(ReviveRules.IsExpired(5f, 5f));
        }

        [Test]
        public void OverlayAlpha_ClampedToRange()
        {
            Assert.AreEqual(0.6f, ReviveRules.OverlayAlpha(0.6f, 0.5f, 0.7f), 1e-4f);
            Assert.AreEqual(0.5f, ReviveRules.OverlayAlpha(0.1f, 0.5f, 0.7f), 1e-4f);
            Assert.AreEqual(0.7f, ReviveRules.OverlayAlpha(1f, 0.5f, 0.7f), 1e-4f);
        }

        [Test]
        public void EveryDeathCause_HasDistinctLocalizedMessageKey()
        {
            var keys = new System.Collections.Generic.HashSet<string>();
            foreach (DeathCause cause in System.Enum.GetValues(typeof(DeathCause)))
                Assert.IsTrue(keys.Add(ReviveRules.MessageKey(cause)), cause.ToString());
        }
    }
}
