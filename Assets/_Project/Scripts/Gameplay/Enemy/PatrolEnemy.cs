using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Quái đi tuần (Slime, Snail, Mushroom, Cactus): đi thẳng, quay đầu khi sắp rơi khỏi mép hoặc gặp tường.
    /// </summary>
    public class PatrolEnemy : EnemyBase
    {
        private static readonly int Move = Animator.StringToHash("Move");

        [SerializeField] private LayerMask groundMask;
        [Tooltip("Tia kiểm tra mép: xuống dưới từ chân, cách thân khoảng này phía trước.")]
        [SerializeField] private float edgeCheckAhead = 0.15f;
        [SerializeField] private float edgeCheckDepth = 0.6f;
        [SerializeField] private float wallCheckDistance = 0.1f;
        [SerializeField] private float turnCooldown = 0.3f;

        private float speed = 1f;
        private int direction = -1;
        private float nextTurnTime;

        /// <summary>Hướng đi hiện tại (−1 trái, +1 phải).</summary>
        public int Direction => direction;
        public float Speed => speed;
        /// <summary>
        /// Khoảng tâm quái cách mép bục khi quay đầu = nửa thân + tia kiểm tra mép. Dùng để dự đoán đường đi của quái
        /// (bot test, gợi ý): quên khoảng này làm dự đoán lệch ≈ 0.15u mỗi lần quay đầu.
        /// </summary>
        public float EdgeTurnInset => edgeCheckAhead;

        protected override void Awake()
        {
            base.Awake();
            rb.freezeRotation = true;
        }

        private void Start()
        {
            var balance = GameContext.Balance;
            if (balance != null) speed = balance.slimeMoveSpeed;
            if (animator != null) animator.Play(Move, 0, Random.value);
            Face(direction);
        }

        private void FixedUpdate()
        {
            if (IsDead) return;

            if (Time.time >= nextTurnTime && (AtEdge() || HitsWall()))
            {
                direction = -direction;
                nextTurnTime = Time.time + turnCooldown;
                Face(direction);
            }

            var v = rb.velocity;
            v.x = direction * speed;
            rb.velocity = v;
        }

        private bool AtEdge()
        {
            var b = bodyCollider.bounds;
            var origin = new Vector2(b.center.x + direction * (b.extents.x + edgeCheckAhead), b.min.y + 0.1f);
            return !Physics2D.Raycast(origin, Vector2.down, edgeCheckDepth, groundMask);
        }

        private bool HitsWall()
        {
            var b = bodyCollider.bounds;
            return Physics2D.Raycast(b.center, Vector2.right * direction, b.extents.x + wallCheckDistance, groundMask);
        }
    }
}
