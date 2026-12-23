using NUnit.Framework;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Tests
{
    public class GameBalanceTests
    {
        private GameBalance balance;

        [SetUp]
        public void SetUp() => balance = ScriptableObject.CreateInstance<GameBalance>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(balance);

        [Test]
        public void Launch_MatchesGdd()
        {
            Assert.AreEqual(2, balance.maxLaunches);
            Assert.AreEqual(7f, balance.maxLaunchHeight);
            Assert.AreEqual(1.5f, balance.minLaunchHeight);
            Assert.IsTrue(balance.groundLaunchConsumesCharge, "phóng từ đất trừ lượt (#39)");
            Assert.AreEqual(0.2f, balance.tapMaxDuration);
            Assert.AreEqual(25f, balance.diveSpeed);
            Assert.AreEqual(2, balance.MaxLaunchesFor(Rarity.Common));
            Assert.AreEqual(3, balance.MaxLaunchesFor(Rarity.Legendary), "Legendary +1 lượt");
            Assert.AreEqual(3f, balance.maxDragDistance);
            Assert.AreEqual(0.2f, balance.aimSlowMoScale);
            Assert.AreEqual(0.5f, balance.landingNormalThreshold);
            Assert.AreEqual(0.6f, balance.wallBounceFactor);
            Assert.AreEqual(0.05f, balance.landingMaxVerticalSpeed);
            Assert.AreEqual(0.05f, balance.landingSurfaceTolerance);
            Assert.AreEqual(1, balance.itemClearance);
            Assert.IsNull(typeof(GameBalance).GetField("playerColliderRadius"), "collider player tính từ sprite (#38)");
            Assert.IsNull(typeof(GameBalance).GetField("launchRefillOnFruit"), "ăn quả không hồi lượt (#34)");
            Assert.AreEqual(1, balance.launchRefillOnKill);
            Assert.AreEqual(0.5f, balance.stompNormalThreshold);
            Assert.AreEqual(6f, balance.stompBounceVelocity);
        }

        [Test]
        public void ComboAndScore_MatchGdd()
        {
            Assert.AreEqual(1f, balance.comboBaseMultiplier);
            Assert.AreEqual(5, balance.comboStartLaunches);
            Assert.AreEqual(1.5f, balance.comboStartMultiplier);
            Assert.AreEqual(10, balance.comboMaxLaunches);
            Assert.AreEqual(2f, balance.comboMaxMultiplier);
            Assert.AreEqual(10, balance.fruitPoints);
            Assert.AreEqual(25, balance.enemyKillPoints);
            Assert.AreEqual(0, balance.fruitCoinPoints);
            Assert.AreEqual(1f, balance.heightPointsPerUnit);
        }

        [TestCase(StageType.SpeedRush, 150f, 100f, 0f, 0f)]
        [TestCase(StageType.Survival, 250f, 20f, 45f, 35f)]
        [TestCase(StageType.Hybrid, 300f, 50f, 25f, 25f)]
        [TestCase(StageType.Boss, 150f, 40f, 30f, 30f)]
        public void Stages_MatchGdd(StageType type, float height, float fruit, float enemy, float hazard)
        {
            var stage = balance.GetStage(type);
            Assert.AreEqual(height, stage.heightToPortal);
            Assert.AreEqual(fruit, stage.fruitRate);
            Assert.AreEqual(enemy, stage.enemyRate);
            Assert.AreEqual(hazard, stage.hazardRate);
            Assert.AreEqual(100f, stage.RateSum, 0.0001f);
        }

        [Test]
        public void StageTimingAndRevive_MatchGdd()
        {
            Assert.AreEqual(4, balance.stagesPerRun);
            Assert.AreEqual(balance.stagesPerRun, balance.stages.Length);
            CollectionAssert.AreEqual(new[] { StageType.Hybrid }, balance.timedStages, "Đồng hồ chỉ ở ải 3 (Hybrid).");
            Assert.AreEqual(120f, balance.stageTimeLimitSeconds);
            Assert.AreEqual(15f, balance.timerReviveBonusSeconds);
            Assert.AreEqual(10f, balance.timerWarningSeconds);
            Assert.AreEqual(50f, balance.checkpointSpacing);
            Assert.AreEqual(5f, balance.spawnIntervalY);
            Assert.AreEqual(5f, balance.reviveCountdownSeconds);
            Assert.AreEqual(2f, balance.reviveInvulnerableSeconds);
            Assert.AreEqual(1, balance.adRevivesPerRun);
            Assert.AreEqual(0.5f, balance.reviveOverlayAlphaMin);
            Assert.AreEqual(0.7f, balance.reviveOverlayAlphaMax);
            Assert.IsFalse(balance.shieldBlocksFall);
        }

        [Test]
        public void EconomyAndGacha_MatchGdd()
        {
            Assert.AreEqual(100, balance.pointsPerFruitCoin);
            Assert.AreEqual(2f, balance.fullRunCoinMultiplier);
            Assert.AreEqual(1, balance.badgesPerFullRun);
            Assert.AreEqual(1f, balance.lossCoinKeepRatio);
            Assert.AreEqual(500, balance.singlePullCost);
            Assert.AreEqual(4500, balance.tenPullCost);
            Assert.AreEqual(10, balance.tenPullCount);
            Assert.AreEqual(50, balance.pityPulls);
            Assert.AreEqual(0.5f, balance.duplicateRefundRatio);
            Assert.AreEqual(70f, balance.gachaRates[Rarity.Common]);
            Assert.AreEqual(20f, balance.gachaRates[Rarity.Rare]);
            Assert.AreEqual(9f, balance.gachaRates[Rarity.Epic]);
            Assert.AreEqual(1f, balance.gachaRates[Rarity.Legendary]);
            Assert.AreEqual(100f, balance.gachaRates.Sum, 0.0001f);
        }

        [Test]
        public void DuplicateRefund_IsHalfOfPricePaidPerPull()
        {
            Assert.AreEqual(250f, balance.singlePullCost * balance.duplicateRefundRatio);
            Assert.AreEqual(225f, (float)balance.tenPullCost / balance.tenPullCount * balance.duplicateRefundRatio);
        }

        [Test]
        public void ShopPrices_MatchGdd()
        {
            Assert.AreEqual(2000f, balance.shopPrices[Rarity.Common]);
            Assert.AreEqual(4000f, balance.shopPrices[Rarity.Rare]);
            Assert.AreEqual(7000f, balance.shopPrices[Rarity.Epic]);
            Assert.AreEqual(10000f, balance.shopPrices[Rarity.Legendary]);
        }

        [TestCase(Rarity.Common, 0f, 0f, 0, 0)]
        [TestCase(Rarity.Rare, 0.05f, 0f, 0, 0)]
        [TestCase(Rarity.Epic, 0.05f, 0.05f, 0, 0)]
        [TestCase(Rarity.Legendary, 0.10f, 0f, 1, 1)]
        public void SkinBuffs_MatchGdd(Rarity rarity, float coin, float heightBonus, int launches, int shields)
        {
            var buff = balance.GetSkinBuff(rarity);
            Assert.AreEqual(coin, buff.coinBonus, 0.0001f);
            Assert.AreEqual(heightBonus, buff.launchHeightBonus, 0.0001f);
            Assert.AreEqual(launches, buff.extraLaunches);
            Assert.AreEqual(shields, buff.shieldsPerStage);
        }

        [TestCase("Classic_Cat", Rarity.Common)]
        [TestCase("Panda_Poinpy", Rarity.Common)]
        [TestCase("Dino_Poinpy", Rarity.Common)]
        [TestCase("Sakura_Cat", Rarity.Rare)]
        [TestCase("Angel_Poinpy", Rarity.Rare)]
        [TestCase("Galaxy_Cat", Rarity.Epic)]
        [TestCase("Devil_Poinpy", Rarity.Epic)]
        [TestCase("Golden_King", Rarity.Legendary)]
        public void SkinRarities_MatchGdd(string skin, Rarity expected)
        {
            Assert.IsTrue(balance.TryGetSkinRarity(skin, out var rarity));
            Assert.AreEqual(expected, rarity);
        }

        [Test]
        public void DefaultSkin_IsClassicCat()
        {
            Assert.AreEqual("Classic_Cat", balance.defaultSkinId);
            Assert.AreEqual(8, balance.skinRarities.Length);
        }

        [Test]
        public void RoguelikeAndCoop_MatchGdd()
        {
            Assert.AreEqual(1f, balance.roguelikeLaunchHeightBonus, "+1 unit maxLaunchHeight (#42)");
            Assert.IsNull(typeof(GameBalance).GetField("roguelikeLaunchForceBonus"), "buff phóng tính theo độ cao (#42)");
            Assert.AreEqual(2.5f, balance.roguelikeFruitMagnetRadius, "#44");
            Assert.AreEqual(1, balance.roguelikeExtraLaunches);
            Assert.AreEqual(2, balance.roguelikeExtraLaunchesCap, "#43");
            Assert.AreEqual(0.20f, balance.roguelikeCoinBonus, 0.0001f);
            Assert.AreEqual(0.20f, balance.roguelikeRopeRangeBonus, 0.0001f);
            Assert.AreEqual(1, balance.roguelikeExtraLifeCount);
            Assert.AreEqual(3, balance.buffChoicesPerStage);
            Assert.IsTrue(balance.roguelikeBuffsStack);
            Assert.AreEqual(2, balance.noRepeatBiomeMinUnlocked);
            Assert.AreEqual(0.1f, balance.teamRescueBonusPerSave, 0.0001f);
            Assert.AreEqual(1.5f, balance.teamMultiplierCap);
            Assert.IsTrue(balance.coopLoseOnlyWhenBothFall);
        }

        [Test]
        public void Phase2Generation_Defaults()
        {
            Assert.AreEqual(10, balance.chunkWidthCells);
            Assert.AreEqual(balance.levelWidth, balance.chunkWidthCells + 2, "lòng màn + 2 tường = levelWidth");
            Assert.Less(balance.maxPlatformGap, balance.maxLaunchHeight, "luôn leo được bằng 1 cú phóng");
            Assert.AreEqual(60f, balance.wallBounceEveryHeight);
            Assert.AreEqual(3, balance.safeLandingCells);
            Assert.AreEqual(0f, balance.GetMovingHazardShare(StageType.SpeedRush));
            Assert.AreEqual(0.5f, balance.GetMovingHazardShare(StageType.Survival));
            Assert.AreEqual(0.3f, balance.GetMovingHazardShare(StageType.Hybrid), 0.0001f);
            Assert.AreEqual(0.3f, balance.GetMovingHazardShare(StageType.Boss), 0.0001f);
            Assert.AreEqual(0f, balance.cameraFallMargin, "#41: chân player thấp hơn đáy camera là chết, không có lề");
        }

        [TestCase("King_Slime")]
        [TestCase("Bat_King")]
        [TestCase("Lava_Golem")]
        public void Bosses_HaveBalance_MatchGdd(string bossId)
        {
            var boss = balance.GetBoss(bossId);
            Assert.AreEqual(1.4f, boss.telegraphSeconds, 1e-4f, "cảnh báo 1.4s (#46 ≥1s, giảm độ khó sau test tay)");
            Assert.AreEqual(3.5f, boss.skillCooldownSeconds, 1e-4f);
            Assert.GreaterOrEqual(boss.shockwaveCount, 1);
            Assert.Greater(balance.bossWidthRatio, 0.3f, "boss rộng 30–60% bề ngang màn (người dùng tinh chỉnh 0.42)");
            Assert.Less(balance.bossWidthRatio, 0.61f);
            Assert.Greater(balance.bossHudReserveRatio, 0f);
            Assert.Greater(balance.bossPortalClearance, 0f);
            Assert.AreEqual(0.25f, balance.bossIntensityBonus, 1e-4f);
            Assert.AreEqual(2, balance.bossMaxShockwaveRows);
            Assert.AreEqual(2, balance.bossMaxMinions);
            Assert.AreEqual(6f, balance.bossMinPlayerGap, 1e-4f);
            Assert.AreEqual(0.5f, balance.bossWallMargin, 1e-4f);
        }

        [Test]
        public void GetBoss_Unknown_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => balance.GetBoss("Nope"));
        }
    }
}
