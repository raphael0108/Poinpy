using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Lò xo tắt dần đưa <see cref="Value"/> về mục tiêu (ngắm: mục tiêu = độ nén; còn lại 0). Chia bước con để ổn định khi dt lớn.</summary>
    public sealed class SquashSpring
    {
        private const float MaxStep = 1f / 120f;
        private const float MaxDt = 0.1f;

        public float Value { get; private set; }
        public float Velocity { get; private set; }

        /// <summary>Đặt hình dạng ngay (vận tốc về 0): lò xo sẽ bật về mục tiêu, vượt nhẹ rồi lắng.</summary>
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

        /// <param name="omega">Tần số riêng (rad/s).</param>
        /// <param name="damping">Hệ số tắt (1 = vừa đủ không nảy).</param>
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
