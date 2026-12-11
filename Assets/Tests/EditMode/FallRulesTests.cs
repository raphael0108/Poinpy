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
            // Camera đã lên tới đáy 30; rơi từ 40 xuống tầng 32 vẫn trong khung.
            Assert.IsFalse(FallRules.IsFallen(32f, 30f, 1.5f));
        }
    }
}
