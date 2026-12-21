using System;

namespace Poinpy.Gameplay
{
    public class LaunchEnergy
    {
        public int Max { get; private set; }
        public int Current { get; private set; }
        public float Ratio => Max > 0 ? (float)Current / Max : 0f;

        public event Action Changed;

        public LaunchEnergy(int max)
        {
            Max = Math.Max(0, max);
            Current = Max;
        }

        public bool CanAfford(int cost) => Current >= Math.Max(0, cost);

        public bool Spend(int cost)
        {
            if (cost <= 0) return true;
            var paid = CanAfford(cost);
            SetCurrent(Math.Max(0, Current - cost));
            return paid;
        }

        public void Add(int amount)
        {
            if (amount <= 0) return;
            SetCurrent(Math.Min(Max, Current + amount));
        }

        public void Fill() => SetCurrent(Max);

        public void FillAtLeast(int amount) => SetCurrent(Math.Max(Current, Math.Min(Max, amount)));

        private void SetCurrent(int value)
        {
            if (value == Current) return;
            Current = value;
            Changed?.Invoke();
        }
    }
}
