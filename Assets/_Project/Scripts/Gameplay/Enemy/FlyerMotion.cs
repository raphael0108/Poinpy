using System;

namespace Poinpy.Gameplay
{
    public static class FlyerMotion
    {
        public const float WaveRate = 2.5f;

        public static float WaveOffset(float phase, float amplitude) => (float)Math.Sin(phase) * Math.Abs(amplitude);

        public static float AdvancePhase(float phase, float deltaSeconds) => phase + WaveRate * deltaSeconds;
    }
}
