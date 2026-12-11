using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Sở hữu / trang bị / làm sạch skin trên SaveData.</summary>
    public class SkinInventoryTests
    {
        private const string Default = "Classic_Cat";

        private SkinCatalog catalog;
        private readonly List<Object> created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            catalog = ScriptableObject.CreateInstance<SkinCatalog>();
            var skins = new List<SkinDefinition>();
            foreach (var id in new[] { Default, "Panda_Poinpy", "Golden_King" })
            {
                var s = ScriptableObject.CreateInstance<SkinDefinition>();
                s.skinId = id;
                created.Add(s);
                skins.Add(s);
            }
            catalog.SetSkins(skins.ToArray());
            created.Add(catalog);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        [Test]
        public void Grant_NewTrue_DuplicateFalse()
        {
            var d = SaveData.CreateDefault();
            Assert.IsTrue(SkinInventory.Grant(d, "Panda_Poinpy"));
            Assert.IsFalse(SkinInventory.Grant(d, "Panda_Poinpy"));
            Assert.IsFalse(SkinInventory.Grant(d, ""));
            Assert.AreEqual(2, d.ownedSkins.Count);
            Assert.IsTrue(SkinInventory.Owns(d, "Panda_Poinpy"));
        }

        [Test]
        public void TryEquip_OnlyOwnedAndInCatalog()
        {
            var d = SaveData.CreateDefault();
            Assert.IsFalse(SkinInventory.TryEquip(d, catalog, "Panda_Poinpy"), "chưa sở hữu");
            Assert.AreEqual(Default, d.equippedSkin);

            SkinInventory.Grant(d, "Panda_Poinpy");
            Assert.IsTrue(SkinInventory.TryEquip(d, catalog, "Panda_Poinpy"));
            Assert.AreEqual("Panda_Poinpy", d.equippedSkin);

            SkinInventory.Grant(d, "Ma_Khong_Co");
            Assert.IsFalse(SkinInventory.TryEquip(d, catalog, "Ma_Khong_Co"), "không có trong catalog");
            Assert.AreEqual("Panda_Poinpy", d.equippedSkin);
        }

        [Test]
        public void Sanitize_CleanData_NoChange()
        {
            var d = SaveData.CreateDefault();
            Assert.IsFalse(SkinInventory.Sanitize(d, catalog, Default));
        }

        [Test]
        public void Sanitize_AddsDefault_DropsEmptyDuplicateAndUnknown()
        {
            var d = new SaveData
            {
                ownedSkins = new List<string> { "Panda_Poinpy", "", "Panda_Poinpy", "Ma_Khong_Co", null },
                equippedSkin = "Panda_Poinpy",
            };
            Assert.IsTrue(SkinInventory.Sanitize(d, catalog, Default));
            CollectionAssert.AreEqual(new[] { Default, "Panda_Poinpy" }, d.ownedSkins);
            Assert.AreEqual("Panda_Poinpy", d.equippedSkin);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Golden_King")] // có trong catalog nhưng chưa sở hữu
        [TestCase("Ma_Khong_Co")]
        public void Sanitize_BadEquipped_BecomesDefault(string equipped)
        {
            var d = SaveData.CreateDefault();
            d.equippedSkin = equipped;
            Assert.IsTrue(SkinInventory.Sanitize(d, catalog, Default));
            Assert.AreEqual(Default, d.equippedSkin);
        }

        [Test]
        public void Sanitize_NullList_Recovers()
        {
            var d = new SaveData { ownedSkins = null, equippedSkin = null };
            Assert.IsTrue(SkinInventory.Sanitize(d, catalog, Default));
            CollectionAssert.AreEqual(new[] { Default }, d.ownedSkins);
        }

        [Test]
        public void Catalog_IdsByRarity_AndFind()
        {
            Assert.IsNotNull(catalog.Find("Golden_King"));
            Assert.IsNull(catalog.Find("nope"));
            Assert.IsNull(catalog.Find(null));
            Assert.AreEqual(4, catalog.IdsByRarity().Length);
        }
    }
}
