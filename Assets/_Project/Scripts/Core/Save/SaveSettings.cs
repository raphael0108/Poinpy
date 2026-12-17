using System;

namespace Poinpy.Core
{
    [Serializable]
    public class SaveSettings
    {
        public const string LanguageVi = "vi";
        public const string LanguageEn = "en";

        public float musicVolume = 1f;
        public float sfxVolume = 1f;
        public string language = LanguageVi;
        public int graphicsQuality = GraphicsQuality.Default;
        public bool showStageGoal = true;
        public bool screenShake = true;

        public static bool IsValidLanguage(string language) => language == LanguageVi || language == LanguageEn;
    }
}
