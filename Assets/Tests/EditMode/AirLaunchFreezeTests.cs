using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;

namespace Poinpy.Tests
{
    public class AirLaunchFreezeTests
    {
        private const float MaxRise = 1f;
        private const float MinAbove = 1f;

        private static AirLaunchFreeze AfterGroundLaunch()
        {
            var freeze = new AirLaunchFreeze();
            freeze.Begin();
            freeze.OnLaunched(true);
            return freeze;
        }

        private static bool NearApex(AirLaunchFreeze f, bool grounded = false, float rise = 0.5f, float above = 5f, bool canLaunch = true) =>
            f.ShouldEvaluate(grounded, rise, MaxRise, above, MinAbove, canLaunch);

        [Test]
        public void OnlyAfterAGroundLaunch_NearTheApex_WithALaunchLeft()
        {
            var idle = new AirLaunchFreeze();
            idle.Begin();
            Assert.IsFalse(NearApex(idle), "Chưa phóng từ mặt đất: không đứng hình.");

            var f = AfterGroundLaunch();
            Assert.IsTrue(NearApex(f));
            Assert.IsFalse(NearApex(f, rise: 4f), "Còn đang lao lên nhanh.");
            Assert.IsFalse(NearApex(f, grounded: true), "Đang đứng trên bục.");
            Assert.IsFalse(NearApex(f, above: 0.5f), "Vừa rời bục.");
            Assert.IsFalse(NearApex(f, canLaunch: false), "Hết lượt phóng thì không bắt kéo.");
            Assert.IsTrue(NearApex(f, rise: -3f), "Đang rơi vẫn còn kịp.");
        }

        [Test]
        public void Reachable_Freezes_UntilTheAirLaunch()
        {
            var f = AfterGroundLaunch();
            Assert.IsTrue(f.Evaluate(true));
            Assert.IsTrue(f.Frozen);
            Assert.AreEqual(1, f.FreezeCount);
            Assert.IsFalse(NearApex(f), "Đang đứng hình: không đánh giá lại.");

            f.OnLanded();
            Assert.IsTrue(f.Frozen, "Đứng hình thì không thể đáp – giữ nguyên.");

            f.OnLaunched(false);
            Assert.IsFalse(f.Frozen, "Kéo lần nữa: chạy tiếp.");
            Assert.AreEqual(AirFreezeState.Done, f.State);
        }

        [Test]
        public void Unreachable_DoesNotFreeze_AndIsCheckedOncePerAttempt()
        {
            var f = AfterGroundLaunch();
            Assert.IsFalse(f.Evaluate(false), "Cú đầu quá yếu: không đứng hình (tránh kẹt).");
            Assert.IsFalse(f.Frozen);
            Assert.AreEqual(0, f.FreezeCount);
            Assert.IsFalse(NearApex(f), "Đã xét cú này rồi.");

            f.OnLanded();
            Assert.AreEqual(AirFreezeState.Idle, f.State);
            f.OnLaunched(true);
            Assert.IsTrue(NearApex(f), "Cú phóng mới: xét lại.");
        }

        [Test]
        public void LandingOrResetOrNewStep_StartsOver()
        {
            var f = AfterGroundLaunch();
            f.Evaluate(true);
            f.OnLaunched(false);
            f.OnLanded();
            Assert.AreEqual(AirFreezeState.Idle, f.State, "Hụt Z3, đáp lại: thử lại từ đầu.");

            f.OnLaunched(true);
            f.Evaluate(true);
            f.OnReset();
            Assert.AreEqual(AirFreezeState.Idle, f.State);
            Assert.IsFalse(f.Frozen, "Đặt lại: thả đứng hình.");
            Assert.AreEqual(2, f.FreezeCount, "Số lần đứng hình đếm suốt bước.");

            f.Begin();
            Assert.AreEqual(AirFreezeState.Idle, f.State);
        }

        [Test]
        public void AirLaunchWithoutGroundLaunch_DoesNothing()
        {
            var f = new AirLaunchFreeze();
            f.Begin();
            f.OnLaunched(false);
            Assert.AreEqual(AirFreezeState.Idle, f.State);
        }

        [Test]
        public void Thresholds_LiveInGameBalanceAsset()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            Assert.AreEqual(1f, balance.tutorialAirFreezeRiseSpeed, 0.0001f);
            Assert.AreEqual(1f, balance.tutorialAirFreezeMinFeetAboveStart, 0.0001f);
            Assert.Less(balance.tutorialAirFreezeRiseSpeed, balance.tutorialDiveHintMaxRiseSpeed, "Đứng hình sát đỉnh hơn gợi ý dậm.");
        }
    }
}
