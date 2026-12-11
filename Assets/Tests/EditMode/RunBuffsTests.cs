using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Buff roguelike: cộng dồn, giới hạn, mạng dự phòng, rút 3 buff khác nhau.</summary>
    public class RunBuffsTests
    {
        private readonly List<Object> created = new List<Object>();

        private static BuffRules Rules => new BuffRules(1f, 2.5f, 1, 1, 2, 0.2f, 0.2f);

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private RoguelikeBuff Buff(BuffEffect effect, bool solo = true, bool coop = false, float weight = 1f)
        {
            var buff = ScriptableObject.CreateInstance<RoguelikeBuff>();
            buff.buffId = effect.ToString();
            buff.effect = effect;
            buff.soloAllowed = solo;
            buff.coopAllowed = coop;
            buff.weight = weight;
            created.Add(buff);
            return buff;
        }

        private List<RoguelikeBuff> SoloPool() => new List<RoguelikeBuff>
        {
            Buff(BuffEffect.LaunchHeight), Buff(BuffEffect.FruitMagnet), Buff(BuffEffect.ExtraLife),
            Buff(BuffEffect.ExtraLaunch), Buff(BuffEffect.CoinBonus), Buff(BuffEffect.RopeRange, solo: false, coop: true),
        };

        [Test]
        public void LaunchHeight_StacksPerPick()
        {
            var buffs = new RunBuffs(Rules);
            Assert.AreEqual(0f, buffs.LaunchHeightBonus);
            buffs.Add(BuffEffect.LaunchHeight);
            buffs.Add(BuffEffect.LaunchHeight);
            Assert.AreEqual(2f, buffs.LaunchHeightBonus, 1e-5f);
        }

        [Test]
        public void EffectiveMaxLaunchHeight_RoguelikeAddsUnits_SkinMultiplies()
        {
            Assert.AreEqual(7f, RunBuffs.EffectiveMaxLaunchHeight(7f, 0f, 0f), 1e-5f);
            Assert.AreEqual(8f, RunBuffs.EffectiveMaxLaunchHeight(7f, 1f, 0f), 1e-5f);
            Assert.AreEqual(7.35f, RunBuffs.EffectiveMaxLaunchHeight(7f, 0f, 0.05f), 1e-4f);
            // (7 + 2) × 1.05 = 9.45
            Assert.AreEqual(9.45f, RunBuffs.EffectiveMaxLaunchHeight(7f, 2f, 0.05f), 1e-4f);
        }

        [Test]
        public void ExtraLaunch_StacksAndCapsAtTwo()
        {
            var buffs = new RunBuffs(Rules);
            Assert.IsTrue(buffs.Add(BuffEffect.ExtraLaunch));
            Assert.IsTrue(buffs.Add(BuffEffect.ExtraLaunch));
            Assert.AreEqual(2, buffs.ExtraLaunches);
            Assert.IsFalse(buffs.CanOffer(BuffEffect.ExtraLaunch), "đạt tối đa +2 thì không còn được đưa ra");
            Assert.IsFalse(buffs.Add(BuffEffect.ExtraLaunch));
            Assert.AreEqual(2, buffs.ExtraLaunches);
            Assert.AreEqual(4, buffs.MaxLaunches(2));
        }

        [Test]
        public void Magnet_RadiusFixed_AndNotOfferedAgain()
        {
            var buffs = new RunBuffs(Rules);
            Assert.AreEqual(0f, buffs.MagnetRadius);
            Assert.IsTrue(buffs.Add(BuffEffect.FruitMagnet));
            Assert.AreEqual(2.5f, buffs.MagnetRadius);
            Assert.IsFalse(buffs.CanOffer(BuffEffect.FruitMagnet));
            Assert.IsFalse(buffs.Add(BuffEffect.FruitMagnet));
            Assert.AreEqual(2.5f, buffs.MagnetRadius, "chọn trùng không tăng bán kính (#44)");
        }

        [Test]
        public void CoinBonus_StacksTwentyPercent()
        {
            var buffs = new RunBuffs(Rules);
            buffs.Add(BuffEffect.CoinBonus);
            buffs.Add(BuffEffect.CoinBonus);
            Assert.AreEqual(0.4f, buffs.CoinBonus, 1e-5f);
        }

        [Test]
        public void ExtraLife_ConsumedOnePerDeath()
        {
            var buffs = new RunBuffs(Rules);
            Assert.IsFalse(buffs.TryConsumeExtraLife());
            buffs.Add(BuffEffect.ExtraLife);
            buffs.Add(BuffEffect.ExtraLife);
            Assert.AreEqual(2, buffs.ExtraLivesRemaining);
            Assert.IsTrue(buffs.TryConsumeExtraLife());
            Assert.IsTrue(buffs.TryConsumeExtraLife());
            Assert.IsFalse(buffs.TryConsumeExtraLife());
            Assert.AreEqual(0, buffs.ExtraLivesRemaining);
        }

        [Test]
        public void ExtraLife_PickedAfterUse_GivesNewLife()
        {
            var buffs = new RunBuffs(Rules);
            buffs.Add(BuffEffect.ExtraLife);
            buffs.TryConsumeExtraLife();
            buffs.Add(BuffEffect.ExtraLife);
            Assert.AreEqual(1, buffs.ExtraLivesRemaining);
        }

        [Test]
        public void Draw_ReturnsThreeDistinctBuffs()
        {
            var pool = SoloPool();
            var buffs = new RunBuffs(Rules);
            for (var seed = 0; seed < 100; seed++)
            {
                var drawn = BuffPool.Draw(pool, buffs, BuffMode.Solo, 3, new SeededRandom(seed));
                Assert.AreEqual(3, drawn.Count);
                Assert.AreEqual(3, drawn.Distinct().Count(), "3 buff khác nhau");
            }
        }

        [Test]
        public void Draw_SoloExcludesCoopOnly_CoopIncludesIt()
        {
            var pool = SoloPool();
            var buffs = new RunBuffs(Rules);
            for (var seed = 0; seed < 100; seed++)
            {
                var solo = BuffPool.Draw(pool, buffs, BuffMode.Solo, 3, new SeededRandom(seed));
                Assert.IsFalse(solo.Any(b => b.effect == BuffEffect.RopeRange));
            }

            var seen = false;
            for (var seed = 0; seed < 100 && !seen; seed++)
                seen = BuffPool.Draw(pool, buffs, BuffMode.Coop, 6, new SeededRandom(seed)).Any(b => b.effect == BuffEffect.RopeRange);
            Assert.IsTrue(seen);
        }

        [Test]
        public void Draw_SkipsBuffsThatCannotStackAnymore()
        {
            var pool = SoloPool();
            var buffs = new RunBuffs(Rules);
            buffs.Add(BuffEffect.FruitMagnet);
            buffs.Add(BuffEffect.ExtraLaunch);
            buffs.Add(BuffEffect.ExtraLaunch);
            for (var seed = 0; seed < 100; seed++)
            {
                var drawn = BuffPool.Draw(pool, buffs, BuffMode.Solo, 3, new SeededRandom(seed));
                Assert.AreEqual(3, drawn.Count, "vẫn còn LaunchHeight, ExtraLife, CoinBonus");
                Assert.IsFalse(drawn.Any(b => b.effect == BuffEffect.FruitMagnet || b.effect == BuffEffect.ExtraLaunch));
            }
        }

        [Test]
        public void Draw_FewerThanRequested_WhenPoolSmall()
        {
            var pool = new List<RoguelikeBuff> { Buff(BuffEffect.LaunchHeight), Buff(BuffEffect.CoinBonus) };
            var drawn = BuffPool.Draw(pool, new RunBuffs(Rules), BuffMode.Solo, 3, new SeededRandom(1));
            Assert.AreEqual(2, drawn.Count);
        }

        [Test]
        public void Draw_SameSeed_SameResult()
        {
            var pool = SoloPool();
            var buffs = new RunBuffs(Rules);
            var a = BuffPool.Draw(pool, buffs, BuffMode.Solo, 3, new SeededRandom(77)).Select(b => b.buffId);
            var b2 = BuffPool.Draw(pool, buffs, BuffMode.Solo, 3, new SeededRandom(77)).Select(b => b.buffId);
            CollectionAssert.AreEqual(a, b2);
        }

        [Test]
        public void Draw_RespectsWeights()
        {
            var heavy = Buff(BuffEffect.LaunchHeight, weight: 20f);
            var pool = new List<RoguelikeBuff> { heavy, Buff(BuffEffect.CoinBonus), Buff(BuffEffect.ExtraLife) };
            var firstCount = 0;
            for (var seed = 0; seed < 300; seed++)
            {
                var drawn = BuffPool.Draw(pool, new RunBuffs(Rules), BuffMode.Solo, 1, new SeededRandom(seed));
                if (drawn[0] == heavy) firstCount++;
            }
            Assert.Greater(firstCount, 240, "trọng số 20 so với 1+1 → ~91%");
        }

        [Test]
        public void BuffRules_FromBalance_MatchesGdd()
        {
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            created.Add(balance);
            var buffs = new RunBuffs(BuffRules.FromBalance(balance));
            buffs.Add(BuffEffect.LaunchHeight);
            buffs.Add(BuffEffect.FruitMagnet);
            buffs.Add(BuffEffect.CoinBonus);
            Assert.AreEqual(1f, buffs.LaunchHeightBonus, 1e-5f);
            Assert.AreEqual(2.5f, buffs.MagnetRadius, 1e-5f);
            Assert.AreEqual(0.2f, buffs.CoinBonus, 1e-5f);
        }
    }
}
