using System.Globalization;
using Poinpy.Core;

namespace Poinpy.UI
{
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

        public static string Short(long value) => Short(value, Localization.Language);

        public static string Short(long value, string language)
        {
            if (value < 0) return "-" + Short(-value, language);
            if (value < ShortThreshold) return Grouped(value, language);

            foreach (var (unit, suffix) in Units)
            {
                if (value < unit) continue;
                var tenths = value * 10 / unit;
                var text = tenths % 10 == 0
                    ? (tenths / 10).ToString(CultureInfo.InvariantCulture)
                    : (tenths / 10).ToString(CultureInfo.InvariantCulture) + "." + (tenths % 10).ToString(CultureInfo.InvariantCulture);
                return text + suffix;
            }
            return Grouped(value, language);
        }

        public static string Full(long value) => Full(value, Localization.Language);

        public static string Full(long value, string language) => value < 0 ? "-" + Grouped(-value, language) : Grouped(value, language);

        private static string Grouped(long value, string language) =>
            value.ToString("N0", language == SaveSettings.LanguageEn ? EnGroupFormat : ViGroupFormat);
    }
}
