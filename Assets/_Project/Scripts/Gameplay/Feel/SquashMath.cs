using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class SquashMath
    {
        private const float WidthFollow = 0.7f;
        private const float MinScale = 0.2f;

        public static Vector2 Scale(float amount, bool horizontal = false)
        {
            var main = Mathf.Max(MinScale, 1f - amount);
            var cross = Mathf.Max(MinScale, 1f + amount * WidthFollow);
            return horizontal ? new Vector2(main, cross) : new Vector2(cross, main);
        }

        public static float ForLanding(float fallSpeed, float min, float max, float refSpeed)
        {
            if (refSpeed <= 0f) return max;
            return Mathf.Lerp(min, max, Mathf.Clamp01(fallSpeed / refSpeed));
        }

        public static float ForAim(float strength01, float max) => Mathf.Clamp01(strength01) * max;

        public static bool IsHorizontalLaunch(Vector2 velocity) => Mathf.Abs(velocity.x) > Mathf.Abs(velocity.y) * 1.5f;
    }
}
