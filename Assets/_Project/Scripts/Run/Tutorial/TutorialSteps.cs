using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>Một bài của Tutorial Hub: dải bước [firstStep, lastStep] của Intro Stage.</summary>
    public readonly struct TutorialLesson
    {
        public readonly string TitleKey;
        public readonly string DescKey;
        public readonly int FirstStep;
        public readonly int LastStep;

        public TutorialLesson(string titleKey, string descKey, int firstStep, int lastStep)
        {
            TitleKey = titleKey;
            DescKey = descKey;
            FirstStep = firstStep;
            LastStep = lastStep;
        }
    }

    /// <summary>
    /// 11 bước mặc định (2 thẻ ghi chú, 1 màn kết) + 5 bài. Chữ tối đa 1–2 dòng ngắn. Zone hạ cánh dùng
    /// <c>zoneId = số bước</c> (Z02..Z09, xem <see cref="TutorialChunkLibrary"/>). Số tinh chỉnh lấy từ <see cref="GameBalance"/>.
    /// </summary>
    public static class TutorialSteps
    {
        public const int StepCount = 11;

        public static readonly TutorialLesson[] Lessons =
        {
            new TutorialLesson("tut.lesson.1.title", "tut.lesson.1.desc", (int)TutorialStepId.Launch, (int)TutorialStepId.Launch),
            new TutorialLesson("tut.lesson.2.title", "tut.lesson.2.desc", (int)TutorialStepId.Charges, (int)TutorialStepId.Dive),
            new TutorialLesson("tut.lesson.3.title", "tut.lesson.3.desc", (int)TutorialStepId.Fruit, (int)TutorialStepId.Combo),
            new TutorialLesson("tut.lesson.4.title", "tut.lesson.4.desc", (int)TutorialStepId.Stomp, (int)TutorialStepId.Hazard),
            new TutorialLesson("tut.lesson.5.title", "tut.lesson.5.desc", (int)TutorialStepId.Portal, (int)TutorialStepId.Portal),
        };

        private static readonly Rect LowerHalf = new Rect(0f, 0f, 1f, 0.5f);

        public static List<TutorialStepSpec> CreateDefault(GameBalance balance = null)
        {
            var minShow = balance != null ? balance.tutorialMinStepSeconds : 1f;
            var noteSeconds = balance != null ? balance.tutorialNoteSeconds : 2.5f;

            var none = InputGate.None;
            var aimLaunch = new InputGate { allowAim = true, allowLaunch = true }.WithPressArea(LowerHalf);
            var noDive = new InputGate { allowAim = true, allowLaunch = true };
            var all = InputGate.All;

            // Yêu cầu quả/coin/combo của hai bước Trái cây & Combo (cũ) không còn: hai bước này là thẻ ghi chú (xem Note).
            return new List<TutorialStepSpec>
            {
                Step(TutorialStepId.Welcome, none, minShow, Req(TutorialSignalKind.Confirm)),
                // Ngắm + Phóng gộp một bước: kéo rồi thả (một lần) là phóng; hoàn thành khi đáp lên bục sáng.
                Step(TutorialStepId.Launch, aimLaunch, minShow, Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneLaunch))
                    .WithHint(TutorialHintKind.Drag, TutorialHighlight.WorldZone),
                Step(TutorialStepId.Charges, noDive, minShow,
                        Req(TutorialSignalKind.Launched, 1, -1, 0, 0),
                        Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneCharges))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.HudCharges).Ordered().WithHintKey("tut.hint.pass_through"),
                Step(TutorialStepId.WallBounce, noDive, minShow,
                        Req(TutorialSignalKind.WallBounced),
                        Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneWall))
                    .WithHint(TutorialHintKind.Drag, TutorialHighlight.WorldZone).Ordered(),
                Step(TutorialStepId.Dive, all, minShow,
                        Req(TutorialSignalKind.DiveStarted),
                        Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneDive))
                    .WithHint(TutorialHintKind.Tap, TutorialHighlight.None).Ordered(),
                Note(TutorialStepId.Fruit, all, minShow, noteSeconds, TutorialChunkLibrary.ZoneFruit),
                Note(TutorialStepId.Combo, all, minShow, noteSeconds, TutorialChunkLibrary.ZoneCombo),
                Step(TutorialStepId.Stomp, all, minShow,
                        TutorialRequirement.Of(TutorialSignalKind.EnemyKilled, keepOnReset: true), // quái đã chết không hồi lại
                        Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneStomp))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.WorldZone).Ordered().WithHintKey("tut.hint.enemy_side"),
                Step(TutorialStepId.Hazard, all, minShow, Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneHazard))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.WorldZone),
                // Chạm Cổng đích → mới hiện màn chọn buff (1/3) → chọn xong sang màn kết.
                Step(TutorialStepId.Portal, all, minShow,
                        Req(TutorialSignalKind.PortalReached),
                        Req(TutorialSignalKind.BuffPicked))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.Portal).Ordered(),
                Finale(TutorialStepId.Complete, none, minShow, balance != null ? balance.tutorialReadySeconds : 2f),
            };
        }

        /// <summary>Thẻ ghi chú: không yêu cầu thao tác, không khoá input, tự qua sau <paramref name="seconds"/> hoặc khi chạm thẻ.</summary>
        private static TutorialStepSpec Note(TutorialStepId id, InputGate gate, float minShow, float seconds, int goalZone)
        {
            var spec = Step(id, gate, minShow * 0.5f, Req(TutorialSignalKind.Confirm));
            spec.isNote = true;
            spec.noteSeconds = seconds;
            spec.noteGoalZoneId = goalZone;
            spec.passHeight = TutorialChunkLibrary.ZoneSurface(goalZone);
            return spec;
        }

        /// <summary>Màn kết: thẻ ghi chú phủ tối toàn màn; tự qua sau <paramref name="seconds"/> hoặc khi chạm.</summary>
        private static TutorialStepSpec Finale(TutorialStepId id, InputGate gate, float minShow, float seconds)
        {
            var spec = Note(id, gate, minShow, seconds, -1);
            spec.isFinale = true;
            return spec;
        }

        private static TutorialRequirement Req(TutorialSignalKind kind, int count = 1, int zoneId = -1,
            int min = int.MinValue, int max = int.MaxValue) =>
            TutorialRequirement.Of(kind, count, zoneId, min, max);

        private static TutorialStepSpec Step(TutorialStepId id, InputGate gate, float minShow, params TutorialRequirement[] rules)
        {
            var key = StepKey(id);
            var spec = new TutorialStepSpec
            {
                id = id,
                titleKey = $"tut.step.{key}.title",
                bodyKey = $"tut.step.{key}.body",
                gate = gate,
                minShowSeconds = minShow,
                respawnZoneId = RespawnZone(id),
                requirements = rules,
            };
            spec.passHeight = TutorialChunkLibrary.ZoneSurface(spec.GoalZoneId);
            return spec;
        }

        /// <summary>Zone đặt lại khi chết: bục đích của bước trước (Launch → sàn xuất phát; Portal → bục bẫy).</summary>
        private static int RespawnZone(TutorialStepId id)
        {
            switch (id)
            {
                case TutorialStepId.Welcome:
                case TutorialStepId.Complete: return -1;
                case TutorialStepId.Launch: return TutorialChunkLibrary.ZoneStart;
                case TutorialStepId.Charges: return TutorialChunkLibrary.ZoneLaunch;
                case TutorialStepId.WallBounce: return TutorialChunkLibrary.ZoneCharges;
                case TutorialStepId.Dive: return TutorialChunkLibrary.ZoneWall;
                case TutorialStepId.Fruit: return TutorialChunkLibrary.ZoneDive;
                case TutorialStepId.Combo: return TutorialChunkLibrary.ZoneFruit;
                case TutorialStepId.Stomp: return TutorialChunkLibrary.ZoneCombo;
                case TutorialStepId.Hazard: return TutorialChunkLibrary.ZoneStomp;
                case TutorialStepId.Portal: return TutorialChunkLibrary.ZoneHazard;
                default: return -1;
            }
        }

        private static TutorialStepSpec WithHint(this TutorialStepSpec s, TutorialHintKind kind, TutorialHighlight highlight)
        {
            s.hintKind = kind;
            s.highlight = highlight;
            return s;
        }

        private static TutorialStepSpec Ordered(this TutorialStepSpec s)
        {
            s.ordered = true;
            return s;
        }

        private static TutorialStepSpec WithHintKey(this TutorialStepSpec s, string key)
        {
            s.hintKey = key;
            return s;
        }

        /// <summary>Khoá chuỗi (<c>tut.step.&lt;key&gt;.title/body</c>) của một bước.</summary>
        public static string StepKey(TutorialStepId id)
        {
            switch (id)
            {
                case TutorialStepId.Welcome: return "welcome";
                case TutorialStepId.Launch: return "launch";
                case TutorialStepId.Charges: return "charges";
                case TutorialStepId.WallBounce: return "wall";
                case TutorialStepId.Dive: return "dive";
                case TutorialStepId.Fruit: return "fruit";
                case TutorialStepId.Combo: return "combo";
                case TutorialStepId.Stomp: return "stomp";
                case TutorialStepId.Hazard: return "hazard";
                case TutorialStepId.Portal: return "portal";
                default: return "complete";
            }
        }
    }
}
