using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Squash &amp; stretch thuần. <c>amount</c> &gt; 0 = bẹp (thấp + rộng), &lt; 0 = kéo dài (cao + hẹp), 0 = bình thường.</summary>
    public static class SquashMath
    {
        private const float WidthFollow = 0.7f; // bên kia đổi ít hơn để thể tích "gần giữ"
        private const float MinScale = 0.2f;

        /// <summary>Hệ số scale (x, y). <paramref name="horizontal"/> = trục chính là ngang (phóng ngang): đổi vai x/y.</summary>
        public static Vector2 Scale(float amount, bool horizontal = false)
        {
            var main = Mathf.Max(MinScale, 1f - amount);
            var cross = Mathf.Max(MinScale, 1f + amount * WidthFollow);
            return horizontal ? new Vector2(main, cross) : new Vector2(cross, main);
        }

        /// <summary>Độ bẹp khi đáp theo tốc độ rơi (nội suy min → max tới refSpeed).</summary>
        public static float ForLanding(float fallSpeed, float min, float max, float refSpeed)
        {
            if (refSpeed <= 0f) return max;
            return Mathf.Lerp(min, max, Mathf.Clamp01(fallSpeed / refSpeed));
        }

        /// <summary>Độ nén khi kéo ngắm: tăng dần theo lực 0..1.</summary>
        public static float ForAim(float strength01, float max) => Mathf.Clamp01(strength01) * max;

        /// <summary>Phóng chủ yếu theo chiều ngang?</summary>
        public static bool IsHorizontalLaunch(Vector2 velocity) => Mathf.Abs(velocity.x) > Mathf.Abs(velocity.y) * 1.5f;
    }
}
