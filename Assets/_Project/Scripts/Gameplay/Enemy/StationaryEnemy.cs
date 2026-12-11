using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Quái đứng yên (Flower, Khu Vườn): không đi, không bay, đứng nguyên chỗ spawn trên platform và chạy Idle.
    /// Kinematic nên player không đẩy lệch được; vẫn dẫm từ trên để diệt (<see cref="PlayerStomp"/>), chạm cạnh/dưới = chết.
    /// Sinh map giữ thêm chỗ đáp cho đoạn platform có quái này (<c>stationaryExtraLandingCells</c>).
    /// Nhún theo nhịp (<see cref="BobScale"/>, số liệu ở <c>FeelConfig</c>) để luôn nổi hơn hoa trang trí đứng yên; chỉ đổi scale child hình.
    /// </summary>
    public class StationaryEnemy : EnemyBase
    {
        private static readonly int Idle = Animator.StringToHash("Idle");

        private float bobPhase;
        private bool restedAfterDeath;

        public override EnemyBehavior Behavior => EnemyBehavior.Stationary;

        protected override void Awake()
        {
            base.Awake();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.freezeRotation = true;
        }

        private void Start()
        {
            bobPhase = Random.value; // lệch pha: nhiều Flower không nhún đồng bộ
            if (animator != null) animator.Play(Idle, 0, bobPhase);
        }

        private void Update()
        {
            if (spriteRenderer == null) return;
            if (IsDead)
            {
                if (!restedAfterDeath)
                {
                    spriteRenderer.transform.localScale = Vector3.one; // clip Hurt/Die chạy ở scale gốc, không bị méo
                    restedAfterDeath = true;
                }
                return;
            }
            var feel = FeelConfig.Current;
            bobPhase += Time.deltaTime / Mathf.Max(0.05f, feel.stationaryBobSeconds);
            spriteRenderer.transform.localScale = BobScale(bobPhase, feel.stationaryBobAmount);
        }

        /// <summary>Scale theo pha (chu kỳ 1): cao ×(1 + a·s), rộng ×(1 − a·s/2), s = sin(2π·pha). Pha 0 / 0.5 = scale gốc.</summary>
        public static Vector3 BobScale(float phase, float amount)
        {
            var s = Mathf.Sin(phase * Mathf.PI * 2f) * amount;
            return new Vector3(1f - s * 0.5f, 1f + s, 1f);
        }
    }
}
