using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>SaveSystem.TryGachaPull / TryBuySkin / TryEquipSkin: một lần ghi, thất bại không đổi gì, sống qua tải lại.</summary>
    public class SaveMetaHelpersTests
    {
        private string dir;
        private GameObject host;
        private SaveSystem system;
        private GameBalance balance;
        private SkinCatalog catalog;
        private SkinDefinition panda, golden;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "poinpy_meta_" + Path.GetRandomFileName());
            host = new GameObject("SaveMetaHelpersTests");
            system = host.AddComponent<SaveSystem>();
            system.Init(new SaveStore(dir, null));
            balance = ScriptableObject.CreateInstance<GameBalance>();
            panda = Skin("Panda_Poinpy", Rarity.Common);
            golden = Skin("Golden_King", Rarity.Legendary);
            catalog = ScriptableObject.CreateInstance<SkinCatalog>();
            catalog.SetSkins(new[] { Skin("Classic_Cat", Rarity.Common), panda, golden });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(balance);
            Object.DestroyImmediate(catalog);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        private static SkinDefinition Skin(string id, Rarity rarity)
        {
            var s = ScriptableObject.CreateInstance<SkinDefinition>();
            s.skinId = id;
            s.rarity = rarity;
            return s;
        }

        private SaveData Reload() => new SaveStore(dir, null).Load();

        [Test]
        public void TryGachaPull_Success_CommitsOnce_AndSurvivesReload()
        {
            system.Data.coins = 4500;
            var gacha = new GachaService(GachaConfig.FromBalance(balance), catalog.IdsByRarity(), new SeededRandom(2));
            var changed = 0;
            system.Changed += () => changed++;

            Assert.IsTrue(system.TryGachaPull(gacha, GachaKind.Ten, out var report));
            Assert.AreEqual(1, changed);
            Assert.AreEqual(report.CoinsAfter, system.Data.coins);

            var disk = Reload();
            Assert.AreEqual(system.Data.coins, disk.coins);
            Assert.AreEqual(system.Data.gachaPity, disk.gachaPity);
            CollectionAssert.AreEquivalent(system.Data.ownedSkins, disk.ownedSkins);
        }

        [Test]
        public void TryGachaPull_NotEnoughCoins_NoChangeNoEvent()
        {
            system.Data.coins = 499;
            var gacha = new GachaService(GachaConfig.FromBalance(balance), catalog.IdsByRarity(), new SeededRandom(2));
            var changed = 0;
            system.Changed += () => changed++;
            Assert.IsFalse(system.TryGachaPull(gacha, GachaKind.Single, out var report));
            Assert.IsNull(report);
            Assert.AreEqual(499, system.Data.coins);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void TryBuySkin_PersistsPurchase_AndFailureLeavesSave()
        {
            var shop = ShopService.FromBalance(balance);
            system.Data.coins = 2000;
            Assert.AreEqual(ShopResult.Ok, system.TryBuySkin(shop, panda));
            Assert.AreEqual(0, system.Data.coins);
            Assert.IsTrue(SkinInventory.Owns(Reload(), "Panda_Poinpy"));
            Assert.AreEqual(0, Reload().coins);

            Assert.AreEqual(ShopResult.AlreadyOwned, system.TryBuySkin(shop, panda));
            Assert.AreEqual(ShopResult.NotEnoughCoins, system.TryBuySkin(shop, golden));
            Assert.AreEqual(0, system.Data.coins);
        }

        [Test]
        public void TryEquipSkin_OnlyOwned_AndPersists()
        {
            Assert.IsFalse(system.TryEquipSkin(catalog, "Panda_Poinpy"), "chưa sở hữu");
            Assert.AreEqual("Classic_Cat", system.Data.equippedSkin);

            SkinInventory.Grant(system.Data, "Panda_Poinpy");
            Assert.IsTrue(system.TryEquipSkin(catalog, "Panda_Poinpy"));
            Assert.AreEqual("Panda_Poinpy", Reload().equippedSkin);
            Assert.IsFalse(system.TryEquipSkin(catalog, "Nope"));
        }
    }
}
