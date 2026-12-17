namespace Poinpy.Core
{
    public static class GraphicsQuality
    {
        public const int Low = 0;
        public const int Medium = 1;
        public const int High = 2;
        public const int Default = Medium;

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

        public static bool ExtrasEnabled(int level) => Normalize(level) > Low;
    }
}
