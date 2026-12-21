using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    public class BuffShopRulesTests
    {
        private const int Ppc = 100;
        private static BuffRules Rules => new BuffRules(1f, 2.5f, 1, 1, 2, 0.2f, 0.2f);
        private static readonly int[] Prices = { 4, 3, 6, 5, 2, 4 };
        private static BuffShopRules Shop => new BuffShopRules(Prices, 1);
        private static RunState NewRun() => new RunState(0, 42, 4, Rules);

        private static readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private static RoguelikeBuff Buff(BuffEffect effect)
        {
            var buff = ScriptableObject.CreateInstance<RoguelikeBuff>();
            buff.effect = effect;
            created.Add(buff);
            return buff;
        }

        [Test]
        public void BasePrices_FollowPlan_CheapCoinBonus_ExpensiveExtraLife()
        {
            Assert.AreEqual(2, Shop.PriceFor(BuffEffect.CoinBonus, 0));
            Assert.AreEqual(3, Shop.PriceFor(BuffEffect.FruitMagnet, 0));
            Assert.AreEqual(4, Shop.PriceFor(BuffEffect.LaunchHeight, 0));
            Assert.AreEqual(5, Shop.PriceFor(BuffEffect.ExtraLaunch, 0));
            Assert.AreEqual(6, Shop.PriceFor(BuffEffect.ExtraLife, 0));
        }

        [Test]
        public void Price_RisesPerOwnedCopy()
        {
            Assert.AreEqual(5, Shop.PriceFor(BuffEffect.LaunchHeight, 1));
            Assert.AreEqual(6, Shop.PriceFor(BuffEffect.LaunchHeight, 2));
            var owned = new RunBuffs(Rules);
            owned.Add(BuffEffect.LaunchHeight);
            var quote = Shop.Quote(new[] { Buff(BuffEffect.LaunchHeight), Buff(BuffEffect.CoinBonus) }, owned, 10);
            Assert.AreEqual(5, quote[0].Amount);
            Assert.AreEqual(2, quote[1].Amount);
        }

        [Test]
        public void Quote_MarksAffordable_ByCoinsOnHand()
        {
            var choices = new[] { Buff(BuffEffect.CoinBonus), Buff(BuffEffect.LaunchHeight), Buff(BuffEffect.ExtraLife) };
            var quote = Shop.Quote(choices, new RunBuffs(Rules), 4);
            Assert.IsTrue(quote[0].Affordable, "2 ≤ 4");
            Assert.IsTrue(quote[1].Affordable, "4 ≤ 4 (vừa đủ)");
            Assert.IsFalse(quote[2].Affordable, "6 > 4");
            Assert.AreEqual(2, quote[2].Missing(4));
            Assert.AreEqual(0, quote[1].Missing(4));
            foreach (var p in quote) Assert.IsFalse(p.Free, "run thật không có thẻ miễn phí.");
            Assert.IsFalse(BuffShopRules.AnyAffordable(Shop.Quote(choices, new RunBuffs(Rules), 0)), "0 coin thì không thẻ nào mua được (chỉ Bỏ qua).");
        }

        [Test]
        public void Tutorial_FlatPrice_EnoughCoins_NoFreeCard()
        {
            var quote = BuffShopRules.QuoteFlat(3, 2, 2, guaranteeFree: true);
            Assert.AreEqual(3, quote.Count);
            foreach (var p in quote)
            {
                Assert.AreEqual(2, p.Amount);
                Assert.AreEqual(2, p.Cost);
                Assert.IsTrue(p.Affordable);
                Assert.IsFalse(p.Free);
            }
        }

        [Test]
        public void Tutorial_NotEnoughCoins_OneFreeCard_AlwaysPassable()
        {
            foreach (var coins in new[] { 0, 1 })
            {
                var quote = BuffShopRules.QuoteFlat(3, 2, coins, guaranteeFree: true);
                Assert.IsTrue(quote[0].Free, $"{coins} coin: thẻ đầu phải miễn phí.");
                Assert.IsTrue(quote[0].Affordable);
                Assert.AreEqual(0, quote[0].Cost);
                Assert.AreEqual(2, quote[0].Amount, "vẫn ghi giá gốc.");
                Assert.IsFalse(quote[1].Affordable);
                Assert.IsFalse(quote[2].Affordable);
                Assert.IsTrue(BuffShopRules.AnyAffordable(quote));
            }
            Assert.IsFalse(BuffShopRules.QuoteFlat(3, 2, 0, guaranteeFree: false)[0].Free);
        }

        [Test]
        public void TrySpend_DeductsCompletedCoins_RefusesWhenShort()
        {
            var run = NewRun();
            run.CompleteStage(5, 0d);
            Assert.IsTrue(run.TrySpend(3));
            Assert.AreEqual(2, run.CompletedCoins);
            Assert.AreEqual(3, run.SpentCoins);
            Assert.IsFalse(run.TrySpend(3), "thiếu coin không được mua.");
            Assert.AreEqual(2, run.CompletedCoins, "mua hụt không trừ.");
            Assert.IsFalse(run.TrySpend(-1));
            Assert.IsTrue(run.TrySpend(0), "Bỏ qua / thẻ miễn phí: giá 0 không trừ.");
            Assert.AreEqual(2, run.CompletedCoins);
            Assert.AreEqual(3, run.SpentCoins);
        }

        [Test]
        public void Skip_SpendsNothing_SettlementSeesAllCoins()
        {
            var run = NewRun();
            run.CompleteStage(5, 0d);
            var rewards = new RunRewards();
            RunSettlement.TrySettle(rewards, run, 0, 0d, 0f, Ppc, 2f, 1, out var coins, out _);
            Assert.AreEqual(5, coins);
            Assert.AreEqual(0, run.SpentCoins);
        }

        [Test]
        public void Settlement_Loss_UsesCoinsLeftAfterBuying()
        {
            var run = NewRun();
            run.CompleteStage(5, 0d);
            Assert.IsTrue(run.TrySpend(4));
            run.Fail();
            var rewards = new RunRewards();
            RunSettlement.TrySettle(rewards, run, 3, 250d, 0f, Ppc, 2f, 1, out var coins, out _);
            Assert.AreEqual(1 + 3 + 2, coins, "1 coin còn lại + 3 ải đang chơi + 250/100 điểm.");
        }

        [Test]
        public void Settlement_Win_DoublesOnlyCoinsLeft()
        {
            var run = NewRun();
            run.CompleteStage(6, 0d);
            Assert.IsTrue(run.TrySpend(4));
            for (var i = 0; i < 3; i++) run.CompleteStage(1, 0d);
            Assert.IsTrue(run.Won);
            var rewards = new RunRewards();
            RunSettlement.TrySettle(rewards, run, 0, 0d, 0f, Ppc, 2f, 1, out var coins, out _);
            Assert.AreEqual((2 + 3) * 2, coins);
            Assert.IsFalse(run.TrySpend(1), "run đã kết thúc thì không mua nữa.");
        }

        [Test]
        public void Balance_DefaultsAndAsset_HavePricesForEveryEffect()
        {
            var defaults = ScriptableObject.CreateInstance<GameBalance>();
            created.Add(defaults);
            var asset = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            Assert.IsNotNull(asset);
            foreach (var b in new[] { defaults, asset })
            {
                CollectionAssert.AreEqual(Prices, b.buffPrices, "giá theo BuffEffect: LaunchHeight 4, Magnet 3, Life 6, Launch 5, Coin 2, Rope 4.");
                Assert.AreEqual(System.Enum.GetValues(typeof(BuffEffect)).Length, b.buffPrices.Length);
                Assert.AreEqual(1, b.buffPriceIncreasePerOwned);
                Assert.AreEqual(2, b.tutorialBuffPrice, "Q9: tutorial buff giá 2 coin.");
                Assert.AreEqual(4, BuffShopRules.FromBalance(b).PriceFor(BuffEffect.LaunchHeight, 0));
            }
        }
    }
}
