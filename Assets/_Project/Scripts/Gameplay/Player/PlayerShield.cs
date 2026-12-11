using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Khiên của skin Legendary: chặn chết do trúng đòn (<see cref="ShieldRules"/>), khiên −1, bất tử ngắn + nảy lên.
    /// Thứ tự với phần còn lại: khiên (ở đây) → mạng dự phòng → bảng hồi sinh quảng cáo (đều ở GameFlowController, sau khi thật sự chết).
    /// Tạo trong Awake (API dùng được ngay); RunDirector gọi <see cref="ResetForStage"/> mỗi ải.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerLife))]
    public class PlayerShield : MonoBehaviour, IDeathGuard
    {
        private Rigidbody2D rb;
        private PlayerLife life;
        private ShieldBubbleView bubble;

        public ShieldCharges Charges { get; } = new ShieldCharges();

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            life = GetComponent<PlayerLife>();
            life.DeathGuard = this;
            Charges.Changed += OnChanged;
            bubble = ShieldBubbleView.Create(transform);
        }

        private void OnDestroy()
        {
            Charges.Changed -= OnChanged;
            if (life != null && ReferenceEquals(life.DeathGuard, this)) life.DeathGuard = null;
        }

        /// <summary>Đầu ải: hồi đầy <paramref name="perStage"/> khiên.</summary>
        public void ResetForStage(int perStage)
        {
            Charges.Reset(perStage);
            OnChanged(); // luôn báo HUD (ải mới, kể cả khi số không đổi)
        }

        public bool TryBlock(DeathCause cause)
        {
            var balance = GameContext.Balance;
            if (!ShieldRules.CanBlock(cause, balance != null && balance.shieldBlocksFall)) return false;
            if (!Charges.TryConsume()) return false;

            life.SetInvulnerable(balance != null ? balance.shieldBreakInvulnerableSeconds : 1f);
            var v = rb.velocity;
            v.y = balance != null ? balance.shieldBreakBounceVelocity : 6f;
            rb.velocity = v;
            if (bubble != null) bubble.PlayBreak();
            GameEvents.RaiseShieldBroken(transform.position);
            return true;
        }

        private void OnChanged()
        {
            if (bubble != null) bubble.SetActive(Charges.HasShield);
            GameEvents.RaiseShieldsChanged(Charges.Remaining, Charges.Max);
        }
    }
}
