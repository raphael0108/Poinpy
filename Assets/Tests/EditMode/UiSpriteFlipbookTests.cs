using NUnit.Framework;
using Poinpy.UI;

namespace Poinpy.Tests
{
    public class UiSpriteFlipbookTests
    {
        [TestCase(0f, 6f, 4, 0)]
        [TestCase(0.1f, 6f, 4, 0)]
        [TestCase(0.17f, 6f, 4, 1)]
        [TestCase(0.5f, 6f, 4, 3)]
        [TestCase(0.67f, 6f, 4, 0)]
        [TestCase(10f, 12f, 10, 0)]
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
