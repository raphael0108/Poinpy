using NUnit.Framework;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    public class WallBounceTests
    {
        [Test]
        public void RightWall_ReversesAndScalesHorizontal_KeepsVertical()
        {
            Assert.IsTrue(WallBounce.TryReflect(new Vector2(10f, 5f), -1f, 4.2f, 0.6f, out var v));
            Assert.AreEqual(-6f, v.x, 0.0001f);
            Assert.AreEqual(4.2f, v.y, 0.0001f);
        }

        [Test]
        public void LeftWall_BouncesToTheRight()
        {
            Assert.IsTrue(WallBounce.TryReflect(new Vector2(-5f, -3f), 1f, -3f, 0.6f, out var v));
            Assert.AreEqual(3f, v.x, 0.0001f);
            Assert.AreEqual(-3f, v.y, 0.0001f);
        }

        [Test]
        public void FactorScalesResult()
        {
            WallBounce.TryReflect(new Vector2(10f, 0f), -1f, 0f, 1f, out var full);
            WallBounce.TryReflect(new Vector2(10f, 0f), -1f, 0f, 0.6f, out var damped);
            Assert.AreEqual(-10f, full.x, 0.0001f);
            Assert.AreEqual(-6f, damped.x, 0.0001f);
        }

        [Test]
        public void MovingAwayFromWall_DoesNotBounce()
        {
            Assert.IsFalse(WallBounce.TryReflect(new Vector2(-4f, 1f), -1f, 1f, 0.6f, out var v));
            Assert.AreEqual(-4f, v.x, 0.0001f);
        }

        [Test]
        public void NotMovingHorizontally_DoesNotBounce()
        {
            Assert.IsFalse(WallBounce.TryReflect(new Vector2(0f, -6f), -1f, -6f, 0.6f, out _));
        }

        [Test]
        public void Landing_AfterBounce_StopsHorizontal_KeepsVertical()
        {
            var landing = new WallBounceLanding();
            landing.OnBounced();
            Assert.IsTrue(landing.TryStop(true, new Vector2(-6f, -0.2f), out var v));
            Assert.AreEqual(0f, v.x, 0.0001f);
            Assert.AreEqual(-0.2f, v.y, 0.0001f);
        }

        [Test]
        public void Landing_StillInAir_KeepsFlying()
        {
            var landing = new WallBounceLanding();
            landing.OnBounced();
            Assert.IsFalse(landing.TryStop(false, new Vector2(-6f, 3f), out var v));
            Assert.AreEqual(-6f, v.x, 0.0001f);
            Assert.IsTrue(landing.TryStop(true, new Vector2(-6f, 0f), out _), "Chạm đất sau đó vẫn phải dừng.");
        }

        [Test]
        public void Landing_WithoutBounce_KeepsSliding()
        {
            Assert.IsFalse(new WallBounceLanding().TryStop(true, new Vector2(8f, 0f), out var v));
            Assert.AreEqual(8f, v.x, 0.0001f);
        }

        [Test]
        public void Landing_StopsOnlyOncePerBounce()
        {
            var landing = new WallBounceLanding();
            landing.OnBounced();
            landing.TryStop(true, new Vector2(-6f, 0f), out _);
            Assert.IsFalse(landing.TryStop(true, new Vector2(4f, 0f), out _));
        }

        [Test]
        public void Landing_RelaunchAfterBounce_ClearsStop()
        {
            var landing = new WallBounceLanding();
            landing.OnBounced();
            landing.Reset();
            Assert.IsFalse(landing.TryStop(true, new Vector2(5f, 0f), out var v));
            Assert.AreEqual(5f, v.x, 0.0001f);
        }
    }
}
