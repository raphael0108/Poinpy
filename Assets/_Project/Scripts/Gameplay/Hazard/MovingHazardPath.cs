using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Đường đi qua lại đều (A↔B) của chướng ngại di động – thuần, test được.</summary>
    public static class MovingHazardPath
    {
        /// <summary>
        /// Vị trí tại thời điểm <paramref name="time"/> trên đoạn [origin − travel, origin + travel], tốc độ <paramref name="speed"/> u/s
        /// (tam giác đều, không dừng ở hai đầu). <paramref name="phase"/> ∈ [0,1) lệch pha để các bẫy không đồng bộ.
        /// </summary>
        public static Vector2 Evaluate(Vector2 origin, Vector2 travel, float speed, float time, float phase)
        {
            var length = travel.magnitude * 2f;
            if (length <= 0f || speed <= 0f) return origin;
            var period = length / speed; // một chiều
            var t = Mathf.Repeat(time / period + phase * 2f, 2f);
            var u = t <= 1f ? t : 2f - t; // 0..1..0
            return origin - travel + travel * (2f * u);
        }
    }
}
