using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Quái bay (Bat, Ghost, Bird): bay ngang qua lại giữa hai tường, lượn sin theo trục dọc (<see cref="FlyerMotion"/>).
    /// Kinematic: không rơi, không bị player đẩy lệch; vẫn va chạm với player để <see cref="PlayerStomp"/> xử lý.
    /// </summary>
    public class FlyingEnemy : EnemyBase
    {
        private static readonly int Move = Animator.StringToHash("Move");

        [SerializeField] private LayerMask groundMask;
        [Tooltip("Độ cao bay trên điểm spawn (chân quái đứng), units.")]
        [SerializeField] private float hoverHeight = 1f;
        [SerializeField] private float wallCheckDistance = 0.1f;
        [SerializeField] private float turnCooldown = 0.3f;
        [Tooltip("Dùng số liệu Bird (birdSpeed/birdWaveAmplitude) thay vì Bat (flyerSpeed/flyerWaveAmplitude).")]
        [SerializeField] private bool useBirdStats;

        private float speed = 1.2f;
        private float amplitude = 0.5f;
        private float baseY;
        private float phase;
        private int direction = -1;
        private float nextTurnTime;

        public override EnemyBehavior Behavior => EnemyBehavior.Flyer;

        protected override void Awake()
        {
            base.Awake();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.freezeRotation = true;
        }

        private void Start()
        {
            var balance = GameContext.Balance;
            if (balance != null)
            {
                speed = useBirdStats ? balance.birdSpeed : balance.flyerSpeed;
                amplitude = useBirdStats ? balance.birdWaveAmplitude : balance.flyerWaveAmplitude;
            }
            baseY = transform.position.y + hoverHeight;
            phase = transform.position.x * 1.7f; // lệch pha theo vị trí: các quái không lượn đồng bộ
            if (animator != null) animator.Play(Move, 0, Random.value);
            Face(direction);
        }

        private void FixedUpdate()
        {
            if (IsDead) return;

            if (Time.time >= nextTurnTime && HitsWall())
            {
                direction = -direction;
                nextTurnTime = Time.time + turnCooldown;
                Face(direction);
            }

            phase = FlyerMotion.AdvancePhase(phase, Time.fixedDeltaTime);
            var p = rb.position;
            p.x += direction * speed * Time.fixedDeltaTime;
            p.y = baseY + FlyerMotion.WaveOffset(phase, amplitude);
            rb.MovePosition(p);
        }

        private bool HitsWall()
        {
            var b = bodyCollider.bounds;
            return Physics2D.Raycast(b.center, Vector2.right * direction, b.extents.x + wallCheckDistance, groundMask);
        }
    }
}
