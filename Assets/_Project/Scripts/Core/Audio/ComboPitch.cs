using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>Pitch tiếng ăn quả theo combo: mỗi bậc tăng <c>semitonesPerStep</c> bán cung, trần <c>maxMultiplier</c> (×2.0 = 1 quãng tám).</summary>
    public static class ComboPitch
    {
        public static float Multiplier(int comboCount, float semitonesPerStep, float maxMultiplier)
        {
            var steps = Mathf.Max(0, comboCount - 1); // combo 1 (chưa chuỗi) = pitch gốc
            var pitch = Mathf.Pow(2f, steps * semitonesPerStep / 12f);
            return Mathf.Min(pitch, Mathf.Max(1f, maxMultiplier));
        }
    }
}
