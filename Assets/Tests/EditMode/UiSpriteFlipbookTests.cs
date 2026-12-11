using NUnit.Framework;
using Poinpy.UI;

namespace Poinpy.Tests
{
    public class UiSpriteFlipbookTests
    {
        [TestCase(0f, 6f, 4, 0)]
        [TestCase(0.1f, 6f, 4, 0)]   // 0.6 frame
        [TestCase(0.17f, 6f, 4, 1)]  // 1.02
        [TestCase(0.5f, 6f, 4, 3)]
        [TestCase(0.67f, 6f, 4, 0)]  // vòng lại (4.02)
        [TestCase(10f, 12f, 10, 0)]  // 120 % 10
        public void FrameAt_LoopsOverFrames(float time, float fps, int count, int expected) =>
            Assert.AreEqual(expected, UiSpriteFlipbook.FrameAt(time, fps, count));

        [TestCase(1f, 6f, 0)]
        [TestCase(1f, 0f, 3)]
        [TestCase(1f, -5f, 3)]
        [TestCase(-1f, 6f, 3)]
        public void FrameAt_BadInput_ReturnsZero(float time, float fps, int count) =>
            Assert.AreEqual(0, UiSpriteFlipbook.FrameAt(time, fps, count));
    }
}
