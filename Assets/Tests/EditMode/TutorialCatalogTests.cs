using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Tests
{
    public class TutorialCatalogTests
    {
        private static readonly string[] Langs = { SaveSettings.LanguageVi, SaveSettings.LanguageEn };

        private static LocalizationTable LoadTable()
        {
            var asset = Resources.Load<TextAsset>(Localization.ResourcePath);
            Assert.IsNotNull(asset, "thiếu strings.csv");
            return LocalizationTable.Parse(asset.text);
        }

        [Test]
        public void ElevenSteps_InOrder_WithRules()
        {
            var steps = TutorialSteps.CreateDefault();
            Assert.AreEqual(11, TutorialSteps.StepCount);
            Assert.AreEqual(TutorialSteps.StepCount, steps.Count);
            for (var i = 0; i < steps.Count; i++)
            {
                Assert.AreEqual(i, (int)steps[i].id);
                Assert.IsNotEmpty(steps[i].requirements, $"bước {i} không có luật hoàn thành");
            }
            var welcome = steps[(int)TutorialStepId.Welcome];
            Assert.IsTrue(welcome.isNote, "Chào mừng là dải chữ tự qua, không còn khung giữa màn có nút Bắt đầu.");
            Assert.AreEqual(-1, welcome.noteGoalZoneId);
            Assert.IsFalse(steps[(int)TutorialStepId.Complete].IsConfirmOnly, "Màn kết không còn nút Vào sảnh.");
            for (var i = 0; i < steps.Count; i++)
                Assert.IsFalse(steps[i].IsConfirmOnly, $"bước {i} chỉ cần bấm nút");
        }

        [Test]
        public void BuffStep_IsGone_BuffIsPickedAfterTouchingPortal()
        {
            Assert.IsFalse(System.Enum.GetNames(typeof(TutorialStepId)).Contains("Buff"), "Chọn buff gộp vào bước Portal.");
            var portal = TutorialSteps.CreateDefault()[(int)TutorialStepId.Portal];
            Assert.AreEqual(2, portal.requirements.Length);
            Assert.AreEqual(TutorialSignalKind.PortalReached, portal.requirements[0].kind);
            Assert.AreEqual(TutorialSignalKind.BuffPicked, portal.requirements[1].kind);
            Assert.IsTrue(portal.ordered, "Phải chạm Cổng trước rồi mới chọn buff.");
        }

        [Test]
        public void CompleteStep_IsDarkFinale_AutoAfterReadySeconds_NoActionNeeded()
        {
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            var steps = TutorialSteps.CreateDefault(balance);
            var complete = steps[(int)TutorialStepId.Complete];
            Assert.IsTrue(complete.isFinale);
            Assert.IsTrue(complete.isNote, "Tự qua theo thời gian hoặc chạm.");
            Assert.AreEqual(2f, balance.tutorialReadySeconds, 0.001f, "~2 giây");
            Assert.AreEqual(balance.tutorialReadySeconds, complete.noteSeconds, 0.001f);
            Assert.IsFalse(complete.gate.allowAim || complete.gate.allowLaunch || complete.gate.allowDive);
            Assert.IsFalse(steps[(int)TutorialStepId.Portal].isFinale);
            Object.DestroyImmediate(balance);
        }

        [Test]
        public void AimAndLaunch_AreOneStep_DragThenReleaseIsEnough()
        {
            var steps = TutorialSteps.CreateDefault();
            Assert.IsFalse(System.Enum.GetNames(typeof(TutorialStepId)).Contains("Aim"), "Ngắm đã gộp vào Phóng");
            var launch = steps[(int)TutorialStepId.Launch];
            Assert.IsTrue(launch.gate.AllowsAimView);
            Assert.IsTrue(launch.gate.AllowsLaunch, "một lần kéo-thả phải phóng được ngay");
            Assert.IsFalse(launch.gate.hasPressArea, "vùng sáng chỉ để nhìn: nhấn ngoài vùng vẫn ngắm/phóng được");
            Assert.IsTrue(launch.hasSpotlight, "vẫn có lỗ sáng gợi ý ở nửa dưới");
            Assert.AreEqual(1, launch.requirements.Length, "chỉ một yêu cầu: đáp lên bục sáng");
            Assert.AreEqual(TutorialSignalKind.Landed, launch.requirements[0].kind);
            Assert.AreEqual(TutorialChunkLibrary.ZoneLaunch, launch.GoalZoneId);
            Assert.AreEqual(TutorialHintKind.Drag, launch.hintKind);
        }

        [Test]
        public void InformationalSteps_AreNotes_NoInputLock_NoAction()
        {
            var steps = TutorialSteps.CreateDefault();
            foreach (var id in new[] { TutorialStepId.Fruit, TutorialStepId.Combo })
            {
                var note = steps[(int)id];
                Assert.IsTrue(note.isNote, $"{id} phải là thẻ ghi chú");
                Assert.AreEqual(2.5f, note.noteSeconds, 0.001f);
                Assert.IsTrue(note.gate.allowAim && note.gate.allowLaunch && note.gate.allowDive && !note.gate.hasPressArea, $"{id} không được khoá input");
                Assert.IsFalse(note.IsConfirmOnly, $"{id} không có nút xác nhận");
                Assert.AreEqual(-1, note.GoalZoneId);
            }
            foreach (var id in new[] { TutorialStepId.Launch, TutorialStepId.Charges, TutorialStepId.WallBounce, TutorialStepId.Dive,
                         TutorialStepId.Stomp, TutorialStepId.Hazard, TutorialStepId.Portal })
                Assert.IsFalse(steps[(int)id].isNote, $"{id} đòi thao tác thật");
        }

        [Test]
        public void NoteSeconds_FollowBalance()
        {
            var balance = ScriptableObject.CreateInstance<GameBalance>();
            balance.tutorialNoteSeconds = 4f;
            var steps = TutorialSteps.CreateDefault(balance);
            Assert.AreEqual(4f, steps[(int)TutorialStepId.Fruit].noteSeconds, 0.001f);
            Assert.AreEqual(4f, steps[(int)TutorialStepId.Combo].noteSeconds, 0.001f);
            Object.DestroyImmediate(balance);
        }

        [Test]
        public void Lessons_CoverStepsOneToNineExactlyOnce()
        {
            Assert.AreEqual(5, TutorialSteps.Lessons.Length);
            var next = (int)TutorialStepId.Launch;
            foreach (var lesson in TutorialSteps.Lessons)
            {
                Assert.AreEqual(next, lesson.FirstStep);
                Assert.GreaterOrEqual(lesson.LastStep, lesson.FirstStep);
                next = lesson.LastStep + 1;
            }
            Assert.AreEqual((int)TutorialStepId.Complete, next);
        }

        [Test]
        public void Gates_MatchTeachingOrder()
        {
            var steps = TutorialSteps.CreateDefault();
            Assert.IsFalse(steps[(int)TutorialStepId.Launch].gate.AllowsDive);
            Assert.IsFalse(steps[(int)TutorialStepId.Charges].gate.AllowsDive);
            Assert.IsTrue(steps[(int)TutorialStepId.Dive].gate.AllowsDive);
            var welcome = steps[(int)TutorialStepId.Welcome].gate;
            Assert.IsTrue(welcome.AllowsAimView && welcome.AllowsLaunch, "Chào mừng không được khoá ngắm/phóng");
            Assert.IsFalse(welcome.AllowsDive);
        }

        [Test]
        public void EveryPlayableStep_AllowsAimAndLaunch_Anywhere_GateNeverSwallowsADrag()
        {
            var steps = TutorialSteps.CreateDefault();
            var screen = new Vector2(1080f, 1920f);
            foreach (var step in steps)
            {
                if (step.isFinale) continue;
                Assert.IsTrue(step.gate.AllowsAimView && step.gate.AllowsLaunch, $"{step.id}: ngắm/phóng bị khoá");
                Assert.IsFalse(step.gate.hasPressArea, $"{step.id}: gate có vùng nhấn – nhấn ngoài vùng sẽ bị nuốt");
                foreach (var y in new[] { 0.05f, 0.3f, 0.6f, 0.95f })
                    Assert.IsTrue(step.gate.AllowsPress(new Vector2(screen.x * 0.5f, screen.y * y), screen), $"{step.id}: nhấn ở y={y} bị nuốt");
            }
        }

        [Test]
        public void RespawnZones_NeverAbovePreviousStepGoal()
        {
            var steps = TutorialSteps.CreateDefault();
            Assert.AreEqual(TutorialChunkLibrary.ZoneStart, steps[(int)TutorialStepId.Launch].respawnZoneId);
            Assert.AreEqual(TutorialChunkLibrary.ZoneLaunch, steps[(int)TutorialStepId.Charges].respawnZoneId);
            Assert.AreEqual(TutorialChunkLibrary.ZoneWall, steps[(int)TutorialStepId.Dive].respawnZoneId);
            Assert.AreEqual(TutorialChunkLibrary.ZoneDive, steps[(int)TutorialStepId.Fruit].respawnZoneId);
            Assert.AreEqual(TutorialChunkLibrary.ZoneCombo, steps[(int)TutorialStepId.Stomp].respawnZoneId);
            Assert.AreEqual(TutorialChunkLibrary.ZoneHazard, steps[(int)TutorialStepId.Portal].respawnZoneId);
        }

        [Test]
        public void AllReferencedKeys_HaveViAndEn()
        {
            var table = LoadTable();
            var keys = new List<string>
            {
                "tut.skip", "tut.skip_confirm", "tut.exit_lesson_confirm", "tut.start", "tut.continue",
                "tut.hub.title", "tut.hub.subtitle", "settings.show_stage_goal", "settings.on", "settings.off",
                "tut.hub.play_all", "tut.stage_label", TutorialSteps.EnemyHintKey, TutorialDirector.AirFreezeKey, "settings.replay_tutorial", "settings.music",
                "settings.sfx", "settings.language", "settings.lang_vi", "settings.lang_en"
            };
            foreach (var step in TutorialSteps.CreateDefault())
            {
                keys.Add(step.titleKey);
                keys.Add(step.bodyKey);
                if (!string.IsNullOrEmpty(step.hintKey)) keys.Add(step.hintKey);
            }
            foreach (var lesson in TutorialSteps.Lessons) { keys.Add(lesson.TitleKey); keys.Add(lesson.DescKey); }

            foreach (var key in keys)
                foreach (var lang in Langs)
                    Assert.IsTrue(table.TryGet(lang, key, out _), $"thiếu '{key}' ({lang})");
        }

        [Test]
        public void CompleteTitle_SaysReady()
        {
            var table = LoadTable();
            Assert.IsTrue(table.TryGet("vi", "tut.step.complete.title", out var vi));
            Assert.AreEqual("Bạn đã sẵn sàng!", vi);
            Assert.IsTrue(table.TryGet("en", "tut.step.complete.title", out var en));
            StringAssert.Contains("ready", en);
        }

        [Test]
        public void StepTexts_AreShort()
        {
            var table = LoadTable();
            foreach (var step in TutorialSteps.CreateDefault())
                foreach (var lang in Langs)
                {
                    Assert.AreEqual(TutorialSteps.ShortKey(step.id), step.bodyKey, "Khung chỉ hiện câu ngắn.");
                    Assert.IsTrue(table.TryGet(lang, step.bodyKey, out var body), $"thiếu {step.bodyKey} ({lang})");
                    Assert.LessOrEqual(body.Length, 32, $"{step.bodyKey} ({lang}) quá dài cho 1 dòng");
                }
        }

        [Test]
        public void ChargesStep_OnlyStatesTheGoal_FreezeLineIsShort_NoApology_AndHudLaunchesKeyIsGone()
        {
            var table = LoadTable();
            Assert.IsTrue(table.TryGet("vi", TutorialSteps.ShortKey(TutorialStepId.Charges), out var vi));
            Assert.AreEqual("Phóng lên bục cao", vi);
            StringAssert.DoesNotContain("trên không", vi, "đầu bước chưa nói tới phóng trên không");
            Assert.IsTrue(table.TryGet("vi", TutorialDirector.AirFreezeKey, out var freeze));
            Assert.AreEqual("Kéo thêm lần nữa!", freeze);
            Assert.IsTrue(table.TryGet("en", TutorialDirector.AirFreezeKey, out var freezeEn));
            Assert.AreEqual("Drag once more!", freezeEn);

            var charges = TutorialSteps.CreateDefault()[(int)TutorialStepId.Charges];
            Assert.AreEqual(TutorialHintKind.Drag, charges.hintKind, "Bước 2 có bàn tay chỉ cú phóng đầu.");
            foreach (var lang in Langs)
            {
                foreach (var removed in new[] { "tut.step.charges.oops", "tut.step.charges.oops_title", "tut.hint.air_launch", "tut.hint.enemy_side" })
                    Assert.IsFalse(table.TryGet(lang, removed, out _), $"{removed} ({lang}) đã bỏ (B10), phải xoá");
                Assert.IsFalse(table.TryGet(lang, "tut.step.charges.drill", out _), $"tut.step.charges.drill ({lang}) không còn dùng, phải xoá");
                Assert.IsFalse(table.TryGet(lang, "hud.launches", out _), $"hud.launches ({lang}) phải bị xoá");
                Assert.IsFalse(table.TryGet(lang, "tut.hint.pass_through", out _), $"tut.hint.pass_through ({lang}) phải bị xoá");
            }
        }

        [Test]
        public void ComboStep_ExplainsFiveInARow()
        {
            var table = LoadTable();
            Assert.IsTrue(table.TryGet("vi", TutorialSteps.ShortKey(TutorialStepId.Combo), out var vi));
            StringAssert.Contains("5 lần liền", vi);
            StringAssert.Contains("x1.5", vi);
            Assert.IsTrue(table.TryGet("en", TutorialSteps.ShortKey(TutorialStepId.Combo), out var en));
            StringAssert.Contains("5 launches in a row", en);
        }

        [Test]
        public void RemovedTutorialConstants_AreGone()
        {
            foreach (var name in new[] { "AirLaunchHintKey", "ChargesApologyKey", "ChargesApologyTitleKey" })
                Assert.IsNull(typeof(TutorialSteps).GetField(name), $"TutorialSteps.{name} đã bỏ (B10)");
            Assert.IsNull(typeof(TutorialSteps).Assembly.GetType("Poinpy.Run.AirLaunchCoach"), "AirLaunchCoach đã bỏ (B10), AirLaunchFreeze thay thế");
        }

        [Test]
        public void TutorialStrings_UseOnlyFontCharacters()
        {
            var table = LoadTable();
            var chars = UiFontBuilder.VietnameseCharacters;
            var keys = new List<string>();
            foreach (var step in TutorialSteps.CreateDefault()) { keys.Add(step.titleKey); keys.Add(step.bodyKey); }
            keys.AddRange(new[] { "tut.skip_confirm", TutorialSteps.EnemyHintKey, TutorialDirector.AirFreezeKey, "settings.language",
                "settings.show_stage_goal", "settings.on", "settings.off", "stage.goal.speedrush", "stage.goal.survival",
                "stage.goal.hybrid", "stage.goal.boss", "stage.goal.timed" });
            foreach (var key in keys)
                foreach (var lang in Langs)
                {
                    table.TryGet(lang, key, out var text);
                    foreach (var c in text)
                        Assert.IsTrue(chars.IndexOf(c) >= 0, $"'{c}' trong {key} ({lang}) không có trong font");
                }
        }
    
        [Test]
        public void WallBounceStep_DemoMustBounce_AndLandingOnGoalFirst_HasAShortLine_BothLanguages()
        {
            var table = LoadTable();
            var wall = TutorialSteps.CreateDefault()[(int)TutorialStepId.WallBounce];
            Assert.AreEqual(1, wall.demoMinBounces, "bàn tay demo bước Nảy tường phải là cú nảy tường");
            Assert.AreEqual(TutorialSteps.WallBounceFirstKey, wall.goalEarlyKey);
            Assert.IsTrue(wall.ordered);
            foreach (var lang in Langs)
            {
                Assert.IsTrue(table.TryGet(lang, wall.goalEarlyKey, out var line), $"thiếu {wall.goalEarlyKey} ({lang})");
                Assert.IsNotEmpty(line);
                Assert.LessOrEqual(line.Length, 32, $"{wall.goalEarlyKey} ({lang}) quá dài cho 1 dòng");
            }
            var balance = UnityEditor.AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            Assert.Greater(balance.tutorialGoalEarlyHintSeconds, 1f, "thời gian dòng nhắc nằm trong GameBalance.asset");
        }
    }
}
