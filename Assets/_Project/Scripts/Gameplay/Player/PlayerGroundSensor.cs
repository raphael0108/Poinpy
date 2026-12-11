using System;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Đáp xuống mặt trên đất/platform theo <see cref="LandingRules"/>; kiểm tra bằng <see cref="Rigidbody2D.GetContacts(ContactFilter2D, ContactPoint2D[])"/>
    /// + pháp tuyến (port từ PlayerController cũ). Bỏ qua một khoảng ngắn sau khi phóng để lần phóng ngang
    /// không bị tính là "vẫn chạm đất".
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerGroundSensor : MonoBehaviour
    {
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private Collider2D bodyCollider;
        [Tooltip("Giây bỏ qua mặt đất sau khi phóng.")]
        [SerializeField] private float graceAfterLaunch = 0.1f;

        private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
        private Rigidbody2D rb;
        private ContactFilter2D filter;
        private float ignoreUntil;
        private float normalThreshold = 0.5f;
        private float maxVerticalSpeed = 0.05f;
        private float surfaceTolerance = 0.05f;
        private float restMaxSpeed = 0.1f;
        private float restSeconds = 0.1f;
        private float restProbe = 0.08f;
        private readonly IdleTimer restTimer = new IdleTimer();
        private readonly RaycastHit2D[] castHits = new RaycastHit2D[4];

        public bool IsGrounded { get; private set; }
        public LayerMask GroundMask => groundMask;

        /// <summary>Chuyển từ trên không → chạm đất.</summary>
        public event Action Landed;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(groundMask);
        }

        private void Start()
        {
            var balance = Poinpy.Core.GameContext.Balance;
            if (balance == null) return;
            normalThreshold = balance.landingNormalThreshold;
            maxVerticalSpeed = balance.landingMaxVerticalSpeed;
            surfaceTolerance = balance.landingSurfaceTolerance;
            restMaxSpeed = balance.restLandingMaxSpeed;
            restSeconds = balance.restLandingSeconds;
            restProbe = balance.restProbeDistance;
        }

        public void SuppressAfterLaunch()
        {
            ignoreUntil = Time.time + graceAfterLaunch;
            IsGrounded = false;
            restTimer.Reset();
        }

        /// <summary>Đặt lại trạng thái (hồi sinh/teleport) mà không bắn <see cref="Landed"/>.</summary>
        public void ResetState()
        {
            IsGrounded = false;
            ignoreUntil = 0f;
            restTimer.Reset();
        }

        private void FixedUpdate()
        {
            var was = IsGrounded;
            var active = Time.time >= ignoreUntil && rb.simulated;
            IsGrounded = active && (CheckContacts() || CheckResting());
            if (IsGrounded && !was) Landed?.Invoke();
        }

        /// <summary>
        /// Nằm yên trên Ground (kể cả chỉ tựa góc platform + tường, pháp tuyến nghiêng nên <see cref="CheckContacts"/> không nhận):
        /// tốc độ rất nhỏ và có Ground ngay dưới đáy collider liên tục ≥ restLandingSeconds.
        /// </summary>
        private bool CheckResting()
        {
            var still = rb.velocity.sqrMagnitude <= restMaxSpeed * restMaxSpeed;
            return restTimer.Tick(Time.fixedDeltaTime, still && GroundBelowFeet(), restSeconds);
        }

        private bool GroundBelowFeet()
        {
            if (bodyCollider == null) return false;
            if (bodyCollider.Cast(Vector2.down, filter, castHits, restProbe) > 0) return true;
            var count = rb.GetContacts(filter, contacts);
            var feetY = bodyCollider.bounds.min.y;
            for (var i = 0; i < count; i++)
                if (contacts[i].point.y <= feetY + surfaceTolerance) return true;
            return false;
        }

        private bool CheckContacts()
        {
            var count = rb.GetContacts(filter, contacts);
            // Chân = đáy collider (prefab đặt đáy collider trùng đáy pixel đặc của sprite).
            var feetY = bodyCollider != null ? bodyCollider.bounds.min.y : rb.position.y;
            var vy = rb.velocity.y;
            for (var i = 0; i < count; i++)
            {
                var c = contacts[i];
                if (LandingRules.IsLanding(vy, c.normal.y, feetY, c.point.y, normalThreshold, maxVerticalSpeed, surfaceTolerance))
                    return true;
            }
            return false;
        }
    }
}
