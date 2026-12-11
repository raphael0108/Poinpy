using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Quy tắc icon trên nút chữ (áp cho MỌI nút có icon qua <see cref="UiFactory"/>):
    /// khung của icon (icon gói đã có khung màu riêng) phải KHÁC màu nút, nếu không icon chìm vào nút.
    /// Trùng màu → bỏ icon (nút chữ trơn); icon trơn không khung thì không bao giờ trùng.
    /// </summary>
    public static class UiIconRules
    {
        /// <summary>Màu khung của icon gói (UI_Buttons/Kit); null = icon trơn không khung (coin, star, tick…).</summary>
        public static UiButtonStyle? FrameStyleOf(Sprite icon)
        {
            if (icon == null) return null;
            switch (icon.name)
            {
                case "UI_Button_02": // Play
                case "UI_Button_03": // Pause
                    return UiButtonStyle.Orange;
                case "UI_Button_05": // Home xanh
                    return UiButtonStyle.Blue;
                case "UI_Button_04": // Home tím
                case "UI_Button_08": // Video
                case "UI_Button_11": // Cài đặt
                    return UiButtonStyle.Purple;
                default:
                    return null;
            }
        }

        public static bool Clashes(UiButtonStyle buttonStyle, UiButtonStyle? frameStyle) => frameStyle.HasValue && frameStyle.Value == buttonStyle;

        /// <summary>Icon dùng được trên nút <paramref name="buttonStyle"/>, hoặc null nếu khung trùng màu nút.</summary>
        public static Sprite Resolve(UiButtonStyle buttonStyle, Sprite icon) =>
            Clashes(buttonStyle, FrameStyleOf(icon)) ? null : icon;
    }
}
