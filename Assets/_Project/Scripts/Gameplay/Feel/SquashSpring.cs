using UnityEngine;

namespace Poinpy.Gameplay
{
    public sealed class SquashSpring
    {
        private const float MaxStep = 1f / 120f;
        private const float MaxDt = 0.1f;

        public float Value { get; private set; }
        public float Velocity { get; private set; }

        public void Kick(float value)
        {
            Value = value;
            Velocity = 0f;
        }

        public void Reset()
        {
            Value = 0f;
            Velocity = 0f;
        }

        public void Step(float dt, float target, float omega, float damping)
        {
            dt = Mathf.Clamp(dt, 0f, MaxDt);
            while (dt > 0f)
            {
                var h = Mathf.Min(dt, MaxStep);
                var accel = omega * omega * (target - Value) - 2f * damping * omega * Velocity;
                Velocity += accel * h;
                Value += Velocity * h;
                dt -= h;
            }
        }
    }
}
