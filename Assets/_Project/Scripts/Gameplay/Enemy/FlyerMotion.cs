using System;

namespace Poinpy.Gameplay
{
    /// <summary>Quỹ đạo quái bay (thuần): bay ngang, lượn sin theo trục dọc quanh độ cao bay.</summary>
    public static class FlyerMotion
    {
        /// <summary>Tốc độ pha sóng (rad/s) – một chu kỳ ≈ 2.5s.</summary>
        public const float WaveRate = 2.5f;

        /// <summary>Độ lệch dọc so với độ cao bay tại pha <paramref name="phase"/>, trong [−amplitude, amplitude].</summary>
        public static float WaveOffset(float phase, float amplitude) => (float)Math.Sin(phase) * Math.Abs(amplitude);

        public static float AdvancePhase(float phase, float deltaSeconds) => phase + WaveRate * deltaSeconds;
    }
}
