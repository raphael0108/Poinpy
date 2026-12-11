using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Build;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Dòng mục tiêu đầu ải: đúng chuỗi cho từng loại ải (vi/en), cài đặt bật/tắt, số liệu trong GameBalance.</summary>
    public class StageGoalTests
    {
        private static LocalizationTable LoadTable()
        {
            var asset = Resources.Load<TextAsset>(Localization.ResourcePath);
            Assert.IsNotNull(asset, "thiếu strings.csv");
            return LocalizationTable.Parse(asset.text);
        }

        [TestCase(StageType.SpeedRush, "Về đích trước khi hết giờ!")]
        [TestCase(StageType.Survival, "Né bẫy và vượt chướng ngại để về đích!")]
        [TestCase(StageType.Hybrid, "Ăn quả, né bẫy và về đích!")]
        [TestCase(StageType.Boss, "Né đòn của Boss và về đích!")]
        public void EachStageType_HasItsVietnameseGoalLine(StageType type, string expected)
        {
            Assert.IsTrue(LoadTable().TryGet(SaveSettings.LanguageVi, StageGoal.KeyFor(type), out var text));
            Assert.AreEqual(expected, text);
        }

        [Test]
        public void Keys_AreDistinct_AndHaveBothLanguages_WithinFontCharset()
        {
            var table = LoadTable();
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (StageType type in System.Enum.GetValues(typeof(StageType)))
            {
                var key = StageGoal.KeyFor(type);
                Assert.IsTrue(seen.Add(key), $"{key} trùng giữa các loại ải");
                foreach (var lang in new[] { SaveSettings.LanguageVi, SaveSettings.LanguageEn })
                {
                    Assert.IsTrue(table.TryGet(lang, key, out var text), $"thiếu {key} ({lang})");
                    Assert.LessOrEqual(text.Length, 60, $"{key} ({lang}) quá dài cho một banner");
                    foreach (var c in text)
                        Assert.IsTrue(UiFontBuilder.VietnameseCharacters.IndexOf(c) >= 0, $"'{c}' trong {key} ({lang}) không có trong font");
                }
            }
        }

        [Test]
        public void Setting_DefaultsOn_AndMissingSaveMeansOn()
        {
            Assert.IsTrue(new SaveSettings().showStageGoal);
            Assert.IsTrue(StageGoal.IsEnabled(null));
            var data = SaveData.CreateDefault();
            Assert.IsTrue(StageGoal.IsEnabled(data));
            data.settings.showStageGoal = false;
            Assert.IsFalse(StageGoal.IsEnabled(data));
        }

        [Test]
        public void OldSaveJson_WithoutTheField_StillDefaultsOn()
        {
            var json = "{\"version\":1,\"coins\":5,\"settings\":{\"musicVolume\":0.5,\"sfxVolume\":0.5,\"language\":\"en\",\"graphicsQuality\":2}}";
            var data = JsonUtility.FromJson<SaveData>(json);
            Assert.IsTrue(data.settings.showStageGoal);
            Assert.AreEqual(0.5f, data.settings.musicVolume, 0.0001f);
        }

        [Test]
        public void Timings_AreInBalance_AboutTwoPointFiveSecondsThenFade()
        {
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            Assert.AreEqual(2.5f, balance.stageGoalHoldSeconds, 0.001f);
            Assert.Greater(balance.stageGoalFadeSeconds, 0f);
            Object.DestroyImmediate(balance);
        }
    }
}
