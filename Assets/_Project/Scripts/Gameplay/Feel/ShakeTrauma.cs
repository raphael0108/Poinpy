using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Rung kiểu "trauma": mỗi cú va chạm cộng trauma (0..1), giảm tuyến tính; độ lệch = maxOffset × trauma² × nhiễu Perlin.</summary>
    public sealed class ShakeTrauma
    {
        public float Trauma { get; private set; }

        public void Add(float amount) => Trauma = Mathf.Clamp01(Trauma + Mathf.Max(0f, amount));

        public void Decay(float dt, float perSecond) => Trauma = Mathf.Max(0f, Trauma - Mathf.Max(0f, perSecond) * Mathf.Max(0f, dt));

        public void Clear() => Trauma = 0f;

        /// <summary>Độ lệch (units) tại thời điểm <paramref name="time"/>; 0 khi hết trauma.</summary>
        public Vector2 Offset(float maxOffset, float frequency, float time)
        {
            if (Trauma <= 0f) return Vector2.zero;
            var power = Trauma * Trauma * maxOffset;
            var t = time * frequency;
            return new Vector2((Mathf.PerlinNoise(t, 11.3f) * 2f - 1f) * power, (Mathf.PerlinNoise(t, 47.9f) * 2f - 1f) * power);
        }
    }
}
