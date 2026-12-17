using System.Globalization;
using Poinpy.Core;

namespace Poinpy.UI
{
    /// <summary>
    /// Số coin hiển thị: dưới <see cref="ShortThreshold"/> in đủ, ngăn nghìn theo ngôn ngữ: tiếng Việt dấu chấm (10.000), tiếng Anh dấu phẩy (10,000); từ ngưỡng trở lên
    /// rút gọn 1 chữ số thập phân, làm tròn XUỐNG để không hiện nhiều hơn số đang có (125 999 → 125.9K; 1 250 000 → 1.2M), bỏ ".0" (100K).
    /// </summary>
    public static class CoinFormat
    {
        public const int ShortThreshold = 100000;

        private static readonly NumberFormatInfo ViGroupFormat = new NumberFormatInfo { NumberGroupSeparator = ".", NumberGroupSizes = new[] { 3 } };
        private static readonly NumberFormatInfo EnGroupFormat = new NumberFormatInfo { NumberGroupSeparator = ",", NumberGroupSizes = new[] { 3 } };

        private static readonly (long Unit, string Suffix)[] Units =
        {
            (1_000_000_000L, "B"),
            (1_000_000L, "M"),
            (1_000L, "K"),
        };

        /// <summary>Theo ngôn ngữ đang chọn của <see cref="Localization"/>.</summary>
        public static string Short(long value) => Short(value, Localization.Language);

        public static string Short(long value, string language)
        {
            if (value < 0) return "-" + Short(-value, language);
            if (value < ShortThreshold) return Grouped(value, language);

            foreach (var (unit, suffix) in Units)
            {
                if (value < unit) continue;
                var tenths = value * 10 / unit; // làm tròn xuống tới 0.1
                var text = tenths % 10 == 0
                    ? (tenths / 10).ToString(CultureInfo.InvariantCulture)
                    : (tenths / 10).ToString(CultureInfo.InvariantCulture) + "." + (tenths % 10).ToString(CultureInfo.InvariantCulture);
                return text + suffix;
            }
            return Grouped(value, language);
        }

        /// <summary>Số đầy đủ, có ngăn nghìn (vi: 12345 → "12.345"; en: "12,345").</summary>
        public static string Full(long value) => Full(value, Localization.Language);

        public static string Full(long value, string language) => value < 0 ? "-" + Grouped(-value, language) : Grouped(value, language);

        private static string Grouped(long value, string language) =>
            value.ToString("N0", language == SaveSettings.LanguageEn ? EnGroupFormat : ViGroupFormat);
    }
}
