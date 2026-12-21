using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Tests
{
    public class SaveStoreTests
    {
        private class FakePrefs : IPrefs
        {
            public readonly Dictionary<string, int> Values = new Dictionary<string, int>();
            public bool HasKey(string key) => Values.ContainsKey(key);
            public int GetInt(string key, int defaultValue) => Values.TryGetValue(key, out var v) ? v : defaultValue;
            public void SetInt(string key, int value) => Values[key] = value;
            public void Flush() { }
        }

        private string dir;
        private FakePrefs prefs;
        private SaveStore store;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "poinpy_save_" + Path.GetRandomFileName());
            prefs = new FakePrefs();
            store = new SaveStore(dir, prefs);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        [Test]
        public void Load_NoFile_ReturnsDefaults()
        {
            var d = store.Load();
            Assert.AreEqual(SaveData.CurrentVersion, d.version);
            Assert.AreEqual(0, d.coins);
            Assert.AreEqual(0, d.badges);
            CollectionAssert.AreEqual(new[] { "Classic_Cat" }, d.ownedSkins);
            Assert.AreEqual("Classic_Cat", d.equippedSkin);
            Assert.AreEqual(1, d.unlockedBiomeCount);
            Assert.AreEqual(0, d.gachaPity);
            Assert.IsFalse(d.ftueCompleted);
            Assert.AreEqual("vi", d.settings.language);
        }

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            var d = store.Load();
            d.coins = 1234;
            d.badges = 2;
            d.ownedSkins.Add("Golden_King");
            d.equippedSkin = "Golden_King";
            d.unlockedBiomeCount = 3;
            d.lastBiomeIndex = 1;
            d.gachaPity = 17;
            d.settings.language = "en";
            d.settings.musicVolume = 0.25f;
            store.Save(d);

            var loaded = new SaveStore(dir, prefs).Load();
            Assert.AreEqual(1234, loaded.coins);
            Assert.AreEqual(2, loaded.badges);
            CollectionAssert.AreEqual(new[] { "Classic_Cat", "Golden_King" }, loaded.ownedSkins);
            Assert.AreEqual("Golden_King", loaded.equippedSkin);
            Assert.AreEqual(3, loaded.unlockedBiomeCount);
            Assert.AreEqual(1, loaded.lastBiomeIndex);
            Assert.AreEqual(17, loaded.gachaPity);
            Assert.AreEqual("en", loaded.settings.language);
            Assert.AreEqual(0.25f, loaded.settings.musicVolume, 1e-6f);
        }

        [Test]
        public void Save_LeavesNoTempFile_AndKeepsBackupOnOverwrite()
        {
            var d = store.Load();
            store.Save(d);
            Assert.IsFalse(File.Exists(store.TempPath));
            Assert.IsFalse(File.Exists(store.BackupPath), "lần ghi đầu chưa có bản cũ");

            d.coins = 5;
            store.Save(d);
            Assert.IsFalse(File.Exists(store.TempPath));
            Assert.IsTrue(File.Exists(store.BackupPath));
        }

        [Test]
        public void Load_CorruptMainFile_FallsBackToBackup()
        {
            var d = store.Load();
            d.coins = 100;
            store.Save(d);
            d.coins = 200;
            store.Save(d);

            File.WriteAllText(store.FilePath, "{ this is not json");
            var loaded = store.Load();
            Assert.AreEqual(100, loaded.coins);
        }

        [Test]
        public void Load_CorruptEverything_ReturnsDefaultsWithoutThrowing()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(store.FilePath, "garbage");
            File.WriteAllText(store.BackupPath, "");
            SaveData loaded = null;
            Assert.DoesNotThrow(() => loaded = store.Load());
            Assert.AreEqual("Classic_Cat", loaded.equippedSkin);
            Assert.AreEqual(0, loaded.coins);
        }

        [Test]
        public void Load_LeftoverTempFile_IsIgnored()
        {
            var d = store.Load();
            d.coins = 50;
            store.Save(d);
            File.WriteAllText(store.TempPath, "{ \"coins\": 999999 }");

            Assert.AreEqual(50, store.Load().coins);
        }

        [Test]
        public void Migrate_V0File_MissingFields_GetsDefaultsAndVersion()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(store.FilePath, "{\"coins\": 77}");

            var d = store.Load();
            Assert.AreEqual(SaveData.CurrentVersion, d.version);
            Assert.AreEqual(77, d.coins);
            CollectionAssert.Contains(d.ownedSkins, "Classic_Cat");
            Assert.AreEqual("Classic_Cat", d.equippedSkin);
            Assert.AreEqual(1, d.unlockedBiomeCount);
            Assert.IsNotNull(d.settings);
        }

        [Test]
        public void Migrate_RepairsInvalidData()
        {
            var d = new SaveData
            {
                version = SaveData.CurrentVersion,
                coins = -5,
                badges = -1,
                unlockedBiomeCount = 0,
                equippedSkin = "Golden_King",
                ownedSkins = new List<string> { "Sakura_Cat", "Sakura_Cat", "" },
            };
            var changed = SaveMigrator.Migrate(d);

            Assert.IsTrue(changed);
            Assert.AreEqual(0, d.coins);
            Assert.AreEqual(0, d.badges);
            Assert.AreEqual(1, d.unlockedBiomeCount);
            CollectionAssert.AreEqual(new[] { "Classic_Cat", "Sakura_Cat" }, d.ownedSkins);
            Assert.AreEqual("Classic_Cat", d.equippedSkin);
        }

        [Test]
        public void Migrate_ValidCurrentData_IsUnchanged()
        {
            var d = SaveData.CreateDefault();
            Assert.IsFalse(SaveMigrator.Migrate(d));
        }

        [Test]
        public void Migrate_FutureVersion_IsNotDowngraded()
        {
            var d = SaveData.CreateDefault();
            d.version = SaveData.CurrentVersion + 5;
            SaveMigrator.Migrate(d);
            Assert.AreEqual(SaveData.CurrentVersion + 5, d.version);
        }

        [Test]
        public void Load_V3File_UpgradesToV4_KeepsCoinsSkinsBadgesAndProgress()
        {
            const string v3 = "{\"version\":3,\"coins\":1234,\"badges\":3," +
                "\"ownedSkins\":[\"Classic_Cat\",\"Sakura_Cat\",\"Golden_King\"],\"equippedSkin\":\"Golden_King\"," +
                "\"unlockedBiomeCount\":3,\"lastBiomeIndex\":2,\"gachaPity\":7,\"ftueCompleted\":true," +
                "\"settings\":{\"musicVolume\":0.4,\"sfxVolume\":0.6,\"language\":\"en\",\"graphicsQuality\":1,\"showStageGoal\":false,\"screenShake\":false}," +
                "\"stats\":{\"runsPlayed\":12,\"runsWon\":4,\"fruits\":300,\"coinsPicked\":90,\"stomps\":55,\"bestCombo\":9,\"gachaPulls\":6,\"bossBiomeMask\":5,\"bestHeight\":812.5}," +
                "\"leaderboard\":[{\"score\":9000,\"biomeIndex\":2,\"won\":true,\"skinId\":\"Golden_King\",\"dateTicks\":638000000000000000}]," +
                "\"lastRunTicks\":638000000000000000," +
                "\"achievementsUnlocked\":[\"stomp_50\",\"first_win\"],\"achievementsClaimed\":[\"first_win\"]}";
            Directory.CreateDirectory(dir);
            File.WriteAllText(store.FilePath, v3);

            var d = store.Load();
            AssertV3DataKept(d);
            Assert.AreEqual(4, d.version);
            Assert.IsNotNull(d.seenEnemyKinds);
            Assert.IsEmpty(d.seenEnemyKinds);

            store.Save(d);
            var again = store.Load();
            AssertV3DataKept(again);
            Assert.AreEqual(4, again.version);
            Assert.IsFalse(SaveMigrator.Migrate(again));
        }

        private static void AssertV3DataKept(SaveData d)
        {
            Assert.AreEqual(1234, d.coins);
            Assert.AreEqual(3, d.badges);
            CollectionAssert.AreEqual(new[] { "Classic_Cat", "Sakura_Cat", "Golden_King" }, d.ownedSkins);
            Assert.AreEqual("Golden_King", d.equippedSkin);
            Assert.AreEqual(3, d.unlockedBiomeCount);
            Assert.AreEqual(2, d.lastBiomeIndex);
            Assert.AreEqual(7, d.gachaPity);
            Assert.IsTrue(d.ftueCompleted);
            Assert.AreEqual("en", d.settings.language);
            Assert.AreEqual(0.4f, d.settings.musicVolume, 1e-4f);
            Assert.AreEqual(0.6f, d.settings.sfxVolume, 1e-4f);
            Assert.AreEqual(1, d.settings.graphicsQuality);
            Assert.IsFalse(d.settings.showStageGoal);
            Assert.IsFalse(d.settings.screenShake);
            Assert.AreEqual(12, d.stats.runsPlayed);
            Assert.AreEqual(4, d.stats.runsWon);
            Assert.AreEqual(300, d.stats.fruits);
            Assert.AreEqual(90, d.stats.coinsPicked);
            Assert.AreEqual(55, d.stats.stomps);
            Assert.AreEqual(9, d.stats.bestCombo);
            Assert.AreEqual(6, d.stats.gachaPulls);
            Assert.AreEqual(5, d.stats.bossBiomeMask);
            Assert.AreEqual(812.5f, d.stats.bestHeight, 1e-3f);
            Assert.AreEqual(1, d.leaderboard.Count);
            Assert.AreEqual(9000, d.leaderboard[0].score);
            Assert.AreEqual("Golden_King", d.leaderboard[0].skinId);
            Assert.AreEqual(638000000000000000L, d.lastRunTicks);
            CollectionAssert.AreEqual(new[] { "stomp_50", "first_win" }, d.achievementsUnlocked);
            CollectionAssert.AreEqual(new[] { "first_win" }, d.achievementsClaimed);
        }

        [Test]
        public void Load_FirstRun_ImportsLegacyPlayerPrefs()
        {
            prefs.SetInt("FruitCoins", 420);
            prefs.SetInt("Biome_UnlockedCount", 2);
            prefs.SetInt("TutorialDone", 1);

            var d = store.Load();
            Assert.AreEqual(420, d.coins);
            Assert.AreEqual(2, d.unlockedBiomeCount);
            Assert.IsTrue(d.ftueCompleted);
        }

        [Test]
        public void Load_ExistingFile_DoesNotReimportLegacyPrefs()
        {
            store.Save(store.Load());
            prefs.SetInt("FruitCoins", 9999);
            Assert.AreEqual(0, store.Load().coins);
        }

        [Test]
        public void Save_WritesFtueToPlayerPrefs()
        {
            var d = store.Load();
            store.Save(d);
            Assert.AreEqual(0, prefs.GetInt(SaveStore.FtuePrefsKey, -1));

            d.ftueCompleted = true;
            store.Save(d);
            Assert.AreEqual(1, prefs.GetInt(SaveStore.FtuePrefsKey, -1));
            Assert.IsTrue(new SaveStore(dir, new FakePrefs()).Load().ftueCompleted, "JSON cũng chứa FTUE");
        }

        [Test]
        public void Load_FtueOnlyInPrefs_IsHonored()
        {
            store.Save(store.Load());
            prefs.SetInt(SaveStore.FtuePrefsKey, 1);
            Assert.IsTrue(store.Load().ftueCompleted);
        }

        [Test]
        public void Save_CallsAfterWrite_AfterPrefsFlush()
        {
            var order = new List<string>();
            var orderedPrefs = new OrderedPrefs(order);
            var withHook = new SaveStore(dir, orderedPrefs, SaveData.DefaultSkinId, () => order.Add("sync"));

            withHook.Save(withHook.Load());

            CollectionAssert.AreEqual(new[] { "flush", "sync" }, order, "đồng bộ phải sau prefs.Flush()");
        }

        [Test]
        public void Save_AfterWriteNull_StillSaves()
        {
            var d = store.Load();
            d.coins = 12;
            Assert.DoesNotThrow(() => store.Save(d));
            Assert.AreEqual(12, new SaveStore(dir, prefs).Load().coins);
        }

        [Test]
        public void Save_AfterWriteThrows_IsLogged_AndSaveSurvives()
        {
            var withHook = new SaveStore(dir, prefs, SaveData.DefaultSkinId, () => throw new System.InvalidOperationException("sync hỏng"));
            var d = withHook.Load();
            d.coins = 33;

            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("sync hỏng"));
            Assert.DoesNotThrow(() => withHook.Save(d));
            Assert.AreEqual(33, new SaveStore(dir, prefs).Load().coins);
        }

        private class OrderedPrefs : IPrefs
        {
            private readonly List<string> order;
            public OrderedPrefs(List<string> order) { this.order = order; }
            public bool HasKey(string key) => false;
            public int GetInt(string key, int defaultValue) => defaultValue;
            public void SetInt(string key, int value) { }
            public void Flush() => order.Add("flush");
        }

        [Test]
        public void CustomDefaultSkin_IsUsed()
        {
            var custom = new SaveStore(dir, prefs, "Panda_Poinpy");
            var d = custom.Load();
            Assert.AreEqual("Panda_Poinpy", d.equippedSkin);
            CollectionAssert.AreEqual(new[] { "Panda_Poinpy" }, d.ownedSkins);
        }
    }
}
