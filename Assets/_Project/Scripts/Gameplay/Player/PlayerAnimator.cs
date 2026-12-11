using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Chọn state của controller <c>Player_Base</c> theo trạng thái gameplay:
    /// Idle / Aim / Launch (→Fly tự động) / Fly / Fall / Dive (clip Fall) / Land (→Idle tự động) / Die.
    /// Chạm đất từ trên không → Land rồi để controller tự sang Idle (không Play Idle đè).
    /// </summary>
    [RequireComponent(typeof(PlayerLauncher), typeof(PlayerGroundSensor), typeof(PlayerLife))]
    public class PlayerAnimator : MonoBehaviour
    {
        private const float FlyVelocityThreshold = 0.1f;
        private const float FlipVelocityThreshold = 0.1f;

        private static readonly int Idle = Animator.StringToHash("Idle");
        private static readonly int Aim = Animator.StringToHash("Aim");
        private static readonly int Launch = Animator.StringToHash("Launch");
        private static readonly int Fly = Animator.StringToHash("Fly");
        private static readonly int Fall = Animator.StringToHash("Fall");
        private static readonly int Land = Animator.StringToHash("Land");
        private static readonly int Dive = Animator.StringToHash("Dive");
        private static readonly int Die = Animator.StringToHash("Die");

        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [Tooltip("Sprite gốc nhìn sang phải? false → đảo flipX.")]
        [SerializeField] private bool spriteFacesRight = true;

        private PlayerLauncher launcher;
        private PlayerGroundSensor ground;
        private PlayerLife life;
        private PlayerDive dive;
        private Rigidbody2D rb;

        private int current;
        private int playFrame;
        private bool launchPending;
        private bool landPending;

        private void Awake()
        {
            launcher = GetComponent<PlayerLauncher>();
            ground = GetComponent<PlayerGroundSensor>();
            life = GetComponent<PlayerLife>();
            dive = GetComponent<PlayerDive>();
            rb = GetComponent<Rigidbody2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnEnable()
        {
            launcher.Launched += OnLaunched;
            ground.Landed += OnLanded;
            life.Respawned += OnRespawned;
        }

        private void OnDisable()
        {
            launcher.Launched -= OnLaunched;
            ground.Landed -= OnLanded;
            life.Respawned -= OnRespawned;
        }

        private void OnLaunched(bool fromGround) => launchPending = true;
        private void OnLanded() => landPending = true;

        private void OnRespawned()
        {
            launchPending = landPending = false;
            current = 0;
        }

        private void Update()
        {
            if (animator == null) return;
            SyncCurrentFromAnimator();

            if (life.IsDead)
            {
                if (current != Die) Play(Die);
                return;
            }

            UpdateFacing();

            if (launcher.IsAiming)
            {
                launchPending = landPending = false;
                if (current != Aim) Play(Aim);
                return;
            }

            if (launchPending)
            {
                launchPending = landPending = false;
                Play(Launch);
                return;
            }

            if (ground.IsGrounded)
            {
                if (landPending)
                {
                    landPending = false;
            if (dive != null && dive.IsDiving)
            {
                if (current != Dive) Play(Dive);
                return;
            }
                    Play(Land);
                }
                else if (current == Aim || current == Fly || current == Fall || current == Dive || current == Launch || current == Die)
                {
                    Play(Idle);
                }
                return;
            }

            landPending = false;
            // Để clip Launch chạy hết rồi controller tự sang Fly.
            if (current == Launch) return;
            var target = rb.velocity.y > FlyVelocityThreshold ? Fly : Fall;
            if (current != target) Play(target);
        }

        private void Play(int stateHash)
        {
            animator.Play(stateHash, 0, 0f);
            current = stateHash;
            playFrame = Time.frameCount;
        }

        /// <summary>Controller tự chuyển state (Launch→Fly, Land→Idle) nên đồng bộ lại sau khi Play đã có hiệu lực.</summary>
        private void SyncCurrentFromAnimator()
        {
            if (Time.frameCount <= playFrame + 1) return;
            current = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
        }

        private void UpdateFacing()
        {
            if (spriteRenderer == null) return;
            var dx = launcher.IsAiming ? launcher.AimDirection.x : rb.velocity.x;
            var threshold = launcher.IsAiming ? 0.01f : FlipVelocityThreshold;
            if (Mathf.Abs(dx) < threshold) return;
            spriteRenderer.flipX = spriteFacesRight ? dx < 0f : dx > 0f;
        }
    }
}
