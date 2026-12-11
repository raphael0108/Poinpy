using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Shop: giá theo độ hiếm, không trừ khi đã sở hữu / thiếu coin, không tự trang bị.</summary>
    public class ShopServiceTests
    {
        private GameBalance balance;
        private ShopService shop;

        [SetUp]
        public void SetUp()
        {
            balance = ScriptableObject.CreateInstance<GameBalance>();
            shop = ShopService.FromBalance(balance);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(balance);

        private static SaveData Save(int coins)
        {
            var d = SaveData.CreateDefault();
            d.coins = coins;
            return d;
        }

        [Test]
        public void Prices_MatchGdd()
        {
            Assert.AreEqual(2000, shop.Price(Rarity.Common));
            Assert.AreEqual(4000, shop.Price(Rarity.Rare));
            Assert.AreEqual(7000, shop.Price(Rarity.Epic));
            Assert.AreEqual(10000, shop.Price(Rarity.Legendary));
        }

        [Test]
        public void Buy_ExactCoins_DeductsPrice_Owns_DoesNotEquip()
        {
            var d = Save(2000);
            Assert.AreEqual(ShopResult.Ok, shop.TryBuy(d, "Panda_Poinpy", Rarity.Common));
            Assert.AreEqual(0, d.coins);
            CollectionAssert.Contains(d.ownedSkins, "Panda_Poinpy");
            Assert.AreEqual("Classic_Cat", d.equippedSkin, "mua không tự trang bị (Q8)");
        }

        [Test]
        public void Buy_AlreadyOwned_DoesNotCharge()
        {
            var d = Save(99999);
            Assert.AreEqual(ShopResult.AlreadyOwned, shop.TryBuy(d, "Classic_Cat", Rarity.Common));
            Assert.AreEqual(99999, d.coins);
            Assert.AreEqual(1, d.ownedSkins.Count);
        }

        [Test]
        public void Buy_OneCoinShort_ChangesNothing()
        {
            var d = Save(3999);
            var before = JsonUtility.ToJson(d);
            Assert.AreEqual(ShopResult.NotEnoughCoins, shop.TryBuy(d, "Sakura_Cat", Rarity.Rare));
            Assert.AreEqual(before, JsonUtility.ToJson(d));
        }

        [Test]
        public void Buy_UnknownSkin_ReturnsUnknown()
        {
            var d = Save(99999);
            Assert.AreEqual(ShopResult.Unknown, shop.TryBuy(d, "", Rarity.Common));
            Assert.AreEqual(ShopResult.Unknown, shop.TryBuy(d, (SkinDefinition)null));
            Assert.AreEqual(99999, d.coins);
        }

        [Test]
        public void Buy_ByDefinition_UsesItsRarityPrice()
        {
            var def = ScriptableObject.CreateInstance<SkinDefinition>();
            def.skinId = "Golden_King";
            def.rarity = Rarity.Legendary;
            try
            {
                var d = Save(10_000);
                Assert.AreEqual(ShopResult.Ok, shop.TryBuy(d, def));
                Assert.AreEqual(0, d.coins);
            }
            finally { Object.DestroyImmediate(def); }
        }
    }
}
