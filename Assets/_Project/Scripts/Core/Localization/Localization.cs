using System;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Truy cập chuỗi hiển thị theo ngôn ngữ (vi/en). Bảng nằm ở <c>Resources/Localization/strings.csv</c>
    /// (Assets/_Project/Data/Resources/Localization). Thiếu chuỗi → thử tiếng Việt → trả về chính key.
    /// </summary>
    public static class Localization
    {
        public const string ResourcePath = "Localization/strings";
        public const string FallbackLanguage = SaveSettings.LanguageVi;

        private static LocalizationTable table;

        public static string Language { get; private set; } = FallbackLanguage;

        public static event Action LanguageChanged;

        public static void SetLanguage(string language)
        {
            if (string.IsNullOrEmpty(language)) language = FallbackLanguage;
            if (language == Language) return;
            Language = language;
            LanguageChanged?.Invoke();
        }

        /// <summary>Nạp bảng từ nội dung CSV (test hoặc nguồn khác thay cho Resources).</summary>
        public static void Load(string csv) => table = LocalizationTable.Parse(csv);

        public static string Get(string key)
        {
            EnsureLoaded();
            if (table.TryGet(Language, key, out var text)) return text;
            if (table.TryGet(FallbackLanguage, key, out text)) return text;
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            var pattern = Get(key);
            try { return string.Format(pattern, args); }
            catch (FormatException) { return pattern; }
        }

        private static void EnsureLoaded()
        {
            if (table != null) return;
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null)
                Debug.LogWarning($"[Localization] Không thấy Resources/{ResourcePath}.csv – UI sẽ hiện key.");
            table = LocalizationTable.Parse(asset != null ? asset.text : string.Empty);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            table = null;
            Language = FallbackLanguage;
            LanguageChanged = null;
        }
    }
}
