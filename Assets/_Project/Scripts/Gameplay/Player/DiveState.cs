using UnityEngine;

namespace Poinpy.Gameplay
{
    public class DiveState
    {
        public bool IsDiving { get; private set; }

        public bool TryStart(bool grounded, bool dead)
        {
            if (grounded || dead) return false;
            IsDiving = true;
            return true;
        }

        public void End() => IsDiving = false;

        public static Vector2 Velocity(float diveSpeed) => new Vector2(0f, -Mathf.Abs(diveSpeed));
    }
}
