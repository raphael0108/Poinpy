using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    public class FallRulesTests
    {
        [Test]
        public void RiseOnly_FollowsUp_IgnoresDown()
        {
            Assert.AreEqual(10f, FallRules.RiseOnly(5f, 10f));
            Assert.AreEqual(10f, FallRules.RiseOnly(10f, 4f));
            Assert.AreEqual(10f, FallRules.RiseOnly(10f, 10f));
        }

        [Test]
        public void IsFallen_OnlyBeyondBottomPlusMargin()
        {
            const float bottom = 20f, margin = 1.5f;
            Assert.IsFalse(FallRules.IsFallen(25f, bottom, margin), "trong khung");
            Assert.IsFalse(FallRules.IsFallen(18.6f, bottom, margin), "dưới mép nhưng còn trong lề");
            Assert.IsFalse(FallRules.IsFallen(18.5f, bottom, margin), "đúng mép lề chưa chết");
            Assert.IsTrue(FallRules.IsFallen(18.49f, bottom, margin), "quá lề = rơi vực");
        }

        [Test]
        public void FallingToLowerRowStillInFrame_Survives()
        {
            Assert.IsFalse(FallRules.IsFallen(32f, 30f, 1.5f));
        }

        [Test]
        public void IsFeetBelowFrame_ZeroMargin_DiesAsSoonAsFeetCrossBottom()
        {
            const float bottom = 20f;
            Assert.IsFalse(FallRules.IsFeetBelowFrame(25f, bottom, 0f), "chân trong khung");
            Assert.IsFalse(FallRules.IsFeetBelowFrame(20f, bottom, 0f), "chân đúng mép chưa chết");
            Assert.IsTrue(FallRules.IsFeetBelowFrame(19.99f, bottom, 0f), "chân thấp hơn mép = chết");
        }

        [Test]
        public void IsFeetBelowFrame_PositiveMargin_AllowsExtraBelowBottom()
        {
            Assert.IsFalse(FallRules.IsFeetBelowFrame(19.6f, 20f, 0.5f));
            Assert.IsTrue(FallRules.IsFeetBelowFrame(19.4f, 20f, 0.5f));
        }

        [Test]
        public void CameraRisen_LandingOnGroundBelowEdge_BodyStillVisible_Dies()
        {
            // Camera đã cuộn lên: đáy khung y=30. Đất có mặt trên y=29.7 (dưới mép 0.3), mèo cao 1.0 đứng trên đó:
            // chân 29.7 < 30 -> chết dù đầu (30.7) còn hiện trên màn. Tâm 30.2 vẫn trên mép nên luật cũ (tâm) không bắt được.
            const float bottom = 30f, feet = 29.7f, height = 1f;
            var centre = feet + height * 0.5f;
            Assert.Greater(feet + height, bottom, "thân còn lộ trên màn");
            Assert.IsFalse(FallRules.IsFallen(centre, bottom, 0f), "luật theo tâm bỏ sót ca này");
            Assert.IsTrue(FallRules.IsFeetBelowFrame(feet, bottom, 0f), "luật theo chân phải giết");
        }
    }
}
