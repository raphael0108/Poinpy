using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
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

    public static class TutorialSteps
    {
        public const int StepCount = 11;
        public const string EnemyHintKey = "tut.hint.enemy_top";
        public const string WallBounceFirstKey = "tut.step.wall.bounce_first";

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
            var noDive = new InputGate { allowAim = true, allowLaunch = true };
            var all = InputGate.All;

            return new List<TutorialStepSpec>
            {
                Note(TutorialStepId.Welcome, noDive, minShow, noteSeconds, -1),
                Step(TutorialStepId.Launch, noDive, minShow, Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneLaunch))
                    .WithHint(TutorialHintKind.Drag, TutorialHighlight.WorldZone).WithSpotlight(LowerHalf),
                Step(TutorialStepId.Charges, noDive, minShow,
                        Req(TutorialSignalKind.Launched, 1, -1, 0, 0),
                        Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneCharges))
                    .WithHint(TutorialHintKind.Drag, TutorialHighlight.None).Ordered(),
                Step(TutorialStepId.WallBounce, noDive, minShow,
                        Req(TutorialSignalKind.WallBounced),
                        Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneWall))
                    .WithHint(TutorialHintKind.Drag, TutorialHighlight.WorldZone).Ordered().WithDemoBounces(1).WithGoalEarlyKey(WallBounceFirstKey),
                Step(TutorialStepId.Dive, all, minShow,
                        Req(TutorialSignalKind.DiveStarted),
                        Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneDive))
                    .WithHint(TutorialHintKind.Tap, TutorialHighlight.None).Ordered(),
                Note(TutorialStepId.Fruit, all, minShow, noteSeconds, TutorialChunkLibrary.ZoneFruit),
                Note(TutorialStepId.Combo, all, minShow, noteSeconds, TutorialChunkLibrary.ZoneCombo),
                Step(TutorialStepId.Stomp, all, minShow,
                        TutorialRequirement.Of(TutorialSignalKind.EnemyKilled, keepOnReset: true),
                        Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneStomp))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.WorldZone).Ordered().WithHintKey(EnemyHintKey),
                Step(TutorialStepId.Hazard, all, minShow, Req(TutorialSignalKind.Landed, 1, TutorialChunkLibrary.ZoneHazard))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.WorldZone),
                Step(TutorialStepId.Portal, all, minShow,
                        Req(TutorialSignalKind.PortalReached),
                        Req(TutorialSignalKind.BuffPicked))
                    .WithHint(TutorialHintKind.None, TutorialHighlight.Portal).Ordered(),
                Finale(TutorialStepId.Complete, none, minShow, balance != null ? balance.tutorialReadySeconds : 2f),
            };
        }

        private static TutorialStepSpec Note(TutorialStepId id, InputGate gate, float minShow, float seconds, int goalZone)
        {
            var spec = Step(id, gate, minShow * 0.5f, Req(TutorialSignalKind.Confirm));
            spec.isNote = true;
            spec.noteSeconds = seconds;
            spec.noteGoalZoneId = goalZone;
            spec.passHeight = TutorialChunkLibrary.ZoneSurface(goalZone);
            return spec;
        }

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
                bodyKey = ShortKey(id),
                gate = gate,
                minShowSeconds = minShow,
                respawnZoneId = RespawnZone(id),
                requirements = rules,
            };
            spec.passHeight = TutorialChunkLibrary.ZoneSurface(spec.GoalZoneId);
            return spec;
        }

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

        private static TutorialStepSpec WithSpotlight(this TutorialStepSpec s, Rect area)
        {
            s.hasSpotlight = true;
            s.spotlight = area;
            return s;
        }

        private static TutorialStepSpec Ordered(this TutorialStepSpec s)
        {
            s.ordered = true;
            return s;
        }

        private static TutorialStepSpec WithDemoBounces(this TutorialStepSpec s, int bounces)
        {
            s.demoMinBounces = bounces;
            return s;
        }

        private static TutorialStepSpec WithGoalEarlyKey(this TutorialStepSpec s, string key)
        {
            s.goalEarlyKey = key;
            return s;
        }

        private static TutorialStepSpec WithHintKey(this TutorialStepSpec s, string key)
        {
            s.hintKey = key;
            return s;
        }

        public static string ShortKey(TutorialStepId id) => $"tut.step.{StepKey(id)}.short";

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
