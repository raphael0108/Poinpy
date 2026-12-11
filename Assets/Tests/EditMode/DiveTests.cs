using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Phân loại input + Dậm xuống.</summary>
    public class DiveTests
    {
        private const float TapMax = 0.2f;
        private const float MinDrag = 0.3f;
        private const float DiveSpeed = 25f;

        // ---------- Phân loại input ----------

        [Test]
        public void ShortTap_IsDive()
        {
            Assert.AreEqual(GestureKind.Tap, PointerGesture.Classify(0.1f, 0.05f, TapMax, MinDrag));
            Assert.AreEqual(GestureKind.Tap, PointerGesture.Classify(0.2f, 0.29f, TapMax, MinDrag), "biên: = tapMax, < minDrag");
        }

        [Test]
        public void FarDrag_IsLaunch_EvenWhenQuick()
        {
            Assert.AreEqual(GestureKind.Launch, PointerGesture.Classify(1.5f, 2f, TapMax, MinDrag));
            Assert.AreEqual(GestureKind.Launch, PointerGesture.Classify(0.05f, 0.3f, TapMax, MinDrag), "vuốt nhanh đủ xa vẫn là phóng");
        }

        [Test]
        public void LongHold_WithoutDrag_IsNothing()
        {
            Assert.AreEqual(GestureKind.None, PointerGesture.Classify(0.21f, 0.1f, TapMax, MinDrag));
        }

        [Test]
        public void AimView_NotShownDuringQuickTap()
        {
            Assert.IsFalse(PointerGesture.ShouldShowAim(0.1f, 0.1f, TapMax, MinDrag));
            Assert.IsTrue(PointerGesture.ShouldShowAim(0.1f, 0.5f, TapMax, MinDrag), "kéo đủ xa");
            Assert.IsTrue(PointerGesture.ShouldShowAim(0.25f, 0f, TapMax, MinDrag), "giữ lâu");
        }

        [Test]
        public void TapOnGround_DoesNothing()
        {
            var dive = new DiveState();
            Assert.AreEqual(GestureKind.Tap, PointerGesture.Classify(0.1f, 0f, TapMax, MinDrag));
            Assert.IsFalse(dive.TryStart(grounded: true, dead: false));
            Assert.IsFalse(dive.IsDiving);
        }

        // ---------- Dậm ----------

        [Test]
        public void DiveInAir_Starts_WithStraightDownVelocity()
        {
            var dive = new DiveState();
            Assert.IsTrue(dive.TryStart(grounded: false, dead: false));
            Assert.IsTrue(dive.IsDiving);
            Assert.AreEqual(new Vector2(0f, -DiveSpeed), DiveState.Velocity(DiveSpeed));
        }

        [Test]
        public void DeadPlayer_CannotDive()
        {
            Assert.IsFalse(new DiveState().TryStart(grounded: false, dead: true));
        }

        [Test]
        public void Dive_CostsNoCharge()
        {
            var charges = new LaunchCharges(2);
            charges.TryConsume();
            var dive = new DiveState();
            dive.TryStart(false, false);
            Assert.AreEqual(1, charges.Remaining);
            Assert.IsTrue(LaunchRules.CanLaunch(false, true, charges), "đang dậm vẫn phóng tiếp được nếu còn lượt");
        }

        [Test]
        public void DiveThenStomp_RefillsOne_KeepsCombo()
        {
            var charges = new LaunchCharges(2);
            charges.TryConsume();
            charges.TryConsume();
            var dive = new DiveState();
            dive.TryStart(false, false);

            dive.End(); // PlayerStomp kết thúc dậm rồi áp Stomp
            var resetCombo = LaunchRefillRules.Apply(RefillSource.Stomp, charges, 1);

            Assert.IsFalse(dive.IsDiving);
            Assert.AreEqual(1, charges.Remaining);
            Assert.IsFalse(resetCombo);
        }

        [Test]
        public void DiveThenLand_RefillsAll_AndResetsCombo()
        {
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            var charges = new LaunchCharges(2);
            charges.TryConsume();
            charges.TryConsume();
            var dive = new DiveState();
            dive.TryStart(false, false);

            // Đáp sau dậm đi qua cùng LandingRules: đang rơi −diveSpeed, mặt trên, đáy collider trên mặt.
            var landing = LandingRules.IsLanding(-DiveSpeed, 1f, 4f, 4f, balance.landingNormalThreshold,
                balance.landingMaxVerticalSpeed, balance.landingSurfaceTolerance);
            Object.DestroyImmediate(balance);
            Assert.IsTrue(landing);

            dive.End();
            Assert.IsTrue(LaunchRefillRules.Apply(RefillSource.Landing, charges, 1), "reset combo");
            Assert.AreEqual(2, charges.Remaining);
        }

        [Test]
        public void Launch_EndsDive()
        {
            var dive = new DiveState();
            dive.TryStart(false, false);
            dive.End(); // PlayerLauncher.Launch gọi EndDive
            Assert.IsFalse(dive.IsDiving);
        }
    }
}
