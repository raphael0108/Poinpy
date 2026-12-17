using System;
using UnityEngine;

namespace Poinpy.Gameplay
{
    [Serializable]
    public struct InputGate
    {
        public bool allowAim;
        public bool allowLaunch;
        public bool allowDive;
        public bool hasPressArea;
        public Rect pressArea;

        public static InputGate All => new InputGate { allowAim = true, allowLaunch = true, allowDive = true };
        public static InputGate None => default;

        public InputGate WithPressArea(Rect normalized)
        {
            hasPressArea = true;
            pressArea = normalized;
            return this;
        }

        public bool AllowsPress(Vector2 screenPos, Vector2 screenSize)
        {
            if (!allowAim && !allowDive) return false;
            if (!hasPressArea) return true;
            if (screenSize.x <= 0f || screenSize.y <= 0f) return true;
            return pressArea.Contains(new Vector2(screenPos.x / screenSize.x, screenPos.y / screenSize.y));
        }

        public bool AllowsAimView => allowAim;

        public bool AllowsLaunch => allowAim && allowLaunch;

        public bool AllowsDive => allowDive;
    }
}
