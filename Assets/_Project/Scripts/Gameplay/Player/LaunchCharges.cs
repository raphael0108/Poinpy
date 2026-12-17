using System;

namespace Poinpy.Gameplay
{
    public class LaunchCharges
    {
        public int Max { get; private set; }
        public int Remaining { get; private set; }
        public bool HasCharge => Remaining > 0;

        public event Action Changed;

        public LaunchCharges(int max)
        {
            Max = Math.Max(0, max);
            Remaining = Max;
        }

        public void SetMax(int max)
        {
            var (oldMax, oldRemaining) = (Max, Remaining);
            Max = Math.Max(0, max);
            Remaining = Math.Min(Remaining, Max);
            if (Max != oldMax || Remaining != oldRemaining) Changed?.Invoke();
        }

        public bool TryConsume()
        {
            if (Remaining <= 0) return false;
            Remaining--;
            Changed?.Invoke();
            return true;
        }

        public void Refill(int amount)
        {
            if (amount <= 0) return;
            SetRemaining(Math.Min(Remaining + amount, Max));
        }

        public void RefillAll() => SetRemaining(Max);

        private void SetRemaining(int value)
        {
            if (value == Remaining) return;
            Remaining = value;
            Changed?.Invoke();
        }
    }
}
