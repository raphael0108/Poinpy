using System;

namespace Poinpy.Gameplay
{
    public class ShieldCharges
    {
        public int Max { get; private set; }
        public int Remaining { get; private set; }
        public bool HasShield => Remaining > 0;

        public event Action Changed;

        public void Reset(int max)
        {
            var (oldMax, oldRemaining) = (Max, Remaining);
            Max = Math.Max(0, max);
            Remaining = Max;
            if (Max != oldMax || Remaining != oldRemaining) Changed?.Invoke();
        }

        public bool TryConsume()
        {
            if (Remaining <= 0) return false;
            Remaining--;
            Changed?.Invoke();
            return true;
        }
    }
}
