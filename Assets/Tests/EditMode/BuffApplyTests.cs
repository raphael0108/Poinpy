using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Hiệu ứng buff áp vào gameplay: số hiển thị khớp GameBalance, độ cao phóng, nam châm.</summary>
    public class BuffApplyTests
    {
        private static BuffRules Rules => new BuffRules(1f, 2.5f, 1, 1, 2, 0.2f, 0.2f);

        [Test]
        public void BuffText_ShowsMagnitudesFromRules()
        {
            Assert.AreEqual("1", BuffText.Value(BuffEffect.LaunchHeight, Rules));
            Assert.AreEqual("2.5", BuffText.Value(BuffEffect.FruitMagnet, Rules));
            Assert.AreEqual("1", BuffText.Value(BuffEffect.ExtraLaunch, Rules));
            Assert.AreEqual("20", BuffText.Value(BuffEffect.CoinBonus, Rules));
        }

        [Test]
        public void LaunchHeight_RaisesLaunchSpeedByMagnitude()
        {
            var buffs = new RunBuffs(Rules);
            buffs.Add(BuffEffect.LaunchHeight);
            buffs.Add(BuffEffect.LaunchHeight);
            var height = RunBuffs.EffectiveMaxLaunchHeight(7f, buffs.LaunchHeightBonus, 0f);
            Assert.AreEqual(9f, height, 1e-4f);

            // v = sqrt(2·g·h): đỉnh cao hơn → tốc độ lớn hơn, đúng tỉ lệ √(9/7).
            var baseSpeed = LaunchMath.SpeedForDrag(3f, 0.5f, 3f, 2f, 7f, 20f, 1f);
            var buffedSpeed = LaunchMath.SpeedForDrag(3f, 0.5f, 3f, 2f, height, 20f, 1f);
            Assert.AreEqual(Mathf.Sqrt(9f / 7f), buffedSpeed / baseSpeed, 1e-3f);
        }

        [Test]
        public void ExtraLaunch_RaisesMaxChargesUpToCap()
        {
            var buffs = new RunBuffs(Rules);
            for (var i = 0; i < 5; i++) buffs.Add(BuffEffect.ExtraLaunch);
            Assert.AreEqual(4, buffs.MaxLaunches(2)); // cap +2
        }

        [Test]
        public void Magnet_PullsInsideRadiusOnly()
        {
            var target = Vector2.zero;
            var outside = new Vector2(3f, 0f);
            Assert.AreEqual(outside, MagnetMath.Step(outside, target, 2.5f, 10f, 0.1f));

            var inside = new Vector2(2f, 0f);
            var moved = MagnetMath.Step(inside, target, 2.5f, 10f, 0.1f);
            Assert.AreEqual(1f, moved.x, 1e-4f); // 10 u/s × 0.1 s
        }

        [Test]
        public void Magnet_DoesNotOvershootTarget()
        {
            var moved = MagnetMath.Step(new Vector2(0.2f, 0f), Vector2.zero, 2.5f, 10f, 1f);
            Assert.AreEqual(Vector2.zero, moved);
        }

        [Test]
        public void Magnet_ZeroRadiusDoesNothing()
        {
            var p = new Vector2(0.5f, 0f);
            Assert.AreEqual(p, MagnetMath.Step(p, Vector2.zero, 0f, 10f, 0.1f));
        }
    }
}
