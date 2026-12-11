using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    public class LaunchMathTests
    {
        private const float G = 9.81f;

        [Test]
        public void SpeedForHeight_PeakHeightMatches()
        {
            var v = LaunchMath.SpeedForHeight(7f, G);
            Assert.AreEqual(7f, v * v / (2f * G), 0.001f);
        }

        [Test]
        public void SpeedForHeight_UsesEffectiveGravity()
        {
            // gravityScale 2 → g = 19.62; cùng độ cao thì nhanh hơn √2 lần.
            Assert.AreEqual(LaunchMath.SpeedForHeight(7f, G) * 1.41421356f, LaunchMath.SpeedForHeight(7f, 2f * G), 0.001f);
        }

        [Test]
        public void SpeedForHeight_InvalidInputGivesZero()
        {
            Assert.AreEqual(0f, LaunchMath.SpeedForHeight(0f, G));
            Assert.AreEqual(0f, LaunchMath.SpeedForHeight(7f, 0f));
        }

        [Test]
        public void HeightForDrag_Endpoints()
        {
            Assert.AreEqual(1.5f, LaunchMath.HeightForDrag(0.3f, 0.3f, 3f, 1.5f, 7f), 0.0001f);
            Assert.AreEqual(7f, LaunchMath.HeightForDrag(3f, 0.3f, 3f, 1.5f, 7f), 0.0001f);
        }

        [Test]
        public void HeightForDrag_MidpointIsLinear()
        {
            Assert.AreEqual(4.25f, LaunchMath.HeightForDrag(1.65f, 0.3f, 3f, 1.5f, 7f), 0.0001f);
        }

        [Test]
        public void HeightForDrag_ClampsOutsideRange()
        {
            Assert.AreEqual(1.5f, LaunchMath.HeightForDrag(0f, 0.3f, 3f, 1.5f, 7f), 0.0001f);
            Assert.AreEqual(7f, LaunchMath.HeightForDrag(10f, 0.3f, 3f, 1.5f, 7f), 0.0001f);
        }

        [Test]
        public void SpeedForDrag_FullDragGivesMaxHeight()
        {
            var v = LaunchMath.SpeedForDrag(3f, 0.3f, 3f, 1.5f, 7f, G);
            Assert.AreEqual(7f, v * v / (2f * G), 0.001f);
        }

        [Test]
        public void SpeedForDrag_ForceMultiplierScalesSpeed()
        {
            var baseV = LaunchMath.SpeedForDrag(3f, 0.3f, 3f, 1.5f, 7f, G);
            Assert.AreEqual(baseV * 1.1f, LaunchMath.SpeedForDrag(3f, 0.3f, 3f, 1.5f, 7f, G, 1.1f), 0.0001f);
        }
    }
}
