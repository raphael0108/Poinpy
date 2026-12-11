using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Khe hẹp 1 ô (lỗi kẹt cứng khi test tay), đồng hồ đứng yên, thông số cứu kẹt trong GameBalance.</summary>
    public class NarrowGapAndRescueTests
    {
        private const int WallL = -6;
        private const int WallR = 5;

        private static List<Vector2Int> Gaps(params (int x0, int x1, int y)[] rows)
        {
            var solid = new HashSet<Vector2Int>();
            foreach (var (x0, x1, y) in rows)
                for (var x = x0; x <= x1; x++) solid.Add(new Vector2Int(x, y));
            return NarrowGapFinder.Find(p => solid.Contains(p) || p.x == WallL || p.x == WallR, WallL, WallR, 0, 10);
        }

        [Test]
        public void GapBetweenWallAndPlatform_OneCell_Detected()
        {
            var gaps = Gaps((-4, 2, 3)); // x=-5 trống 1 ô giữa tường trái (-6) và platform
            CollectionAssert.AreEqual(new[] { new Vector2Int(-5, 3) }, gaps); // bên phải trống 2 ô (3,4) là hợp lệ
        }

        [Test]
        public void GapBetweenTwoPlatforms_OneCell_Detected()
        {
            Assert.That(Gaps((-5, -2, 3), (0, 4, 3)), Has.Count.EqualTo(1));
        }

        [Test]
        public void FlushWithWall_TwoCellGap_OrWide_Allowed()
        {
            Assert.IsEmpty(Gaps((-5, 2, 3))); // sát tường trái; bên phải trống 2 ô (3,4)
            Assert.IsEmpty(Gaps((-3, 4, 3))); // trái trống 2 ô (-5,-4); sát tường phải
            Assert.IsEmpty(Gaps((-5, -3, 3), (0, 4, 3))); // giữa hai platform trống 2 ô (-2,-1)
            Assert.IsEmpty(Gaps()); // hàng trống: khe giữa hai tường rộng
        }

        [Test]
        public void Validator_FlagsNarrowGap_InLayout()
        {
            var layout = new StageLayout { MinX = -5, MaxX = 4, TotalHeight = 10 };
            for (var x = -4; x <= 3; x++) layout.AddGround(x, 3, TileKind.Platform); // khe 1 ô mỗi bên
            var errors = new List<string>(NarrowGapFinder.Find(layout.IsSolid, layout.WallLeftX, layout.WallRightX, 0, 9)
                .Select(c => c.ToString()));
            Assert.AreEqual(2, errors.Count);
        }

        [Test]
        public void IdleTimer_NeedsContinuousCondition()
        {
            var t = new IdleTimer();
            Assert.IsFalse(t.Tick(0.05f, true, 0.1f));
            Assert.IsTrue(t.Tick(0.05f, true, 0.1f));
            Assert.IsFalse(t.Tick(0.05f, false, 0.1f)); // đứt quãng → về 0
            Assert.AreEqual(0f, t.Elapsed);
            Assert.IsFalse(t.Tick(0.05f, true, 0.1f));
        }

        [Test]
        public void Balance_RescueAndRestDefaults()
        {
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            Assert.AreEqual(0.75f, balance.rescueIdleSeconds);
            Assert.AreEqual(1, balance.rescueCharges);
            Assert.AreEqual(0.1f, balance.restLandingSeconds);
            Assert.Greater(balance.rescueMaxSpeed, 0f);
            Assert.Greater(balance.restLandingMaxSpeed, 0f);
            Object.DestroyImmediate(balance);
        }
    }
}
