using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Build;
using UnityEngine;

namespace Poinpy.Tests
{
    public class StageGoalTests
    {
        private static LocalizationTable LoadTable()
        {
            var asset = Resources.Load<TextAsset>(Localization.ResourcePath);
            Assert.IsNotNull(asset, "thiếu strings.csv");
            return LocalizationTable.Parse(asset.text);
        }

        [TestCase(StageType.SpeedRush, "Ăn quả và leo tới Cổng!")]
        [TestCase(StageType.Survival, "Né bẫy và vượt chướng ngại để về đích!")]
        [TestCase(StageType.Hybrid, "Ăn quả, né bẫy và về đích!")]
        [TestCase(StageType.Boss, "Né đòn của Boss và về đích!")]
        public void EachStageType_HasItsVietnameseGoalLine(StageType type, string expected)
        {
            Assert.IsTrue(LoadTable().TryGet(SaveSettings.LanguageVi, StageGoal.KeyFor(type), out var text));
            Assert.AreEqual(expected, text);
        }

        [Test]
        public void TimedStage_UsesTheTimedLine_InBothLanguages()
        {
            var table = LoadTable();
            Assert.AreEqual(StageGoal.TimedKey, StageGoal.KeyFor(StageType.Hybrid, true));
            Assert.IsTrue(table.TryGet(SaveSettings.LanguageVi, StageGoal.TimedKey, out var vi));
            Assert.AreEqual("Ăn quả, né bẫy, về đích trước khi hết giờ!", vi);
            Assert.IsTrue(table.TryGet(SaveSettings.LanguageEn, StageGoal.TimedKey, out var en));
            StringAssert.Contains("time", en);
            Assert.IsFalse(table.TryGet(SaveSettings.LanguageVi, StageGoal.KeyFor(StageType.SpeedRush), out var first) && first.Contains("giờ"),
                "Ải 1 không còn đồng hồ: dòng mục tiêu không được nhắc tới giờ.");
        }

        [Test]
        public void Keys_AreDistinct_AndHaveBothLanguages_WithinFontCharset()
        {
            var table = LoadTable();
            var seen = new System.Collections.Generic.HashSet<string>();
            var keys = new System.Collections.Generic.List<string>();
            foreach (StageType type in System.Enum.GetValues(typeof(StageType))) keys.Add(StageGoal.KeyFor(type));
            keys.Add(StageGoal.KeyFor(StageType.Hybrid, true));
            foreach (var key in keys)
            {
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
