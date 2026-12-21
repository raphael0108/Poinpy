using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class WebPointerMath
    {
        public static Vector2 CssToScreen(Vector2 css, Vector2 cssSize, Vector2 screenSize)
        {
            if (cssSize.x <= 0f || cssSize.y <= 0f) return css;
            return new Vector2(css.x * screenSize.x / cssSize.x, (cssSize.y - css.y) * screenSize.y / cssSize.y);
        }

        public static Vector2 ScreenToCss(Vector2 screen, Vector2 cssSize, Vector2 screenSize)
        {
            if (screenSize.x <= 0f || screenSize.y <= 0f) return screen;
            return new Vector2(screen.x * cssSize.x / screenSize.x, cssSize.y - screen.y * cssSize.y / screenSize.y);
        }
    }
}
