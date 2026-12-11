using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>
    /// Số xu hiển thị chạy dần lên giá trị thật (HUD): chờ <c>delay</c> giây (coin đang bay tới icon) rồi đếm lên trong ~<c>rollSeconds</c>.
    /// Chỉ là lớp hiển thị – số thật (save/điểm) đã cộng ngay. Giảm số hoặc đặt lại → nhảy thẳng (không đếm ngược).
    /// </summary>
    public sealed class CoinRollup
    {
        private float exact;
        private float rate;
        private float delay;

        public int Shown { get; private set; }
        public int Target { get; private set; }
        public bool Rolling => Shown != Target;

        /// <summary>Đặt giá trị thật mới. Tăng → đếm lên sau <paramref name="delaySeconds"/>; còn lại → nhảy thẳng.</summary>
        public void Set(int value, float delaySeconds, float rollSeconds)
        {
            if (value <= Shown || delaySeconds < 0f)
            {
                Snap(value);
                return;
            }
            // Đang chờ mà có coin mới: giữ mốc chờ cũ (không dồn lùi mãi); chưa chờ: mốc mới.
            if (!Rolling || delay <= 0f) delay = delaySeconds;
            Target = value;
            rate = Mathf.Max(1f, (Target - Shown) / Mathf.Max(0.01f, rollSeconds));
        }

        public void Snap(int value)
        {
            Shown = Target = value;
            exact = value;
            delay = 0f;
        }

        /// <summary>Tiến thời gian; true nếu số hiển thị đổi.</summary>
        public bool Step(float dt)
        {
            if (!Rolling) return false;
            if (delay > 0f)
            {
                delay -= dt;
                if (delay > 0f) return false;
                dt = -delay;
                delay = 0f;
            }
            exact = Mathf.Min(Target, exact + rate * dt);
            var next = exact >= Target ? Target : Mathf.FloorToInt(exact);
            if (next == Shown) return false;
            Shown = next;
            return true;
        }
    }
}
