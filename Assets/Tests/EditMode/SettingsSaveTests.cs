using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Tests
{
    public class SettingsSaveTests
    {
        private string dir;
        private GameObject host;
        private SaveSystem system;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "poinpy_settings_" + Path.GetRandomFileName());
            host = new GameObject("SettingsSaveTests");
            system = host.AddComponent<SaveSystem>();
            system.Init(new SaveStore(dir, null));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        private SaveData Reload() => new SaveStore(dir, null).Load();

        [TestCase(0.4f, 0.8f, 0.4f, 0.8f)]
        [TestCase(-1f, 2f, 0f, 1f)]
        [TestCase(float.NaN, float.PositiveInfinity, 1f, 1f)]
        public void SetVolumes_ClampsToZeroOne_AndPersists(float music, float sfx, float expectedMusic, float expectedSfx)
        {
            system.SetVolumes(music, sfx);
            Assert.AreEqual(expectedMusic, system.Data.settings.musicVolume, 0.0001f);
            Assert.AreEqual(expectedSfx, system.Data.settings.sfxVolume, 0.0001f);
            var loaded = Reload();
            Assert.AreEqual(expectedMusic, loaded.settings.musicVolume, 0.0001f);
            Assert.AreEqual(expectedSfx, loaded.settings.sfxVolume, 0.0001f);
        }

        [Test]
        public void MarkEnemySeen_PersistsOncePerKind()
        {
            Assert.IsTrue(system.MarkEnemySeen("Bat"));
            Assert.IsFalse(system.MarkEnemySeen("Bat"), "Đã gặp thì không ghi lại.");
            Assert.IsFalse(system.MarkEnemySeen(""));
            Assert.IsFalse(system.MarkEnemySeen(null));
            Assert.IsTrue(system.MarkEnemySeen("Slime"));
            CollectionAssert.AreEqual(new[] { "Bat", "Slime" }, Reload().seenEnemyKinds);
        }

        [Test]
        public void SetLanguage_AcceptsViAndEn_RejectsAnythingElse()
        {
            Assert.IsTrue(system.SetLanguage("en"));
            Assert.AreEqual("en", Reload().settings.language);

            Assert.IsFalse(system.SetLanguage("fr"));
            Assert.IsFalse(system.SetLanguage(""));
            Assert.IsFalse(system.SetLanguage(null));
            Assert.AreEqual("en", system.Data.settings.language, "Giá trị sai không được ghi đè.");

            Assert.IsTrue(system.SetLanguage("vi"));
            Assert.AreEqual("vi", Reload().settings.language);
        }

        [Test]
        public void SetShowStageGoal_Persists()
        {
            system.SetShowStageGoal(false);
            Assert.IsFalse(Reload().settings.showStageGoal);
            system.SetShowStageGoal(true);
            Assert.IsTrue(Reload().settings.showStageGoal);
        }

        [Test]
        public void SetScreenShake_DefaultsOn_Persists_AndOldSaveWithoutFieldStaysOn()
        {
            Assert.IsTrue(new SaveSettings().screenShake, "Mặc định bật.");
            Assert.IsTrue(JsonUtility.FromJson<SaveSettings>("{\"musicVolume\":0.5}").screenShake, "Save cũ chưa có trường → bật.");
            system.SetScreenShake(false);
            Assert.IsFalse(Reload().settings.screenShake);
            system.SetScreenShake(true);
            Assert.IsTrue(Reload().settings.screenShake);
        }

        [Test]
        public void Settings_RaiseChanged_SoCodeDrawnScreensRefresh()
        {
            var changed = 0;
            system.Changed += () => changed++;
            system.SetLanguage("en");
            system.SetVolumes(0.5f, 0.5f);
            system.SetShowStageGoal(false);
            Assert.AreEqual(3, changed);
        }

        [Test]
        public void Settings_DoNotTouchProgress()
        {
            system.AddCoins(50);
            system.SetLanguage("en");
            system.SetVolumes(0.1f, 0.2f);
            Assert.AreEqual(50, system.Data.coins);
            Assert.IsFalse(system.Data.ftueCompleted);
        }

        [Test]
        public void ClampVolume_Boundaries()
        {
            Assert.AreEqual(0f, SaveSystem.ClampVolume(0f));
            Assert.AreEqual(1f, SaveSystem.ClampVolume(1f));
            Assert.AreEqual(0.25f, SaveSystem.ClampVolume(0.25f));
        }
    }
}
