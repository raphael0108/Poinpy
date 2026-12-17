using UnityEngine;

namespace Poinpy.UI
{
    public sealed class CoinRollup
    {
        private float exact;
        private float rate;
        private float delay;

        public int Shown { get; private set; }
        public int Target { get; private set; }
        public bool Rolling => Shown != Target;

        public void Set(int value, float delaySeconds, float rollSeconds)
        {
            if (value <= Shown || delaySeconds < 0f)
            {
                Snap(value);
                return;
            }
            if (!Rolling || delay <= 0f) delay = delaySeconds;
            Target = value;
            rate = Mathf.Max(1f, (Target - Shown) / Mathf.Max(0.01f, rollSeconds));
        }

        public void Snap(int value)
        {
            Shown = Target = value;
            exact = value;
            delay = 0f;
        }

        public bool Step(float dt)
        {
            if (!Rolling) return false;
            if (delay > 0f)
            {
                delay -= dt;
                if (delay > 0f) return false;
                dt = -delay;
                delay = 0f;
            }
            exact = Mathf.Min(Target, exact + rate * dt);
            var next = exact >= Target ? Target : Mathf.FloorToInt(exact);
            if (next == Shown) return false;
            Shown = next;
            return true;
        }
    }
}
