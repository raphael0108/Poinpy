using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Map Chất lượng đồ hoạ (thuần), migrate save v1 → v2 (mặc định Vừa), khung dừng hướng dẫn trong TimeScaleRules, PopupFit.</summary>
    public class GraphicsQualityTests
    {
        private FeelConfig feel;

        [SetUp]
        public void SetUp() => feel = ScriptableObject.CreateInstance<FeelConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(feel);

        [Test]
        public void Levels_MapToFps_30_60_60()
        {
            Assert.AreEqual(30, GraphicsQuality.TargetFrameRate(GraphicsQuality.Low, feel));
            Assert.AreEqual(60, GraphicsQuality.TargetFrameRate(GraphicsQuality.Medium, feel));
            Assert.AreEqual(60, GraphicsQuality.TargetFrameRate(GraphicsQuality.High, feel));
        }

        [Test]
        public void Levels_MapToParticleScale_LowLessThanMediumHalfThanHigh()
        {
            Assert.AreEqual(0.5f, GraphicsQuality.ParticleScale(GraphicsQuality.Medium, feel), 0.0001f, "Vừa = 50% hạt.");
            Assert.AreEqual(1f, GraphicsQuality.ParticleScale(GraphicsQuality.High, feel), 0.0001f);
            Assert.Less(GraphicsQuality.ParticleScale(GraphicsQuality.Low, feel), GraphicsQuality.ParticleScale(GraphicsQuality.Medium, feel));
            Assert.AreEqual(5, VfxQuality.Count(10, GraphicsQuality.Medium));
            Assert.AreEqual(10, VfxQuality.Count(10, GraphicsQuality.High));
        }

        [Test]
        public void Extras_OffOnlyAtLow()
        {
            Assert.IsFalse(GraphicsQuality.ExtrasEnabled(GraphicsQuality.Low));
            Assert.IsTrue(GraphicsQuality.ExtrasEnabled(GraphicsQuality.Medium));
            Assert.IsTrue(GraphicsQuality.ExtrasEnabled(GraphicsQuality.High));
        }

        [TestCase(-1)]
        [TestCase(3)]
        [TestCase(99)]
        public void Normalize_OutOfRange_FallsBackToMedium(int level)
        {
            Assert.AreEqual(GraphicsQuality.Medium, GraphicsQuality.Normalize(level));
        }

        [Test]
        public void NewSettings_DefaultToMedium()
        {
            Assert.AreEqual(GraphicsQuality.Medium, new SaveSettings().graphicsQuality);
            Assert.AreEqual(GraphicsQuality.Medium, SaveData.CreateDefault().settings.graphicsQuality);
        }

        [Test]
        public void Migrate_V1Save_ResetsQualityToMedium_AndBumpsVersion()
        {
            // Save v1 cũ: mặc định cũ là 2 (Cao), chưa từng có UI chọn.
            var data = JsonUtility.FromJson<SaveData>("{\"version\":1,\"coins\":5,\"settings\":{\"language\":\"en\",\"graphicsQuality\":2}}");
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.AreEqual(GraphicsQuality.Medium, data.settings.graphicsQuality);
            Assert.AreEqual(SaveData.CurrentVersion, data.version);
            Assert.AreEqual("en", data.settings.language, "Cài đặt khác giữ nguyên.");
        }

        [Test]
        public void Migrate_CurrentSave_KeepsPlayersChoice_AndRepairsGarbage()
        {
            var data = SaveData.CreateDefault();
            data.settings.graphicsQuality = GraphicsQuality.High;
            SaveMigrator.Migrate(data);
            Assert.AreEqual(GraphicsQuality.High, data.settings.graphicsQuality, "Save mới (v2) không bị đổi lại.");

            data.settings.graphicsQuality = 42;
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.AreEqual(GraphicsQuality.Medium, data.settings.graphicsQuality);
        }

        [Test]
        public void TimeScaleRules_Priority_Paused_HitStop_Prompt_SlowMo()
        {
            Assert.AreEqual(0f, TimeScaleRules.Resolve(true, true, 0.1f, true, 0.05f, 0.4f), 0.0001f, "Tạm dừng thắng tất cả.");
            Assert.AreEqual(0.1f, TimeScaleRules.Resolve(false, true, 0.1f, true, 0.05f, 0.4f), 0.0001f, "Hit-stop thắng khung dừng.");
            Assert.AreEqual(0.05f, TimeScaleRules.Resolve(false, false, 0.1f, true, 0.05f, 0.4f), 0.0001f, "Khung dừng thắng slow-mo ngắm.");
            Assert.AreEqual(0.4f, TimeScaleRules.Resolve(false, false, 0.1f, false, 0.05f, 0.4f), 0.0001f);
            Assert.AreEqual(0.4f, TimeScaleRules.Resolve(false, false, 0.1f, 0.4f), 0.0001f, "Chữ ký cũ vẫn dùng được.");
        }

        [Test]
        public void PopupFit_ContentFits_NoScroll_CardWrapsContent()
        {
            var fit = PopupFit.Compute(900f, 180f, 210f, 1800f);
            Assert.IsFalse(fit.Scrollable);
            Assert.AreEqual(900f, fit.ViewportHeight, 0.001f);
            Assert.AreEqual(1290f, fit.CardHeight, 0.001f);
        }

        [Test]
        public void PopupFit_TooTall_ScrollsAndCardFillsAvailable()
        {
            var fit = PopupFit.Compute(1200f, 180f, 210f, 1000f);
            Assert.IsTrue(fit.Scrollable);
            Assert.AreEqual(1000f, fit.CardHeight, 0.001f);
            Assert.AreEqual(610f, fit.ViewportHeight, 0.001f);
        }

        [Test]
        public void PopupFit_TinyScreen_NeverNegative()
        {
            var fit = PopupFit.Compute(500f, 180f, 210f, 300f);
            Assert.AreEqual(0f, fit.ViewportHeight);
            Assert.IsTrue(fit.Scrollable);
        }
    }
}
