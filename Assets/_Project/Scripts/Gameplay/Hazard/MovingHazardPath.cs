using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class MovingHazardPath
    {
        public static Vector2 Evaluate(Vector2 origin, Vector2 travel, float speed, float time, float phase)
        {
            var length = travel.magnitude * 2f;
            if (length <= 0f || speed <= 0f) return origin;
            var period = length / speed;
            var t = Mathf.Repeat(time / period + phase * 2f, 2f);
            var u = t <= 1f ? t : 2f - t;
            return origin - travel + travel * (2f * u);
        }
    }
}
