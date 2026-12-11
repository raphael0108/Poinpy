using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Chạm tường (layer Wall) thì nảy ra: <see cref="WallBounce"/>. Không hồi lượt, không reset combo
    /// (không phát event nào). Vận tốc trước va chạm lấy ở FixedUpdate vì solver đã triệt tiêu vx khi callback chạy.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerWallBounce : MonoBehaviour
    {
        private const float MinHorizontalNormal = 0.7f;

        [SerializeField] private LayerMask wallMask;

        private Rigidbody2D rb;
        private Vector2 preVelocity;

        /// <summary>Phát khi player thật sự nảy khỏi tường – tín hiệu cho tutorial.</summary>
        public event System.Action Bounced;

        private void Awake() => rb = GetComponent<Rigidbody2D>();

        private void FixedUpdate() => preVelocity = rb.velocity;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if ((wallMask.value & (1 << collision.gameObject.layer)) == 0) return;

            var balance = Poinpy.Core.GameContext.Balance;
            var factor = balance != null ? balance.wallBounceFactor : 0.6f;
            var center = (Vector2)rb.worldCenterOfMass;

            for (var i = 0; i < collision.contactCount; i++)
            {
                var c = collision.GetContact(i);
                var n = c.normal;
                if (Vector2.Dot(n, center - c.point) < 0f) n = -n; // quy về chiều từ tường tới player
                if (Mathf.Abs(n.x) < MinHorizontalNormal) continue;

                if (WallBounce.TryReflect(preVelocity, n.x, rb.velocity.y, factor, out var result))
                {
                    rb.velocity = result;
                    Bounced?.Invoke();
                    Poinpy.Core.GameEvents.RaiseWallBounced();
                }
                return;
            }
        }
    }
}
