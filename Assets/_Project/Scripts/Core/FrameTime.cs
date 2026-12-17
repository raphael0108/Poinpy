using UnityEngine;

namespace Poinpy.Core
{
    public static class FrameTime
    {
        public static float Clamp(float unscaledDelta, float maxDelta) => Mathf.Clamp(unscaledDelta, 0f, maxDelta);

        public static float UnscaledDelta => Clamp(Time.unscaledDeltaTime, Time.maximumDeltaTime);
    }
}
