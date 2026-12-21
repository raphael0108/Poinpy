using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class AimGeometry
    {
        public static float PixelsPerUnit(Camera cam, float screenHeight) =>
            cam != null && cam.orthographicSize > 0f && screenHeight > 0f ? screenHeight / (2f * cam.orthographicSize) : 1f;

        public static float PixelsPerUnit(Camera cam) => PixelsPerUnit(cam, Screen.height);

        public static Vector2 FingerDelta(Vector2 drag, Camera cam) => FingerDelta(drag, PixelsPerUnit(cam));

        public static Vector2 FingerDelta(Vector2 drag, float pixelsPerUnit) => -drag * pixelsPerUnit;

        public static Vector2 DragFromFingerDelta(Vector2 startScreen, Vector2 currentScreen, Camera cam) =>
            DragFromFingerDelta(startScreen, currentScreen, PixelsPerUnit(cam));

        public static Vector2 DragFromFingerDelta(Vector2 startScreen, Vector2 currentScreen, float pixelsPerUnit) =>
            (startScreen - currentScreen) / (pixelsPerUnit > 0f ? pixelsPerUnit : 1f);
    }
}
