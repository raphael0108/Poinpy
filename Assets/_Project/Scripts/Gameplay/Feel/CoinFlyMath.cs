using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Đường bay coin tới HUD: Bezier bậc 2 (cong lên rồi hút vào icon) + easing.</summary>
    public static class CoinFlyMath
    {
        public static Vector2 Bezier(Vector2 from, Vector2 control, Vector2 to, float t)
        {
            t = Mathf.Clamp01(t);
            var u = 1f - t;
            return u * u * from + 2f * u * t * control + t * t * to;
        }

        /// <summary>Điểm điều khiển: lệch vuông góc đường bay (luôn về phía trên) để đường cong dễ nhìn.</summary>
        public static Vector2 Control(Vector2 from, Vector2 to, float bend)
        {
            var mid = (from + to) * 0.5f;
            var dir = to - from;
            if (dir.sqrMagnitude < 0.0001f) return mid;
            var perp = new Vector2(-dir.y, dir.x).normalized;
            if (perp.y < 0f) perp = -perp;
            return mid + perp * (dir.magnitude * bend);
        }

        public static float EaseIn(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t;
        }
    }
}
