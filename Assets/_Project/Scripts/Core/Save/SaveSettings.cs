using System;

namespace Poinpy.Core
{
    /// <summary>Cài đặt người chơi: âm lượng, ngôn ngữ, chất lượng đồ hoạ.</summary>
    [Serializable]
    public class SaveSettings
    {
        public const string LanguageVi = "vi";
        public const string LanguageEn = "en";

        public float musicVolume = 1f;
        public float sfxVolume = 1f;
        public string language = LanguageVi;
        /// <summary>0 Thấp / 1 Vừa / 2 Cao (<see cref="GraphicsQuality"/>). Mặc định Vừa.</summary>
        public int graphicsQuality = GraphicsQuality.Default;
        /// <summary>Hiện dòng mục tiêu ở đầu mỗi ải (mặc định bật).</summary>
        public bool showStageGoal = true;
        /// <summary>Rung màn hình khi dẫm/dậm/chết/boss (mặc định bật). Không phải rung máy (haptic).</summary>
        public bool screenShake = true;

        public static bool IsValidLanguage(string language) => language == LanguageVi || language == LanguageEn;
    }
}
