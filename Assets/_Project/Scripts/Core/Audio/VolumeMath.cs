using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>Quy đổi âm lượng tuyến tính (slider 0..1) sang dB cho AudioMixer.</summary>
    public static class VolumeMath
    {
        public const float SilentDb = -80f;
        private const float MinLinear = 0.0001f; // 20·log10(0.0001) = −80 dB

        /// <summary>20·log10(max(v, 0.0001)): 1 → 0 dB, 0.5 ≈ −6 dB, 0 → −80 dB (tắt hẳn).</summary>
        public static float ToDecibels(float linear)
        {
            if (linear <= 0f) return SilentDb;
            return Mathf.Max(SilentDb, 20f * Mathf.Log10(Mathf.Max(linear, MinLinear)));
        }
    }
}
