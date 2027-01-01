using UnityEngine;

namespace Poinpy.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerWallBounce : MonoBehaviour
    {
        private const float MinHorizontalNormal = 0.7f;

        [SerializeField] private LayerMask wallMask;

        private readonly WallBounceLanding landing = new WallBounceLanding();
        private Rigidbody2D rb;
        private PlayerGroundSensor ground;
        private PlayerLauncher launcher;
        private Vector2 preVelocity;

        public event System.Action Bounced;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            ground = GetComponent<PlayerGroundSensor>();
            launcher = GetComponent<PlayerLauncher>();
        }

        private void OnEnable()
        {
            if (launcher != null) launcher.Launched += OnLaunched;
        }

        private void OnDisable()
        {
            if (launcher != null) launcher.Launched -= OnLaunched;
            landing.Reset();
        }

        private void OnLaunched(bool fromGround) => landing.Reset();

        private void FixedUpdate()
        {
            if (landing.TryStop(ground != null && ground.IsGrounded, rb.velocity, out var stopped)) rb.velocity = stopped;
            preVelocity = rb.velocity;
        }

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
                if (Vector2.Dot(n, center - c.point) < 0f) n = -n;
                if (Mathf.Abs(n.x) < MinHorizontalNormal) continue;

                if (WallBounce.TryReflect(preVelocity, n.x, rb.velocity.y, factor, out var result))
                {
                    rb.velocity = result;
                    landing.OnBounced();
                    Bounced?.Invoke();
                    Poinpy.Core.GameEvents.RaiseWallBounced();
                }
                return;
            }
        }
    }
}
