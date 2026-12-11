using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    /// <summary>Điều kiện "đáp": đang rơi + pháp tuyến hướng lên + đáy collider trên mặt platform.</summary>
    public class LandingRulesTests
    {
        private const float Normal = 0.5f;
        private const float MaxVy = 0.05f;
        private const float Tol = 0.05f;
        private const float Surface = 4f; // mặt trên platform

        private static bool Land(float vy, float normalY, float bottomY) =>
            LandingRules.IsLanding(vy, normalY, bottomY, Surface, Normal, MaxVy, Tol);

        [Test]
        public void FallingOntoTop_FromAbove_IsLanding()
        {
            Assert.IsTrue(Land(-6f, 1f, Surface));
            Assert.IsTrue(Land(-6f, 1f, Surface - 0.02f), "lún nhẹ trong sai số");
        }

        [Test]
        public void StandingStill_WithSolverJitter_IsLanding()
        {
            Assert.IsTrue(Land(0f, 1f, Surface));
            Assert.IsTrue(Land(0.04f, 1f, Surface));
        }

        [Test]
        public void RisingThroughPlatform_IsNotLanding()
        {
            Assert.IsFalse(Land(9f, 1f, Surface - 0.5f), "đang bay lên giữa thân platform");
            Assert.IsFalse(Land(9f, 1f, Surface), "đang bay lên, vừa ló đáy qua mặt");
            Assert.IsFalse(Land(0.2f, 1f, Surface), "vẫn còn đi lên (vượt ngưỡng)");
        }

        [Test]
        public void StartsFallingWhileInsidePlatformBody_IsNotLanding()
        {
            // Đỉnh cú bay nằm giữa thân platform: vy đã ≤ 0 nhưng đáy collider còn dưới mặt.
            Assert.IsFalse(Land(-0.5f, 1f, Surface - 0.4f));
            Assert.IsFalse(Land(-2f, 1f, Surface - Tol - 0.01f));
        }

        [Test]
        public void SideOrUndersideContact_IsNotLanding()
        {
            Assert.IsFalse(Land(-2f, 0f, Surface), "chạm cạnh");
            Assert.IsFalse(Land(-2f, -1f, Surface), "chạm đáy");
            Assert.IsFalse(Land(-2f, 0.49f, Surface), "dốc hơn ngưỡng");
            Assert.IsTrue(Land(-2f, 0.5f, Surface), "bằng ngưỡng thì tính (≥)");
        }
    }
}
