using System;

namespace Poinpy.Gameplay
{
    public static class LaunchMath
    {
        public static float SpeedForHeight(float height, float gravity)
        {
            if (height <= 0f || gravity <= 0f) return 0f;
            return (float)Math.Sqrt(2.0 * gravity * height);
        }

        public static float HeightForDrag(float drag, float minDrag, float maxDrag, float minHeight, float maxHeight)
        {
            if (maxDrag <= minDrag) return maxHeight;
            var t = Math.Min(1f, Math.Max(0f, (drag - minDrag) / (maxDrag - minDrag)));
            return minHeight + (maxHeight - minHeight) * t;
        }

        public static float SpeedForDrag(float drag, float minDrag, float maxDrag,
            float minHeight, float maxHeight, float gravity, float forceMultiplier = 1f)
        {
            var h = HeightForDrag(drag, minDrag, maxDrag, minHeight, maxHeight);
            return SpeedForHeight(h, gravity) * forceMultiplier;
        }
    }
}
