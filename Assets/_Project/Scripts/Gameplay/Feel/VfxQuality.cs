using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class VfxQuality
    {
        public static bool ExtrasEnabled(int quality) => GraphicsQuality.ExtrasEnabled(quality);

        public static float CountScale(int quality) => GraphicsQuality.ParticleScale(quality, FeelConfig.Current);

        public static int Count(int baseCount, int quality)
        {
            if (baseCount <= 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(baseCount * CountScale(quality)));
        }
    }
}
