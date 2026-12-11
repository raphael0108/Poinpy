using System.Globalization;

namespace Poinpy.UI
{
    /// <summary>
    /// Số coin hiển thị: dưới <see cref="ShortThreshold"/> in đủ, ngăn nghìn bằng dấu chấm (10.000, 99.999); từ ngưỡng trở lên
    /// rút gọn 1 chữ số thập phân, làm tròn XUỐNG để không hiện nhiều hơn số đang có (125 999 → 125.9K; 1 250 000 → 1.2M), bỏ ".0" (100K).
    /// </summary>
    public static class CoinFormat
    {
        public const int ShortThreshold = 100000;

        private static readonly NumberFormatInfo GroupFormat = new NumberFormatInfo { NumberGroupSeparator = ".", NumberGroupSizes = new[] { 3 } };

        private static readonly (long Unit, string Suffix)[] Units =
        {
            (1_000_000_000L, "B"),
            (1_000_000L, "M"),
            (1_000L, "K"),
        };

        public static string Short(long value)
        {
            if (value < 0) return "-" + Short(-value);
            if (value < ShortThreshold) return Grouped(value);

            foreach (var (unit, suffix) in Units)
            {
                if (value < unit) continue;
                var tenths = value * 10 / unit; // làm tròn xuống tới 0.1
                var text = tenths % 10 == 0
                    ? (tenths / 10).ToString(CultureInfo.InvariantCulture)
                    : (tenths / 10).ToString(CultureInfo.InvariantCulture) + "." + (tenths % 10).ToString(CultureInfo.InvariantCulture);
                return text + suffix;
            }
            return Grouped(value);
        }

        /// <summary>Số đầy đủ, ngăn nghìn bằng dấu chấm (12345 → "12.345").</summary>
        private static string Grouped(long value) => value.ToString("N0", GroupFormat);
    }
}
