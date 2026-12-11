using NUnit.Framework;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Công thức nảy tường.</summary>
    public class WallBounceTests
    {
        [Test]
        public void RightWall_ReversesAndScalesHorizontal_KeepsVertical()
        {
            // Đang bay sang phải, tường phải có pháp tuyến hướng về trái.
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
    }
}
