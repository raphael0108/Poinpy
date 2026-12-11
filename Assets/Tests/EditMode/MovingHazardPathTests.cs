using NUnit.Framework;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    public class MovingHazardPathTests
    {
        private static readonly Vector2 Origin = new Vector2(10f, 5f);
        private static readonly Vector2 Travel = new Vector2(2f, 0f);

        [Test]
        public void StartsAtLeftEnd_ReachesRightEndAfterLengthOverSpeed()
        {
            var start = MovingHazardPath.Evaluate(Origin, Travel, 2f, 0f, 0f);
            var end = MovingHazardPath.Evaluate(Origin, Travel, 2f, 2f, 0f); // đoạn dài 4u, 2u/s → 2s
            Assert.AreEqual(8f, start.x, 1e-4f);
            Assert.AreEqual(12f, end.x, 1e-4f);
        }

        [Test]
        public void ReturnsToStartAfterFullPeriod()
        {
            var p = MovingHazardPath.Evaluate(Origin, Travel, 2f, 4f, 0f);
            Assert.AreEqual(8f, p.x, 1e-4f);
        }

        [Test]
        public void ConstantSpeed_AndStaysWithinBounds()
        {
            const float speed = 1.5f;
            var prev = MovingHazardPath.Evaluate(Origin, Travel, speed, 0f, 0.25f);
            for (var i = 1; i <= 400; i++)
            {
                var p = MovingHazardPath.Evaluate(Origin, Travel, speed, i * 0.02f, 0.25f);
                Assert.That(p.x, Is.InRange(8f - 1e-3f, 12f + 1e-3f));
                Assert.AreEqual(5f, p.y, 1e-4f);
                Assert.LessOrEqual((p - prev).magnitude, speed * 0.02f + 1e-3f);
                prev = p;
            }
        }

        [Test]
        public void ZeroTravelOrSpeed_StaysAtOrigin()
        {
            Assert.AreEqual(Origin, MovingHazardPath.Evaluate(Origin, Vector2.zero, 2f, 3f, 0f));
            Assert.AreEqual(Origin, MovingHazardPath.Evaluate(Origin, Travel, 0f, 3f, 0f));
        }

        [Test]
        public void Phase_ShiftsPositionAlongPath()
        {
            var a = MovingHazardPath.Evaluate(Origin, Travel, 2f, 0f, 0f);
            var b = MovingHazardPath.Evaluate(Origin, Travel, 2f, 0f, 0.25f);
            Assert.AreNotEqual(a.x, b.x);
        }
    }
}
