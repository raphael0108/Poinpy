using NUnit.Framework;
using Poinpy.Gameplay;

namespace Poinpy.Tests
{
    public class FlyerMotionTests
    {
        [Test]
        public void WaveOffset_StaysWithinAmplitude()
        {
            var phase = 0f;
            for (var i = 0; i < 1000; i++)
            {
                phase = FlyerMotion.AdvancePhase(phase, 0.02f);
                Assert.LessOrEqual(System.Math.Abs(FlyerMotion.WaveOffset(phase, 0.5f)), 0.5f + 1e-5f);
            }
        }

        [Test]
        public void WaveOffset_ReachesBothPeaks()
        {
            float min = 0f, max = 0f, phase = 0f;
            for (var i = 0; i < 400; i++)
            {
                phase = FlyerMotion.AdvancePhase(phase, 0.02f);
                var o = FlyerMotion.WaveOffset(phase, 0.5f);
                if (o < min) min = o;
                if (o > max) max = o;
            }
            Assert.AreEqual(0.5f, max, 0.01f);
            Assert.AreEqual(-0.5f, min, 0.01f);
        }

        [Test]
        public void ZeroPhase_NoOffset() => Assert.AreEqual(0f, FlyerMotion.WaveOffset(0f, 0.5f), 1e-6f);
    }
}
