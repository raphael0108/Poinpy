namespace Poinpy.Core
{
    /// <summary>
    /// Chất lượng đồ hoạ, logic thuần: 0 Thấp (30 fps, tắt hạt phụ/mây/xoáy/vòng sóng/sao), 1 Vừa (60 fps, hạt 50%), 2 Cao (đầy đủ).
    /// Số liệu ở <see cref="FeelConfig"/>; áp lên máy ở <see cref="GraphicsQualityService"/>.
    /// </summary>
    public static class GraphicsQuality
    {
        public const int Low = 0;
        public const int Medium = 1;
        public const int High = 2;
        public const int Default = Medium;

        /// <summary>Giá trị ngoài 0..2 (save hỏng) → mặc định Vừa.</summary>
        public static int Normalize(int level) => level < Low || level > High ? Default : level;

        public static int TargetFrameRate(int level, FeelConfig feel)
        {
            switch (Normalize(level))
            {
                case Low: return feel.qualityLowFps;
                case High: return feel.qualityHighFps;
                default: return feel.qualityMediumFps;
            }
        }

        public static float ParticleScale(int level, FeelConfig feel)
        {
            switch (Normalize(level))
            {
                case Low: return feel.particleScaleLow;
                case High: return feel.particleScaleHigh;
                default: return feel.particleScaleMedium;
            }
        }

        /// <summary>Hạt/hiệu ứng phụ (sao, vòng sóng, xoáy Portal, mây và hạt sảnh): tắt ở Thấp.</summary>
        public static bool ExtrasEnabled(int level) => Normalize(level) > Low;
    }
}
