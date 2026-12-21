using System;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    public enum TutorialHintKind { None, Tap, Drag }

    public enum TutorialHighlight { None, HudCombo, WorldZone, ScreenArea, BuffCards, Portal }

    [Serializable]
    public class TutorialStepSpec
    {
        public TutorialStepId id;
        public string titleKey;
        public string bodyKey;
        public string hintKey;
        public InputGate gate;
        public bool hasSpotlight;
        public Rect spotlight;
        public TutorialHintKind hintKind;
        public Vector2 demoDrag;
        public int demoMinBounces;
        public string goalEarlyKey;
        public TutorialHighlight highlight;
        public int respawnZoneId = -1;
        public float minShowSeconds = 1f;
        public bool ordered;
        public TutorialRequirement[] requirements = Array.Empty<TutorialRequirement>();
        public bool isNote;
        public float noteSeconds = 2.5f;
        public int noteGoalZoneId = -1;
        public bool isFinale;

        public int passHeight = -1;

        public bool IsConfirmOnly =>
            !isNote && requirements != null && requirements.Length == 1 && requirements[0].kind == TutorialSignalKind.Confirm;

        public int GoalZoneId
        {
            get
            {
                if (isNote || requirements == null) return -1;
                foreach (var r in requirements)
                    if (r.kind == TutorialSignalKind.Landed && r.zoneId >= 0) return r.zoneId;
                return -1;
            }
        }
    }
}
