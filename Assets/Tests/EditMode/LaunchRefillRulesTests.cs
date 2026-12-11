using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Luật hồi lượt phóng + reset combo.</summary>
    public class LaunchRefillRulesTests
    {
        private LaunchCharges charges;
        private ComboTracker combo;

        [SetUp]
        public void SetUp()
        {
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            combo = new ComboTracker(ComboRules.FromBalance(balance));
            Object.DestroyImmediate(balance);
            charges = new LaunchCharges(2);
            charges.TryConsume();
            charges.TryConsume();
            for (var i = 0; i < 6; i++) combo.RegisterLaunch();
        }

        private void Apply(RefillSource source)
        {
            if (LaunchRefillRules.Apply(source, charges, 1)) combo.Reset();
        }

        [Test]
        public void Landing_RefillsAll_AndResetsCombo()
        {
            Apply(RefillSource.Landing);
            Assert.AreEqual(2, charges.Remaining);
            Assert.AreEqual(0, combo.Count);
        }

        [Test]
        public void PassingUpThroughPlatform_IsNotLanding_SoNoRefillNoComboReset()
        {
            // Sensor chỉ gọi Apply(Landing) khi LandingRules.IsLanding = true; xuyên từ dưới lên thì false.
            Assert.IsFalse(LandingRules.IsLanding(8f, 1f, 3.2f, 4f, 0.5f, 0.05f, 0.05f));
            Assert.AreEqual(0, charges.Remaining);
            Assert.AreEqual(6, combo.Count);
        }

        [Test]
        public void Stomp_RefillsOne_NoComboReset()
        {
            Apply(RefillSource.Stomp);
            Assert.AreEqual(1, charges.Remaining);
            Assert.AreEqual(6, combo.Count);
        }

        [Test]
        public void Stomp_NeverExceedsMax()
        {
            charges.RefillAll();
            Apply(RefillSource.Stomp);
            Assert.AreEqual(2, charges.Remaining);

            charges.TryConsume();
            Apply(RefillSource.Stomp);
            Apply(RefillSource.Stomp);
            Assert.AreEqual(2, charges.Remaining);
        }

        [Test]
        public void Fruit_DoesNotRefill_NorResetCombo()
        {
            Apply(RefillSource.Fruit);
            Assert.AreEqual(0, charges.Remaining);
            Assert.AreEqual(6, combo.Count);
        }

        [Test]
        public void Wall_DoesNotRefill_NorResetCombo()
        {
            Apply(RefillSource.Wall);
            Assert.AreEqual(0, charges.Remaining);
            Assert.AreEqual(6, combo.Count);
        }
    }
}
