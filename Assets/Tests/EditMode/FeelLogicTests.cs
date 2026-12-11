using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Logic thuần của juice: ưu tiên timeScale, hit-stop, chuỗi dẫm, squash, rung, mật độ hạt, đường bay coin.</summary>
    public class FeelLogicTests
    {
        // ---------- TimeScale ----------

        [TestCase(true, true, 0.1f, 0.3f, 0f, Description = "Tạm dừng thắng hit-stop")]
        [TestCase(true, false, 0.1f, 0.3f, 0f, Description = "Tạm dừng thắng slow-mo")]
        [TestCase(false, true, 0.1f, 0.3f, 0.1f, Description = "Hit-stop thắng slow-mo ngắm")]
        [TestCase(false, true, 0f, 0.3f, 0f, Description = "Hit-stop đứng hình")]
        [TestCase(false, false, 0.1f, 0.3f, 0.3f, Description = "Chỉ slow-mo")]
        [TestCase(false, false, 0.1f, 1f, 1f, Description = "Bình thường")]
        public void TimeScaleRules_Priority_PauseThenHitStopThenSlowMo(bool paused, bool hitStop, float hitStopScale, float slowMo, float expected)
        {
            Assert.AreEqual(expected, TimeScaleRules.Resolve(paused, hitStop, hitStopScale, slowMo), 0.0001f);
        }

        [Test]
        public void HitStopTimer_ActiveUntilDeadline_ExtendsButNeverShortens_AndClears()
        {
            var timer = new HitStopTimer();
            Assert.IsFalse(timer.IsActive(0d));
            timer.Begin(10d, 0.12f);
            Assert.IsTrue(timer.IsActive(10.05d));
            Assert.IsFalse(timer.IsActive(10.13d));

            timer.Begin(10.05d, 0.06f); // ngắn hơn phần còn lại → không rút ngắn
            Assert.IsTrue(timer.IsActive(10.11d));
            timer.Begin(10.1d, 0.1f); // dài hơn → kéo dài
            Assert.IsTrue(timer.IsActive(10.19d));
            Assert.IsFalse(timer.IsActive(10.21d));

            timer.Begin(20d, 0f); // 0 giây: bỏ qua
            Assert.IsFalse(timer.IsActive(20d));
            timer.Begin(30d, 1f);
            timer.Clear();
            Assert.IsFalse(timer.IsActive(30.1d));
        }

        // ---------- Chuỗi dẫm ----------

        [Test]
        public void StompChain_OnlyFirstStompBeforeLandingGetsHitStop()
        {
            var chain = new StompChain();
            Assert.IsTrue(chain.RegisterStomp(), "Lần dẫm đầu được hit-stop.");
            Assert.IsFalse(chain.RegisterStomp(), "Dẫm tiếp trên không (combo) không hit-stop.");
            Assert.IsFalse(chain.RegisterStomp());
            chain.Reset(); // chạm đất
            Assert.IsTrue(chain.RegisterStomp(), "Chuỗi mới sau khi chạm đất.");
        }

        // ---------- Squash & stretch ----------

        [Test]
        public void SquashMath_ZeroIsIdentity_PositiveSquashes_NegativeStretches()
        {
            Assert.AreEqual(Vector2.one, SquashMath.Scale(0f));
            var squash = SquashMath.Scale(0.3f);
            Assert.Less(squash.y, 1f);
            Assert.Greater(squash.x, 1f);
            var stretch = SquashMath.Scale(-0.35f);
            Assert.Greater(stretch.y, 1f);
            Assert.Less(stretch.x, 1f);
        }

        [Test]
        public void SquashMath_HorizontalSwapsAxes_AndNeverCollapses()
        {
            var v = SquashMath.Scale(-0.35f);
            var h = SquashMath.Scale(-0.35f, true);
            Assert.AreEqual(v.y, h.x, 0.0001f);
            Assert.AreEqual(v.x, h.y, 0.0001f);
            var extreme = SquashMath.Scale(5f);
            Assert.Greater(extreme.x, 0.1f);
            Assert.Greater(extreme.y, 0.1f);
            Assert.IsTrue(SquashMath.IsHorizontalLaunch(new Vector2(8f, 2f)));
            Assert.IsFalse(SquashMath.IsHorizontalLaunch(new Vector2(2f, 8f)));
        }

        [Test]
        public void SquashMath_LandingGrowsWithSpeed_AimGrowsWithForce()
        {
            Assert.AreEqual(0.12f, SquashMath.ForLanding(0f, 0.12f, 0.4f, 18f), 0.0001f);
            Assert.AreEqual(0.4f, SquashMath.ForLanding(30f, 0.12f, 0.4f, 18f), 0.0001f, "Kẹp ở mức tối đa.");
            Assert.Less(SquashMath.ForLanding(6f, 0.12f, 0.4f, 18f), SquashMath.ForLanding(12f, 0.12f, 0.4f, 18f));
            Assert.AreEqual(0f, SquashMath.ForAim(0f, 0.25f));
            Assert.AreEqual(0.125f, SquashMath.ForAim(0.5f, 0.25f), 0.0001f);
            Assert.AreEqual(0.25f, SquashMath.ForAim(3f, 0.25f), 0.0001f);
        }

        [Test]
        public void SquashSpring_KickedSquash_OvershootsThenSettlesAtTarget()
        {
            var spring = new SquashSpring();
            spring.Kick(0.4f);
            Assert.AreEqual(0.4f, spring.Value, 0.0001f);
            var crossed = false;
            for (var i = 0; i < 120; i++)
            {
                spring.Step(1f / 60f, 0f, 22f, 0.45f);
                if (spring.Value < -0.001f) crossed = true; // bật qua dạng kéo dài (đáp: bẹp rồi bật lại)
            }
            Assert.IsTrue(crossed, "Phải vượt qua 0 (bật lại).");
            Assert.AreEqual(0f, spring.Value, 0.005f, "Sau 2s phải lắng về 0.");
        }

        [Test]
        public void SquashSpring_AimTarget_HoldsCompression_ThenReleases()
        {
            var spring = new SquashSpring();
            for (var i = 0; i < 120; i++) spring.Step(1f / 60f, 0.2f, 22f, 0.45f);
            Assert.AreEqual(0.2f, spring.Value, 0.005f);
            for (var i = 0; i < 120; i++) spring.Step(1f / 60f, 0f, 22f, 0.45f);
            Assert.AreEqual(0f, spring.Value, 0.005f);
        }

        [Test]
        public void SquashSpring_HugeFrameTime_StaysStable()
        {
            var spring = new SquashSpring();
            spring.Kick(0.4f);
            for (var i = 0; i < 20; i++) spring.Step(5f, 0f, 22f, 0.45f);
            Assert.IsFalse(float.IsNaN(spring.Value));
            Assert.Less(Mathf.Abs(spring.Value), 1f);
        }

        [Test]
        public void FallSpeedTracker_KeepsPeakOfRecentSteps_IgnoresUpward_AndForgets()
        {
            var tracker = new FallSpeedTracker();
            tracker.Record(5f); // đi lên: không tính
            Assert.AreEqual(0f, tracker.Peak);
            tracker.Record(-18f);
            tracker.Record(-0.1f); // sau va chạm vận tốc ~0 nhưng đỉnh vẫn nhớ
            Assert.AreEqual(18f, tracker.Peak, 0.0001f);
            for (var i = 0; i < 4; i++) tracker.Record(0f);
            Assert.AreEqual(0f, tracker.Peak, 0.0001f);
            tracker.Record(-9f);
            tracker.Clear();
            Assert.AreEqual(0f, tracker.Peak);
        }

        // ---------- Rung ----------

        [Test]
        public void ShakeTrauma_AddsClamped_DecaysToZero_AndZeroOffsetWhenCalm()
        {
            var shake = new ShakeTrauma();
            Assert.AreEqual(Vector2.zero, shake.Offset(0.4f, 26f, 1.234f));
            shake.Add(0.7f);
            shake.Add(0.7f);
            Assert.AreEqual(1f, shake.Trauma, 0.0001f, "Kẹp ở 1.");
            shake.Add(-5f); // âm bị bỏ qua
            Assert.AreEqual(1f, shake.Trauma, 0.0001f);
            shake.Decay(0.25f, 2f);
            Assert.AreEqual(0.5f, shake.Trauma, 0.0001f);
            shake.Decay(10f, 2f);
            Assert.AreEqual(0f, shake.Trauma);
            Assert.AreEqual(Vector2.zero, shake.Offset(0.4f, 26f, 2f));
        }

        [Test]
        public void ShakeTrauma_OffsetBoundedByMaxTimesTraumaSquared()
        {
            var shake = new ShakeTrauma();
            shake.Add(0.5f);
            var limit = 0.4f * 0.5f * 0.5f + 0.0001f;
            var moved = false;
            for (var i = 0; i < 200; i++)
            {
                var o = shake.Offset(0.4f, 26f, i * 0.016f);
                Assert.LessOrEqual(Mathf.Abs(o.x), limit);
                Assert.LessOrEqual(Mathf.Abs(o.y), limit);
                moved |= o.sqrMagnitude > 0f;
            }
            Assert.IsTrue(moved);
        }

        // ---------- Hạt ----------

        [Test]
        public void VfxQuality_LowDisablesExtras_CountScalesLowMediumHigh()
        {
            Assert.IsFalse(VfxQuality.ExtrasEnabled(0));
            Assert.IsTrue(VfxQuality.ExtrasEnabled(1));
            Assert.IsTrue(VfxQuality.ExtrasEnabled(2));
            Assert.AreEqual(5, VfxQuality.Count(20, 0), "Thấp: ít hạt chính (25%).");
            Assert.AreEqual(10, VfxQuality.Count(20, 1), "Vừa: 50%.");
            Assert.AreEqual(20, VfxQuality.Count(20, 2), "Cao: đủ.");
            Assert.AreEqual(1, VfxQuality.Count(1, 0), "Có hạt thì tối thiểu 1.");
            Assert.AreEqual(0, VfxQuality.Count(0, 2));
        }

        [Test]
        public void FruitColors_EachFruitHasItsOwnColor()
        {
            var seen = new System.Collections.Generic.HashSet<Color>();
            foreach (FruitType type in System.Enum.GetValues(typeof(FruitType)))
                Assert.IsTrue(seen.Add(FruitColors.For(type)), $"Màu {type} trùng loại khác.");
        }

        // ---------- Coin bay ----------

        [Test]
        public void CoinFlyMath_BezierHitsEndpoints_AndControlBendsUpward()
        {
            var from = new Vector2(100f, 100f);
            var to = new Vector2(900f, 1800f);
            var control = CoinFlyMath.Control(from, to, 0.25f);
            Assert.AreEqual(from, CoinFlyMath.Bezier(from, control, to, 0f));
            Assert.AreEqual(to.x, CoinFlyMath.Bezier(from, control, to, 1f).x, 0.001f);
            Assert.AreEqual(to.y, CoinFlyMath.Bezier(from, control, to, 1f).y, 0.001f);
            var mid = (from + to) * 0.5f;
            Assert.Greater(control.y, mid.y - 0.001f, "Điểm điều khiển lệch về phía trên.");
            Assert.AreEqual(Vector2.zero, CoinFlyMath.Control(Vector2.zero, Vector2.zero, 0.25f));
            Assert.AreEqual(0.25f, CoinFlyMath.EaseIn(0.5f), 0.0001f);
        }

        // ---------- Số liệu ----------

        [Test]
        public void FeelConfig_Defaults_MatchApprovedValues()
        {
            var feel = ScriptableObject.CreateInstance<FeelConfig>();
            try
            {
                Assert.AreEqual(0.06f, feel.hitStopStompSeconds, 0.0001f, "Q8: dẫm ~60ms.");
                Assert.AreEqual(0.12f, feel.hitStopDeathSeconds, 0.0001f, "Q8: chết ~120ms.");
                Assert.Less(feel.shakeStomp, feel.shakeDive, "Q5: dẫm nhẹ < dậm vừa.");
                Assert.Less(feel.shakeDive, feel.shakeDeath, "Q5: chết mạnh nhất.");
                Assert.Less(feel.shakeBossSkill, feel.shakeDeath);
                Assert.AreEqual(0.4f, feel.coinFlySeconds, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(feel);
            }
        }
    }
}
