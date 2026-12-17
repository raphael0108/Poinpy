using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Editor.Build
{
    public static class UiIconRules
    {
        public static UiButtonStyle? FrameStyleOf(Sprite icon)
        {
            if (icon == null) return null;
            switch (icon.name)
            {
                case "UI_Button_02":
                case "UI_Button_03":
                    return UiButtonStyle.Orange;
                case "UI_Button_05":
                    return UiButtonStyle.Blue;
                case "UI_Button_04":
                case "UI_Button_08":
                case "UI_Button_11":
                    return UiButtonStyle.Purple;
                default:
                    return null;
            }
        }

        public static bool Clashes(UiButtonStyle buttonStyle, UiButtonStyle? frameStyle) => frameStyle.HasValue && frameStyle.Value == buttonStyle;

        public static Sprite Resolve(UiButtonStyle buttonStyle, Sprite icon) =>
            Clashes(buttonStyle, FrameStyleOf(icon)) ? null : icon;
    }
}
