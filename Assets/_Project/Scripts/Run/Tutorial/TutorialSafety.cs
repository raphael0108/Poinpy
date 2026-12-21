using System;
using Poinpy.Core;
using Poinpy.Gameplay;

namespace Poinpy.Run
{
    public sealed class TutorialSafety : IDeathGuard
    {
        private readonly Action<DeathCause> reset;

        public TutorialSafety(Action<DeathCause> onReset)
        {
            reset = onReset;
        }

        public bool Resetting { get; private set; }
        public int BlockedCount { get; private set; }
        public int ResetCount { get; private set; }
        public DeathCause LastCause { get; private set; }

        public bool TryBlock(DeathCause cause)
        {
            BlockedCount++;
            if (Resetting) return true;
            Resetting = true;
            ResetCount++;
            LastCause = cause;
            reset?.Invoke(cause);
            return true;
        }

        public void EndReset() => Resetting = false;

        public static bool FellBelowStep(int landedHeight, int respawnSurface) => respawnSurface > 0 && landedHeight < respawnSurface;
    }
}
