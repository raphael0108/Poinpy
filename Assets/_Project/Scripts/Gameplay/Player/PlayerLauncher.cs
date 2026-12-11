using System;
using System.Collections.Generic;
using Poinpy.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Solo: chạm giữ → kéo để ngắm (đường ngắm + slow-mo) → thả để phóng ngược hướng kéo. Không có dây.
    /// Chạm rồi thả nhanh (≤ tapMaxDuration, kéo &lt; minDragDistance) hoặc phím S / ↓ / chuột phải = Dậm xuống,
    /// phân loại bằng <see cref="PointerGesture"/>. Đường ngắm chỉ hiện khi chắc chắn không phải chạm nhanh.
    /// Lõi phóng: kẹp độ kéo, đặt thẳng <c>rb.velocity</c> theo <see cref="LaunchMath"/>; chi phí theo <see cref="LaunchRules"/>.
    /// Độ kéo đo trên màn hình rồi quy ra units, nên camera trôi trong lúc ngắm không làm lệch hướng.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerGroundSensor), typeof(PlayerLife))]
    public class PlayerLauncher : MonoBehaviour
    {
        private const int MouseId = LegacyPointerSource.MouseId;
        private const int NoPointer = int.MinValue;

        [SerializeField] private AimTrajectoryView aimView;
        [SerializeField] private Collider2D bodyCollider;

        private Rigidbody2D rb;
        private PlayerGroundSensor ground;
        private PlayerLife life;
        private PlayerDive dive;
        private GameBalance balance;
        private Camera cam;
        private readonly IdleTimer stuckTimer = new IdleTimer();

        /// <summary>Ngón/chuột đang nhấn (chưa chắc đã ngắm).</summary>
        private int pointerId = NoPointer;
        private bool aiming;
        private float pressStartRealtime;
        private Vector2 startScreen;
        private Vector2 currentScreen;

        public LaunchCharges Charges { get; private set; }
        /// <summary>Đang hiện đường ngắm + slow-mo (không gồm giai đoạn chạm nhanh).</summary>
        public bool IsAiming => aiming;
        private bool IsPressing => pointerId != NoPointer;
        /// <summary>Hệ số lực từ buff (skin Epic +5%, roguelike +10%/lần). Mặc định = 1.</summary>
        public float ForceMultiplier { get; set; } = 1f;
        public bool InputEnabled { get; set; } = true;
        /// <summary>Nguồn input (mặc định Input Manager). Test/tutorial bot gán nguồn giả lập.</summary>
        public IPointerSource PointerSource { get; set; } = new LegacyPointerSource();

        private InputGate gate = InputGate.All;
        /// <summary>Cổng input của tutorial; mặc định <see cref="InputGate.All"/> = hành vi run thật. Đổi cổng huỷ lần ngắm đang có.</summary>
        public InputGate Gate
        {
            get => gate;
            set
            {
                gate = value;
                CancelAim();
            }
        }
        private readonly List<PointerSample> samples = new List<PointerSample>();
        /// <summary>+units vào <c>maxLaunchHeight</c> từ buff roguelike; 0 = không buff. Đặt bởi <c>RunBuffApplier</c>.</summary>
        public float MaxLaunchHeightBonus { get; set; }
        /// <summary>Buff skin (tỉ lệ, 0.05 = +5%) nhân lên độ cao đỉnh tối đa.</summary>
        public float SkinLaunchHeightBonus { get; set; }

        /// <summary>Tham số: phóng từ mặt đất?</summary>
        public event Action<bool> Launched;
        /// <summary>Vận tốc vừa đặt cho lần phóng gần nhất (hướng + độ lớn), để juice quay theo hướng phóng.</summary>
        public Vector2 LastLaunchVelocity { get; private set; }
        public event Action AimStarted;

        /// <summary>
        /// Mọi thứ <see cref="RunDirector"/> có thể gọi sớm (<see cref="ResetForStage"/> trong Start của nó) phải sẵn sàng
        /// ngay sau Awake – thứ tự Start giữa các component không được đảm bảo.
        /// </summary>
        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            ground = GetComponent<PlayerGroundSensor>();
            life = GetComponent<PlayerLife>();
            dive = GetComponent<PlayerDive>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();

            balance = GameContext.Balance;
            Charges = new LaunchCharges(balance != null ? balance.maxLaunches : 2);
            Charges.Changed += OnChargesChanged;
            if (balance != null)
            {
                rb.gravityScale = balance.playerGravityScale;
                rb.mass = balance.playerMass;
            }

            ground.Landed += OnLanded;
            life.Respawned += OnRespawned;
            life.Died += OnDied;
        }

        private void Start()
        {
            cam = Camera.main;
            OnChargesChanged(); // HUD đã đăng ký event ở Awake/OnEnable của nó
        }

        private void OnDied(DeathCause _) => CancelAim();

        private void OnDestroy()
        {
            if (ground != null) ground.Landed -= OnLanded;
            if (life != null)
            {
                life.Respawned -= OnRespawned;
                life.Died -= OnDied;
            }
        }

        private void OnDisable() => CancelAim();

        private bool GroundConsumes => balance == null || balance.groundLaunchConsumesCharge;

        public bool CanLaunch => LaunchRules.CanLaunch(ground.IsGrounded, GroundConsumes, Charges);

        /// <summary>Áp luật hồi lượt. Landing đi qua <see cref="OnLanded"/>, nên chỉ Stomp cần gọi từ ngoài.</summary>
        public void ApplyRefill(RefillSource source)
        {
            LaunchRefillRules.Apply(source, Charges, balance != null ? balance.launchRefillOnKill : 1);
        }

        private void OnChargesChanged() => GameEvents.RaiseLaunchChargesChanged(Charges.Remaining, Charges.Max);

        private void OnLanded()
        {
            // Landing hồi đầy + reset combo (StageSession nghe PlayerLanded). Đáp sau khi dậm cũng đi qua đây.
            if (LaunchRefillRules.Apply(RefillSource.Landing, Charges, 0))
                GameEvents.RaisePlayerLanded();
        }

        /// <summary>Ải mới: huỷ ngắm, reset sensor đất, hồi đầy lượt.</summary>
        public void ResetForStage()
        {
            CancelAim();
            ground.ResetState();
            Charges.RefillAll();
        }

        private void OnRespawned()
        {
            CancelAim();
            ground.ResetState();
            Charges.RefillAll();
        }

        /// <summary>
        /// Cứu kẹt (anti-softlock): hết lượt, không đáp được, gần như đứng yên đủ lâu → cấp lượt phóng cứu hộ.
        /// Lượt phóng 0 + trên không + đứng yên chỉ xảy ra khi kẹt (đỉnh quỹ đạo chỉ dưới 1 khung vật lý).
        /// </summary>
        private void FixedUpdate()
        {
            if (balance == null) return;
            var stuck = !life.IsDead && !ground.IsGrounded && !Charges.HasCharge
                && rb.velocity.sqrMagnitude <= balance.rescueMaxSpeed * balance.rescueMaxSpeed;
            if (!stuckTimer.Tick(Time.fixedDeltaTime, stuck, balance.rescueIdleSeconds)) return;

            stuckTimer.Reset();
            Charges.Refill(balance.rescueCharges);
            Debug.Log($"[PlayerLauncher] Cứu kẹt: cấp {balance.rescueCharges} lượt phóng tại {rb.position}.");
        }

        private void Update()
        {
            if (balance == null || cam == null) return;
            if (life.IsDead || !InputEnabled || TimeScaleService.Paused)
            {
                CancelAim();
                return;
            }

            if (PointerSource.DivePressed) RequestDive();
            HandleSamples();

            if (!IsPressing) return;
            if (!aiming && Gate.AllowsAimView && CanLaunch && PointerGesture.ShouldShowAim(HeldSeconds, DragVector().magnitude,
                    balance.tapMaxDuration, balance.minDragDistance))
                BeginAim();
            if (aiming) UpdateAimView();
        }

        private float HeldSeconds => Time.unscaledTime - pressStartRealtime;

        private void HandleSamples()
        {
            samples.Clear();
            PointerSource.GetSamples(samples);

            var seenPressed = false;
            foreach (var sample in samples)
            {
                if (!IsPressing && sample.Phase == PointerPhase.Began)
                {
                    TryBeginPress(sample.Id, sample.ScreenPos);
                    seenPressed |= IsPressing && sample.Id == pointerId;
                }
                else if (IsPressing && sample.Id == pointerId)
                {
                    seenPressed = true;
                    currentScreen = sample.ScreenPos;
                    if (sample.Phase == PointerPhase.Ended) Release();
                    else if (sample.Phase == PointerPhase.Canceled) CancelAim();
                }
            }

            // Con trỏ đang nhấn biến mất mà không có Ended (mất focus…) → huỷ. Nguồn phải phát mẫu mỗi frame khi còn giữ.
            if (IsPressing && !seenPressed) CancelAim();
        }

        /// <summary>Bắt đầu theo dõi một lần nhấn; chưa hiện đường ngắm (có thể chỉ là chạm nhanh để dậm).</summary>
        private void TryBeginPress(int id, Vector2 screenPos)
        {
            if (IsPointerOverUi(id)) return;
            if (!Gate.AllowsPress(screenPos, new Vector2(Screen.width, Screen.height))) return;
            pointerId = id;
            aiming = false;
            pressStartRealtime = Time.unscaledTime;
            startScreen = currentScreen = screenPos;
        }

        private void BeginAim()
        {
            aiming = true;
            TimeScaleService.SetSlowMo(balance.aimSlowMoScale);
            AimStarted?.Invoke();
            GameEvents.RaiseAimStarted();
        }

        private static bool IsPointerOverUi(int id)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            return id == MouseId ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(id);
        }

        /// <summary>Vector phóng (ngược hướng kéo) theo units, đã kẹp ở maxDragDistance.</summary>
        private Vector2 DragVector()
        {
            var pixelsPerUnit = Screen.height / (2f * cam.orthographicSize);
            var drag = (startScreen - currentScreen) / pixelsPerUnit;
            return Vector2.ClampMagnitude(drag, balance.maxDragDistance);
        }

        /// <summary>Vận tốc phóng: hướng = vector kéo, độ lớn theo độ cao đỉnh. Không phụ thuộc mass.</summary>
        private Vector2 LaunchVelocity(Vector2 drag)
        {
            if (drag.sqrMagnitude < 0.000001f) return Vector2.zero;
            var gravity = Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale;
            var speed = LaunchMath.SpeedForDrag(drag.magnitude, balance.minDragDistance, balance.maxDragDistance,
                balance.minLaunchHeight, Poinpy.Run.RunBuffs.EffectiveMaxLaunchHeight(balance.maxLaunchHeight, MaxLaunchHeightBonus, SkinLaunchHeightBonus),
                gravity, ForceMultiplier);
            return drag.normalized * speed;
        }

        private Vector2 LaunchOrigin => bodyCollider != null ? (Vector2)bodyCollider.bounds.center : rb.position;

        private void UpdateAimView()
        {
            if (aimView == null) return;
            var drag = DragVector();
            var valid = drag.magnitude >= balance.minDragDistance;
            var startWorld = (Vector2)cam.ScreenToWorldPoint(startScreen);
            aimView.Show(LaunchOrigin, LaunchVelocity(drag), rb.gravityScale * Physics2D.gravity,
                startWorld, startWorld - drag, balance.maxDragDistance, valid,
                balance.trajectoryPoints, balance.trajectoryTimeStep);
        }

        private void Release()
        {
            var drag = DragVector();
            var gesture = PointerGesture.Classify(HeldSeconds, drag.magnitude, balance.tapMaxDuration, balance.minDragDistance);
            var wasAiming = aiming;
            EndAim();

            switch (gesture)
            {
                case GestureKind.Launch:
                    if (CanLaunch && Gate.AllowsLaunch) Launch(drag);
                    break;
                case GestureKind.Tap:
                    // Đã hiện đường ngắm rồi kéo về tâm = huỷ ngắm, không phải chạm nhanh.
                    if (!wasAiming) RequestDive();
                    break;
            }
        }

        /// <summary>Dậm xuống: chỉ trên không, không tốn lượt; huỷ ngắm/slow-mo đang có.</summary>
        private void RequestDive()
        {
            if (dive == null || ground.IsGrounded || !Gate.AllowsDive) return;
            CancelAim();
            dive.TryDive();
        }

        /// <summary>Phóng theo vector kéo (units) như khi thả tay; dùng cho test/AI. false nếu không được phóng.</summary>
        public bool TryLaunch(Vector2 drag)
        {
            if (balance == null || !CanLaunch) return false;
            Launch(drag);
            return true;
        }

        private void Launch(Vector2 drag)
        {
            var fromGround = ground.IsGrounded;
            if (!LaunchRules.TryPay(fromGround, GroundConsumes, Charges)) return;

            if (dive != null) dive.EndDive(); // phóng huỷ trạng thái dậm
            rb.velocity = LaunchVelocity(drag);
            LastLaunchVelocity = rb.velocity;
            ground.SuppressAfterLaunch();

            Launched?.Invoke(fromGround);
            GameEvents.RaisePlayerLaunched(fromGround);
        }

        public void CancelAim()
        {
            if (!IsPressing) return;
            EndAim();
        }

        private void EndAim()
        {
            var wasAiming = aiming;
            pointerId = NoPointer;
            aiming = false;
            if (!wasAiming) return;
            TimeScaleService.ClearSlowMo();
            if (aimView != null) aimView.Hide();
        }

        /// <summary>Lực kéo hiện tại 0..1 (độ kéo / maxDragDistance); 0 nếu không ngắm. Dùng cho squash khi ngắm.</summary>
        public float AimStrength => aiming && balance != null && cam != null && balance.maxDragDistance > 0f
            ? Mathf.Clamp01(DragVector().magnitude / balance.maxDragDistance)
            : 0f;

        /// <summary>Hướng đang ngắm (để quay mặt nhân vật), zero nếu không ngắm.</summary>
        public Vector2 AimDirection => aiming && balance != null && cam != null ? DragVector() : Vector2.zero;
    }
}
