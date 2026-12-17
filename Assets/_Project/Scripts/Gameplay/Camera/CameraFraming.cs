using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class CameraFraming
    {
        public static float OrthoSize(float levelWidth, float widthMargin, float aspect)
        {
            if (aspect <= 0.0001f) return 0.5f * (levelWidth + widthMargin);
            return 0.5f * (levelWidth + widthMargin) / aspect;
        }
    }
}
