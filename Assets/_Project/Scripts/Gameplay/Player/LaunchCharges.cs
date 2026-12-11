using System;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Số lần phóng trên không còn lại. Ăn quả/diệt quái hồi N lần nhưng không vượt tối đa;
    /// chạm đất hồi đầy. Thuần C# để test.
    /// </summary>
    public class LaunchCharges
    {
        public int Max { get; private set; }
        public int Remaining { get; private set; }
        public bool HasCharge => Remaining > 0;

        /// <summary>Phát khi <see cref="Remaining"/> hoặc <see cref="Max"/> đổi.</summary>
        public event Action Changed;

        public LaunchCharges(int max)
        {
            Max = Math.Max(0, max);
            Remaining = Max;
        }

        /// <summary>Đổi tối đa (buff skin Legendary +1…), giữ số còn lại trong giới hạn mới.</summary>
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
