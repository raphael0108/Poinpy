using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Mật độ hạt theo Chất lượng đồ hoạ (<see cref="GraphicsQuality"/>): Thấp tắt hạt phụ (vòng sóng, sao) và giảm hạt chính; Vừa 50%; Cao đủ.</summary>
    public static class VfxQuality
    {
        public static bool ExtrasEnabled(int quality) => GraphicsQuality.ExtrasEnabled(quality);

        public static float CountScale(int quality) => GraphicsQuality.ParticleScale(quality, FeelConfig.Current);

        /// <summary>Số hạt thực tế (≥ 1 khi <paramref name="baseCount"/> &gt; 0).</summary>
        public static int Count(int baseCount, int quality)
        {
            if (baseCount <= 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(baseCount * CountScale(quality)));
        }
    }
}
