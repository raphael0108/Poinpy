using UnityEngine;

namespace Poinpy.Core
{
    public static class ComboPitch
    {
        public static float Multiplier(int comboCount, float semitonesPerStep, float maxMultiplier)
        {
            var steps = Mathf.Max(0, comboCount - 1);
            var pitch = Mathf.Pow(2f, steps * semitonesPerStep / 12f);
            return Mathf.Min(pitch, Mathf.Max(1f, maxMultiplier));
        }
    }
}
