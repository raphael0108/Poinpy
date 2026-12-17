using UnityEngine;

namespace Poinpy.Core
{
    public static class VolumeMath
    {
        public const float SilentDb = -80f;
        private const float MinLinear = 0.0001f;

        public static float ToDecibels(float linear)
        {
            if (linear <= 0f) return SilentDb;
            return Mathf.Max(SilentDb, 20f * Mathf.Log10(Mathf.Max(linear, MinLinear)));
        }
    }
}
