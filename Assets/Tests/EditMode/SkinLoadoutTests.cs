using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Buff skin theo độ hiếm và cách kết hợp với roguelike / coin cuối run.</summary>
    public class SkinLoadoutTests
    {
        private GameBalance balance;

        [SetUp]
        public void SetUp() => balance = ScriptableObject.CreateInstance<GameBalance>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(balance);

        [Test]
        public void Common_NoBuff()
        {
            var l = SkinLoadout.From(balance, "Classic_Cat");
            Assert.AreEqual(Rarity.Common, l.Rarity);
            Assert.IsFalse(l.HasAnyBuff);
            Assert.IsEmpty(l.BuffLines());
        }

        [Test]
        public void Rare_CoinFivePercent()
        {
            var l = SkinLoadout.From(balance, "Sakura_Cat");
            Assert.AreEqual(Rarity.Rare, l.Rarity);
            Assert.AreEqual(0.05f, l.CoinBonus, 1e-6f);
            Assert.AreEqual(0f, l.LaunchHeightBonus);
            Assert.AreEqual(0, l.ExtraLaunches);
            Assert.AreEqual(0, l.ShieldsPerStage);
            var lines = l.BuffLines();
            Assert.AreEqual(1, lines.Count);
            Assert.AreEqual(SkinBuffKind.Coin, lines[0].Kind);
            Assert.AreEqual(5, lines[0].Value);
            Assert.AreEqual("buff.skin.coin", lines[0].LocalizationKey);
        }

        [Test]
        public void Epic_CoinAndHeightFivePercent()
        {
            var l = SkinLoadout.From(balance, "Galaxy_Cat");
            Assert.AreEqual(Rarity.Epic, l.Rarity);
            Assert.AreEqual(0.05f, l.CoinBonus, 1e-6f);
            Assert.AreEqual(0.05f, l.LaunchHeightBonus, 1e-6f);
            Assert.AreEqual(2, l.BuffLines().Count);
        }

        [Test]
        public void Legendary_CoinTenPercent_ExtraLaunch_Shield()
        {
            var l = SkinLoadout.From(balance, "Golden_King");
            Assert.AreEqual(Rarity.Legendary, l.Rarity);
            Assert.AreEqual(0.10f, l.CoinBonus, 1e-6f);
            Assert.AreEqual(1, l.ExtraLaunches);
            Assert.AreEqual(1, l.ShieldsPerStage);
            var lines = l.BuffLines();
            Assert.AreEqual(3, lines.Count);
            Assert.AreEqual(10, lines[0].Value);
            Assert.AreEqual(SkinBuffKind.Launch, lines[1].Kind);
            Assert.AreEqual(SkinBuffKind.Shield, lines[2].Kind);
        }

        [Test]
        public void UnknownSkin_FallsBackToDefault()
        {
            var l = SkinLoadout.From(balance, "Khong_Ton_Tai");
            Assert.AreEqual(balance.defaultSkinId, l.SkinId);
            Assert.AreEqual(Rarity.Common, l.Rarity);
            Assert.AreEqual(balance.defaultSkinId, SkinLoadout.From(balance, null).SkinId);
        }

        [Test]
        public void MaxLaunches_LegendaryPlusTwoRoguelike_IsFive()
        {
            var l = SkinLoadout.From(balance, "Golden_King");
            Assert.AreEqual(3, balance.maxLaunches + l.ExtraLaunches);
            Assert.AreEqual(5, balance.maxLaunches + l.ExtraLaunches + 2);
        }

        [Test]
        public void EffectiveHeight_Epic_MatchesGdd42()
        {
            var l = SkinLoadout.From(balance, "Galaxy_Cat");
            Assert.AreEqual(7.35f, RunBuffs.EffectiveMaxLaunchHeight(balance.maxLaunchHeight, 0f, l.LaunchHeightBonus), 1e-4f);
            Assert.AreEqual(8.4f, RunBuffs.EffectiveMaxLaunchHeight(balance.maxLaunchHeight, 1f, l.LaunchHeightBonus), 1e-4f);
        }

        [Test]
        public void WinAndLossCoins_UseSkinBonus()
        {
            var legendary = SkinLoadout.From(balance, "Golden_King");
            var epic = SkinLoadout.From(balance, "Galaxy_Cat");
            // thắng: (10 + 0) × (1 + 0.10 + 0.20) × 2 = 26
            Assert.AreEqual(26, RunRewards.WinCoins(10, 0d, legendary.CoinBonus, 0.2f, balance.pointsPerFruitCoin, balance.fullRunCoinMultiplier));
            // thua: không roguelike, không ×2: 100 × 1.05 = 105
            Assert.AreEqual(105, RunRewards.LossCoins(100, 0d, epic.CoinBonus, balance.pointsPerFruitCoin));
        }

        [Test]
        public void EveryConfiguredSkin_HasBuffEntry()
        {
            foreach (var entry in balance.skinRarities)
                Assert.DoesNotThrow(() => SkinLoadout.From(balance, entry.skinId), entry.skinId);
        }

        [Test]
        public void RunState_KeepsSkinSnapshot()
        {
            var skin = SkinLoadout.From(balance, "Golden_King");
            var run = new Poinpy.Run.RunState(0, 1, 4, default, skin);
            Assert.AreEqual("Golden_King", run.Skin.SkinId);
            Assert.AreEqual(skin.CoinBonus, run.Skin.CoinBonus);
            Assert.IsNull(new Poinpy.Run.RunState(0, 1, 4, default).Skin.SkinId, "không truyền loadout → không buff");
        }

        [Test]
        public void RunRequest_CarriesSkinId()
        {
            Assert.AreEqual("Panda_Poinpy", new Poinpy.Run.RunRequest(1, 2, "Panda_Poinpy").SkinId);
            Assert.IsNull(new Poinpy.Run.RunRequest(1, 2).SkinId);
        }
    }
}
