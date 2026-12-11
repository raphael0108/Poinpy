using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    /// <summary>Camera Solo vừa khít bề rộng màn chơi.</summary>
    public class CameraFramingTests
    {
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2400f)]
        [TestCase(1440f, 2560f)]
        [TestCase(1200f, 1600f)]
        public void VisibleWidth_AlwaysLevelWidthPlusMargin(float w, float h)
        {
            var aspect = w / h;
            var size = CameraFraming.OrthoSize(12f, 0.4f, aspect);
            Assert.AreEqual(12.4f, size * 2f * aspect, 1e-4f);
        }

        [Test]
        public void Portrait_1080x1920_MatchesFormula()
        {
            Assert.AreEqual(0.5f * 12.4f / (1080f / 1920f), CameraFraming.OrthoSize(12f, 0.4f, 1080f / 1920f), 1e-4f);
        }

        [Test]
        public void TallerScreen_ShowsMoreHeight_NotMoreWidth()
        {
            Assert.Greater(CameraFraming.OrthoSize(12f, 0.4f, 0.45f), CameraFraming.OrthoSize(12f, 0.4f, 0.5625f));
        }

        [Test]
        public void ZeroAspect_DoesNotDivideByZero()
        {
            Assert.IsFalse(float.IsInfinity(CameraFraming.OrthoSize(12f, 0.4f, 0f)));
        }
    }
}
