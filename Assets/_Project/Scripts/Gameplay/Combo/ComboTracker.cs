using System;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Combo = số lần phóng liên tiếp không chạm đất. Mỗi lần phóng +1, kể cả lần đầu từ mặt đất;
    /// chỉ chạm đất hoặc hồi sinh mới reset. Thuần C# để test.
    /// </summary>
    public class ComboTracker
    {
        private readonly ComboRules rules;

        public int Count { get; private set; }
        public float Multiplier => rules.GetMultiplier(Count);

        /// <summary>Số lần phóng combo, hệ số.</summary>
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
