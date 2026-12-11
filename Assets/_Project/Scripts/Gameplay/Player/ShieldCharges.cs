using System;

namespace Poinpy.Gameplay
{
    /// <summary>Số khiên còn lại trong ải (hồi đầy khi sang ải, không hồi khi hồi sinh). Thuần C# để test.</summary>
    public class ShieldCharges
    {
        public int Max { get; private set; }
        public int Remaining { get; private set; }
        public bool HasShield => Remaining > 0;

        /// <summary>Phát khi <see cref="Remaining"/> hoặc <see cref="Max"/> đổi.</summary>
        public event Action Changed;

        /// <summary>Đặt tối đa = <paramref name="max"/> và hồi đầy (đầu ải).</summary>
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
