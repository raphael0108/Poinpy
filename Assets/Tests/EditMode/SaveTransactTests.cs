using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests
{
    /// <summary>SaveSystem.Transact: chạy trên bản sao, chỉ thay Data + ghi một lần khi thành công.</summary>
    public class SaveTransactTests
    {
        private string dir;
        private GameObject host;
        private SaveSystem system;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "poinpy_tx_" + Path.GetRandomFileName());
            host = new GameObject("SaveTransactTests");
            system = host.AddComponent<SaveSystem>();
            system.Init(new SaveStore(dir, null));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        [Test]
        public void ReturnFalse_LeavesDataUntouched_AndNoChangedEvent()
        {
            var before = system.Data;
            var changed = 0;
            system.Changed += () => changed++;

            var ok = system.Transact(d =>
            {
                d.coins = 999;
                d.ownedSkins.Add("Golden_King");
                return false;
            });

            Assert.IsFalse(ok);
            Assert.AreSame(before, system.Data);
            Assert.AreEqual(0, system.Data.coins);
            Assert.AreEqual(1, system.Data.ownedSkins.Count);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void Exception_RollsBack()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Giao dịch lỗi"));
            var ok = system.Transact(d =>
            {
                d.coins = 5;
                throw new System.InvalidOperationException("boom");
            });
            Assert.IsFalse(ok);
            Assert.AreEqual(0, system.Data.coins);
        }

        [Test]
        public void ReturnTrue_AppliesAndFiresChangedOnce()
        {
            var changed = 0;
            system.Changed += () => changed++;

            var ok = system.Transact(d =>
            {
                d.coins = 1234;
                d.gachaPity = 7;
                SkinInventory.Grant(d, "Panda_Poinpy");
                d.equippedSkin = "Panda_Poinpy";
                return true;
            });

            Assert.IsTrue(ok);
            Assert.AreEqual(1, changed);
            Assert.AreEqual(1234, system.Data.coins);
            Assert.AreEqual(7, system.Data.gachaPity);
            Assert.IsTrue(SkinInventory.Owns(system.Data, "Panda_Poinpy"));
        }

        [Test]
        public void Persisted_OwnedEquippedPity_SurviveReload()
        {
            system.Transact(d =>
            {
                d.coins = 321;
                d.gachaPity = 37;
                SkinInventory.Grant(d, "Golden_King");
                d.equippedSkin = "Golden_King";
                return true;
            });

            var loaded = new SaveStore(dir, null).Load();
            Assert.AreEqual(321, loaded.coins);
            Assert.AreEqual(37, loaded.gachaPity);
            Assert.AreEqual("Golden_King", loaded.equippedSkin);
            CollectionAssert.Contains(loaded.ownedSkins, "Golden_King");
        }
    }
}
