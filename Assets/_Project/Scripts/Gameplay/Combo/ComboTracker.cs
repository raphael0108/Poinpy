using System;

namespace Poinpy.Gameplay
{
    public class ComboTracker
    {
        private readonly ComboRules rules;

        public int Count { get; private set; }
        public float Multiplier => rules.GetMultiplier(Count);

        public event Action<int, float> Changed;

        public ComboTracker(ComboRules rules)
        {
            this.rules = rules;
        }

        public void RegisterLaunch()
        {
            Count++;
            Changed?.Invoke(Count, Multiplier);
        }

        public void Reset()
        {
            if (Count == 0) return;
            Count = 0;
            Changed?.Invoke(Count, Multiplier);
        }
    }
}
