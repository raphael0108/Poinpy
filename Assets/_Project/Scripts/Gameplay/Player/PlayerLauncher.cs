using System;
using System.Collections.Generic;
using Poinpy.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Poinpy.Gameplay
{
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

        private int pointerId = NoPointer;
        private bool aiming;
        private float pressStartRealtime;
        private Vector2 startScreen;
        private Vector2 currentScreen;

        public LaunchCharges Charges { get; private set; }
        public LaunchEnergy Energy { get; private set; }
        public bool IsAiming => aiming;
        private bool IsPressing => pointerId != NoPointer;
        public float ForceMultiplier { get; set; } = 1f;
        public bool InputEnabled { get; set; } = true;
        public IPointerSource PointerSource { get; set; } = WebGLPointerSource.UseInThisBuild
            ? new WebGLPointerSource(new BrowserPointerFeed())
            : (IPointerSource)new LegacyPointerSource();

        private InputGate gate = InputGate.All;
        public InputGate Gate
        {
            get => gate;
            set
            {
                gate = value;
                if (!gate.AllowsAimView) CancelAim();
            }
        }
        private readonly List<PointerSample> samples = new List<PointerSample>();
        public float MaxLaunchHeightBonus { get; set; }
        public float SkinLaunchHeightBonus { get; set; }

        public event Action<bool> Launched;
        public Vector2 LastLaunchVelocity { get; private set; }
        public event Action AimStarted;
        public event Action Tapped;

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
            Energy = new LaunchEnergy(balance != null ? balance.energyMax : 100);
            Energy.Changed += OnEnergyChanged;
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
            OnChargesChanged();
            OnEnergyChanged();
        }

        private void OnEnable()
        {
            GameEvents.FruitCollected += OnFruitCollected;
            GameEvents.CheckpointActivated += OnCheckpoint;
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

        private void OnDisable()
        {
            CancelAim();
            GameEvents.FruitCollected -= OnFruitCollected;
            GameEvents.CheckpointActivated -= OnCheckpoint;
        }

        private void OnFruitCollected(FruitType _, Vector3 __)
        {
            if (balance != null) Energy.Add(balance.energyPerFruit);
        }

        private void OnCheckpoint(Vector3 _)
        {
            if (balance != null) Energy.Add(balance.energyPerCheckpoint);
        }

        private void OnEnergyChanged() => GameEvents.RaiseEnergyChanged(Energy.Current, Energy.Max,
            Energy.CanAfford(balance != null ? balance.energyCostPerLaunch : 0));

        public float EnergyHeightFactor => EnergyRules.HeightFactor(Energy.Current, balance);

        private bool GroundConsumes => balance == null || balance.groundLaunchConsumesCharge;

        public bool CanLaunch => LaunchRules.CanLaunch(ground.IsGrounded, GroundConsumes, Charges);

        public void ApplyRefill(RefillSource source)
        {
            LaunchRefillRules.Apply(source, Charges, balance != null ? balance.launchRefillOnKill : 1);
        }

        private void OnChargesChanged() => GameEvents.RaiseLaunchChargesChanged(Charges.Remaining, Charges.Max);

        private void OnLanded()
        {
            if (LaunchRefillRules.Apply(RefillSource.Landing, Charges, 0))
                GameEvents.RaisePlayerLanded();
        }

        public void ResetForStage()
        {
            CancelAim();
            ground.ResetState();
            Charges.RefillAll();
            if (balance == null || balance.energyRefillOnStageStart) Energy.Fill();
        }

        private void OnRespawned()
        {
            CancelAim();
            ground.ResetState();
            Charges.RefillAll();
            Energy.FillAtLeast(EnergyRules.RespawnFloor(balance));
        }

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

            if (IsPressing && !seenPressed) CancelAim();
        }

        private void TryBeginPress(int id, Vector2 screenPos)
        {
            if (IsPointerOverUi(id, screenPos)) return;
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

        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        private bool IsPointerOverUi(int id, Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            if (PointerSource is WebGLPointerSource)
            {
                uiHits.Clear();
                es.RaycastAll(new PointerEventData(es) { position = screenPos }, uiHits);
                return uiHits.Count > 0;
            }
            return id == MouseId ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(id);
        }

        private Vector2 DragVector()
        {
            var drag = AimGeometry.DragFromFingerDelta(startScreen, currentScreen, cam);
            return Vector2.ClampMagnitude(drag, balance.maxDragDistance);
        }

        private Vector2 LaunchVelocity(Vector2 drag)
        {
            if (drag.sqrMagnitude < 0.000001f) return Vector2.zero;
            var gravity = Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale;
            var maxHeight = EnergyRules.MaxHeight(
                Poinpy.Run.RunBuffs.EffectiveMaxLaunchHeight(balance.maxLaunchHeight, MaxLaunchHeightBonus, SkinLaunchHeightBonus),
                EnergyHeightFactor, balance.minLaunchHeight);
            var speed = LaunchMath.SpeedForDrag(drag.magnitude, balance.minDragDistance, balance.maxDragDistance,
                balance.minLaunchHeight, maxHeight, gravity, ForceMultiplier);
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
                    if (wasAiming) break;
                    RequestDive();
                    Tapped?.Invoke();
                    break;
            }
        }

        private void RequestDive()
        {
            if (dive == null || ground.IsGrounded || !Gate.AllowsDive) return;
            CancelAim();
            dive.TryDive();
        }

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

            if (dive != null) dive.EndDive();
            rb.velocity = LaunchVelocity(drag);
            Energy.Spend(balance.energyCostPerLaunch);
            LastLaunchVelocity = rb.velocity;
            if (Debug.isDebugBuild && !Application.isEditor)
                Debug.Log($"[PlayerLauncher] phóng drag={drag} ({drag.magnitude:0.000}) v={rb.velocity} từ ({startScreen.x:0},{startScreen.y:0}) tới ({currentScreen.x:0},{currentScreen.y:0})");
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

        public float AimStrength => aiming && balance != null && cam != null && balance.maxDragDistance > 0f
            ? Mathf.Clamp01(DragVector().magnitude / balance.maxDragDistance)
            : 0f;

        public Vector2 AimDirection => aiming && balance != null && cam != null ? DragVector() : Vector2.zero;
    }
}
