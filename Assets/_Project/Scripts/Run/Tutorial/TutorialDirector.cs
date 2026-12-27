using System;
using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Run
{
    public class TutorialDirector : MonoBehaviour
    {
        public static float? AspectOverride;

        [SerializeField] private StageBuilder builder;
        [SerializeField] private BiomeCatalog catalog;
        [SerializeField] private PlayerLife life;
        [SerializeField] private PlayerLauncher launcher;
        [SerializeField] private RespawnService respawn;
        [SerializeField] private StageSession session;
        [SerializeField] private GameCameraRig cameraRig;
        [SerializeField] private CinemachineConfiner2D confiner;
        [SerializeField] private PolygonCollider2D cameraBounds;
        [SerializeField] private Transform killZone;
        [SerializeField] private ScreenFader fader;
        [SerializeField] private BuffChoicePanel buffPanel;
        [SerializeField] private HudView hud;
        [SerializeField] private TutorialOverlay overlay;
        [Tooltip("Hiệu ứng thế giới (cảnh báo bẫy, ăn quả, chạm Cổng). Không bắt buộc.")]
        [SerializeField] private TutorialWorldFx worldFx;
        [Tooltip("3 buff cố định của bước Chọn buff.")]
        [SerializeField] private RoguelikeBuff[] buffs;

        private GameBalance balance;
        private IReadOnlyList<TutorialStepSpec> steps;
        private PlayerDive dive;
        private PlayerWallBounce wall;
        private PlayerGroundSensor sensor;
        private Rigidbody2D rb;
        private Collider2D body;
        private RunBuffs runBuffs;
        private RunBuffApplier buffApplier;
        private BuffRules buffRules;
        private bool respawning;
        private bool finishing;
        private bool buffOpen;
        private bool buffStarted;
        private bool finaleShown;
        private bool divePromptOn;
        private bool diveLaunchPromptOn;
        private bool diveGoalOn;
        private DiveCourse diveCourse;
        private bool hazardWarnOn;
        private bool diveDoneInStep;
        private bool pendingEnemyHint;
        private bool pendingChargesHint;
        private bool holdOn;
        private bool launchLatch;
        private float handGroundTime;
        private PlannerWorld plannerWorld;
        private readonly List<(Vector2 Feet, float Bonus, Vector2 Hop)> chargesHopCache = new List<(Vector2, float, Vector2)>();
        private Coroutine chargesHopJob;
        private bool chargesHopPending;
        private TutorialStepSpec chargesHopStep;
        private Vector2 chargesHopFeet;
        private Vector2 chargesHopFallback;
        private int furthestZone;
        private int lessonIndex = -1;
        private int lessonFirst;
        private int lessonLast;
        private TutorialSafety safety;

        public TutorialMode Mode { get; private set; }
        public TutorialFlow Flow { get; private set; }
        public StageLayout Layout { get; private set; }
        public StageBuildResult Stage { get; private set; }
        public IReadOnlyList<TutorialStepSpec> Steps => steps;
        public PlayerLife Life => life;
        public PlayerLauncher Launcher => launcher;
        public StageSession Session => session;
        public TutorialOverlay Overlay => overlay;
        public bool Ready { get; private set; }
        public bool Respawning => respawning;
        public bool BuffOpen => buffOpen;
        public bool SkipPromptOpen => overlay != null && overlay.IsSkipPromptOpen;
        public bool DivePromptActive => divePromptOn;
        public bool ChargesHopPending => chargesHopPending;
        public double ChargesHopMaxSliceMs { get; private set; }
        public int ChargesHopSlices { get; private set; }
        public bool DiveLaunchPromptActive => diveLaunchPromptOn;
        public Vector2 DiveLaunchDrag { get; private set; }
        public DiveLaunchKind DiveLaunchKind { get; private set; }
        public DiveCourse DiveCourse => diveCourse;
        public bool DiveGoalActive => diveGoalOn;
        public float DiveGoalTimeScale { get; private set; } = 1f;
        public AirLaunchFreeze AirFreeze { get; } = new AirLaunchFreeze();
        public bool AirFreezeActive => holdOn;
        public Vector2 AirFreezeDrag { get; private set; }
        public const string AirFreezeKey = "tut.charges.freeze";
        public const string DiveLaunchFirstKey = "tut.step.dive.launch_first";
        public bool HazardWarnActive => hazardWarnOn;
        public bool PlayerAirborne => launchLatch || (sensor != null && !sensor.IsGrounded);
        public float HandGroundSeconds => handGroundTime;
        public int RespawnCount { get; private set; }
        public TutorialSafety Safety => safety;
        public bool Finished { get; private set; }

        private void Awake()
        {
            balance = GameContext.Balance;
            TutorialLauncher.TryConsume(out var request);
            Mode = request.Mode;
            steps = TutorialSteps.CreateDefault(balance);
            ResolveRange(request);

            Flow = new TutorialFlow(steps)
            {
                StrictNotes = Mode == TutorialMode.Lesson,
                NoteLandWaitSeconds = balance != null ? balance.tutorialNoteLandWaitSeconds : 3f,
            };
            if (worldFx != null) worldFx.Bind(Flow);
            buffRules = balance != null ? BuffRules.FromBalance(balance) : default;
            runBuffs = new RunBuffs(buffRules);
            if (balance != null && launcher != null) buffApplier = new RunBuffApplier(launcher, balance, SkinLoadout.None(null));

            dive = life.GetComponent<PlayerDive>();
            wall = life.GetComponent<PlayerWallBounce>();
            body = life.GetComponent<Collider2D>();
            sensor = life.GetComponent<PlayerGroundSensor>();
            rb = life.GetComponent<Rigidbody2D>();
            safety = new TutorialSafety(OnSafetyReset);
            life.DeathGuard = safety;
            ApplyEquippedSkin();

            if (hud != null)
            {
                hud.SetPauseVisible(false);
                hud.SetStageLabelKey("tut.stage_label");
                hud.SetEnergyVisible(false);
            }
        }

        private void ResolveRange(TutorialRequest request)
        {
            lessonFirst = 0;
            lessonLast = steps.Count - 1;
            if (request.Mode != TutorialMode.Lesson) return;
            var lessons = TutorialSteps.Lessons;
            var index = Mathf.Clamp(request.Lesson, 0, lessons.Length - 1);
            lessonIndex = index;
            lessonFirst = lessons[index].FirstStep;
            lessonLast = lessons[index].LastStep;
        }

        private void ApplyEquippedSkin()
        {
            if (launcher == null) return;
            var id = SaveSystem.Instance != null ? SaveSystem.Instance.Data.equippedSkin : null;
            if (string.IsNullOrEmpty(id) && balance != null) id = balance.defaultSkinId;
            PlayerSkinApplier.Apply(launcher.gameObject, GameContext.SkinCatalog, id);
        }

        private void OnEnable()
        {
            Flow.StepStarted += OnStepStarted;
            Flow.StepCompleted += OnStepCompleted;
            Flow.StepReset += OnStepReset;
            Flow.GoalReachedEarly += OnGoalReachedEarly;
            Flow.Finished += OnFlowFinished;

            GameEvents.PlayerLaunched += OnLaunched;
            GameEvents.PlayerLanded += OnLanded;
            GameEvents.FruitCollected += OnFruit;
            GameEvents.CoinCollected += OnCoin;
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.PortalReached += OnPortal;
            TutorialZone.Entered += OnZoneEntered;
            if (dive != null) dive.DiveStarted += OnDive;
            if (wall != null) wall.Bounced += OnWallBounced;
            launcher.Tapped += OnTapped;
            life.Died += OnDied;
            if (overlay != null)
            {
                overlay.ConfirmClicked += Confirm;
                overlay.NoteTapped += Confirm;
                overlay.SkipClicked += RequestSkip;
            }
        }

        private void OnDisable()
        {
            Flow.StepStarted -= OnStepStarted;
            Flow.StepCompleted -= OnStepCompleted;
            Flow.StepReset -= OnStepReset;
            Flow.GoalReachedEarly -= OnGoalReachedEarly;
            Flow.Finished -= OnFlowFinished;

            GameEvents.PlayerLaunched -= OnLaunched;
            GameEvents.PlayerLanded -= OnLanded;
            GameEvents.FruitCollected -= OnFruit;
            GameEvents.CoinCollected -= OnCoin;
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.PortalReached -= OnPortal;
            TutorialZone.Entered -= OnZoneEntered;
            if (dive != null) dive.DiveStarted -= OnDive;
            if (wall != null) wall.Bounced -= OnWallBounced;
            launcher.Tapped -= OnTapped;
            life.Died -= OnDied;
            if (overlay != null)
            {
                overlay.ConfirmClicked -= Confirm;
                overlay.NoteTapped -= Confirm;
                overlay.SkipClicked -= RequestSkip;
            }
            ReleaseFreeze();
            TimeScaleService.SetPaused(false);
            TimeScaleService.ClearSlowMo();
            EndHazardWarn();
        }

        private void OnDestroy()
        {
            if (life != null && ReferenceEquals(life.DeathGuard, safety)) life.DeathGuard = null;
        }

        private void Start() => StartCoroutine(BeginRoutine());

        private IEnumerator BeginRoutine()
        {
            if (Debug.isDebugBuild && !Application.isEditor) Debug.Log($"[TutorialDirector] {BrowserPointerFeed.DescribeDisplay()}");
            launcher.InputEnabled = false;
            if (AspectOverride.HasValue && cameraRig != null) cameraRig.SetAspectOverride(AspectOverride);
            if (fader != null) fader.SetBlack(true);

            if (!BuildStage())
            {
                Debug.LogError("[TutorialDirector] Không dựng được Intro Stage – giữ màn đen.", this);
                yield break;
            }
            FillDemoDrags();

            var first = steps[lessonFirst];
            furthestZone = first.respawnZoneId >= 0 ? first.respawnZoneId : TutorialChunkLibrary.ZoneStart;
            var spawn = StepRespawnPoint(first);
            life.ResetForStage(spawn);
            launcher.ResetForStage();
            respawn.ResetForStage(spawn);
            session.BeginStage();
            if (cameraRig != null) cameraRig.Warp();
            GameEvents.RaiseStageStarted(0, 1, StageType.SpeedRush, 0);
            GameEvents.RaiseStageHeightsConfigured(Framing.TargetHeight, Array.Empty<float>());

            if (overlay != null)
                overlay.Bind(Camera.main, life.transform, balance != null ? balance.tutorialPanelSwitchSeconds : 1f);
            Ready = true;
            launcher.InputEnabled = true;
            Flow.Begin(lessonFirst, lessonLast);
            if (fader != null) yield return fader.FadeIn(balance != null ? balance.stageFadeSeconds : 0.35f);
        }

        private StageFraming Framing;

        private bool BuildStage()
        {
            var biome = catalog != null ? catalog.Get(0) : null;
            if (builder == null || biome == null || balance == null) return false;

            var rules = TutorialStageLayout.Rules(balance);
            Layout = TutorialStageLayout.Build(TutorialChunkLibrary.Create(), rules);
            if (Layout.Errors.Count > 0)
            {
                Debug.LogError($"[TutorialDirector] Intro Stage lỗi: {string.Join("; ", Layout.Errors)}", this);
                return false;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            foreach (var error in StageLayoutValidator.Validate(Layout, TutorialStageLayout.ValidationRules(balance, Layout)))
                Debug.LogError($"[TutorialDirector] Intro Stage: {error}", this);
#endif
            Stage = builder.Build(Layout, biome);
            Framing = StageFraming.For(Stage);
            ApplyFraming();
            return true;
        }

        private void ApplyFraming()
        {
            if (cameraBounds != null)
            {
                const float w = StageFraming.HalfWidth;
                cameraBounds.points = new[]
                {
                    new Vector2(-w, Framing.CameraBottom), new Vector2(w, Framing.CameraBottom),
                    new Vector2(w, Framing.CameraTop), new Vector2(-w, Framing.CameraTop),
                };
            }
            if (confiner != null) confiner.InvalidateCache();
            if (killZone != null)
            {
                var p = killZone.position;
                var margin = balance != null ? balance.cameraFallMargin : 0f;
                killZone.position = new Vector3(p.x, Framing.KillZoneY - margin, p.z);
            }
        }

        private void FillDemoDrags()
        {
            var world = TutorialLaunchPlanner.FromLayout(Layout, PlannerPhysics.From(balance, Physics2D.gravity.y));
            if (body != null)
            {
                world.Physics.BodyCenter = body.bounds.center.y - body.bounds.min.y;
                world.Physics.HalfWidth = body.bounds.extents.x;
            }
            plannerWorld = world;
            foreach (var step in steps)
            {
                if (!HasGroundDemo(step)) continue;
                var from = StepRespawnPoint(step) - Stage.PlayerStart;
                step.demoDrag = PlanDemo(step, new Vector2(from.x, from.y));
            }
            FillAirDemoDrags(world);
            world.HeightBonus = launcher.MaxLaunchHeightBonus;
            diveCourse = TutorialDivePlanner.Course(world, TutorialChunkLibrary.Z4, TutorialChunkLibrary.Z5, DiveHintMaxRise(balance),
                DiveGoalMinSeconds(balance));
        }

        public static float DiveHintMaxRise(GameBalance b) => b != null ? b.tutorialDiveHintMaxRiseSpeed : 3f;

        public static float DiveGoalMinSeconds(GameBalance b) =>
            TutorialDivePlanner.MinWindowSeconds(b != null ? b.tutorialDiveGoalRingRealSeconds : 0.8f, b != null ? b.tutorialDiveGoalSlowMoScale : 0.25f);

        private static bool HasGroundDemo(TutorialStepSpec step) =>
            step != null && step.hintKind == TutorialHintKind.Drag && step.id != TutorialStepId.Charges && step.GoalZoneId >= 0;

        private Vector2 PlanDemo(TutorialStepSpec step, Vector2 feet)
        {
            var world = plannerWorld;
            var target = TutorialZone.Find(step.GoalZoneId);
            if (world == null || target == null) return Vector2.zero;
            var r = target.WorldRect;
            var surface = SurfaceIndexAt(world, r.xMin, target.transform.position.y - Stage.PlayerStart.y);
            if (surface < 0) return Vector2.zero;
            world.HeightBonus = launcher.MaxLaunchHeightBonus;
            var x0 = Mathf.Max(r.xMin, world.Surfaces[surface].X0) + 0.3f;
            var x1 = Mathf.Min(r.xMax, world.Surfaces[surface].X1) - 0.3f;
            var drag = TutorialLaunchPlanner.DemoDrag(world, feet, surface, x0, x1, step.demoMinBounces);
            if (drag.sqrMagnitude > 0f || step.demoMinBounces <= 0) return drag;
            return TutorialLaunchPlanner.StepAwayFromWall(world, feet);
        }

        private void RefreshDemo(TutorialStepSpec step, bool show)
        {
            if (step != null && step.id == TutorialStepId.Charges)
            {
                RefreshChargesHop(step);
                return;
            }
            if (!HasGroundDemo(step) || Stage == null) return;
            step.demoDrag = PlanDemo(step, PlannerFeet);
            if (show && overlay != null) overlay.ShowDemoDrag(step.demoDrag);
        }

        private void FillAirDemoDrags(PlannerWorld world)
        {
            var feet = TutorialAirLaunchPlanner.ZoneFeet(Layout, TutorialChunkLibrary.ZoneLaunch);
            if (body != null) feet.x += body.bounds.center.x - life.transform.position.x;
            if (TryPlanChargesHop(feet, out var hop))
            {
                steps[(int)TutorialStepId.Charges].demoDrag = hop;
                return;
            }
            var z3 = TutorialChunkLibrary.Z3;
            var surface = TutorialAirLaunchPlanner.SurfaceIndex(world, z3);
            var cap = TutorialChunkLibrary.Z4.S - AirApexMargin;
            if (TutorialAirLaunchPlanner.TryPlan(world, feet, surface, z3.MinX + 0.5f, z3.MaxX - 0.5f, cap, out var climb, DemoHopSpread, DemoGoodMargin))
                steps[(int)TutorialStepId.Charges].demoDrag = climb.Hop;
        }

        private void RefreshChargesHop(TutorialStepSpec step)
        {
            if (Stage == null || plannerWorld == null) return;
            var feet = PlannerFeet;
            if (Mathf.Abs(feet.y - TutorialChunkLibrary.Z2.S) >= 0.3f) return;
            var bonus = launcher.MaxLaunchHeightBonus;
            if (TryCachedChargesHop(feet, bonus, out var hop))
            {
                CancelChargesHop();
                step.demoDrag = hop;
                return;
            }
            if (chargesHopPending && ReferenceEquals(chargesHopStep, step) && SameSpot(chargesHopFeet, feet)) return;
            CancelChargesHop();
            chargesHopStep = step;
            chargesHopFeet = feet;
            chargesHopFallback = step.demoDrag;
            step.demoDrag = Vector2.zero;
            if (overlay != null) overlay.ShowDemoDrag(Vector2.zero);
            chargesHopPending = true;
            ChargesHopSlices = 0;
            ChargesHopMaxSliceMs = 0;
            var job = StartCoroutine(ChargesHopRoutine(step, feet, bonus));
            if (chargesHopPending) chargesHopJob = job;
        }

        private IEnumerator ChargesHopRoutine(TutorialStepSpec step, Vector2 feet, float bonus)
        {
            var plan = new TutorialAirLaunchPlanner.HopPlan();
            var work = PlanChargesHop(feet, bonus, plan);
            var watch = new System.Diagnostics.Stopwatch();
            var longestStep = 0.0;
            while (true)
            {
                plannerWorld.HeightBonus = bonus;
                watch.Restart();
                var more = true;
                for (var n = 0; more; n++)
                {
                    var before = watch.Elapsed.TotalMilliseconds;
                    if (n > 0 && before + longestStep > ChargesHopSliceMs) break;
                    more = work.MoveNext();
                    longestStep = System.Math.Max(longestStep, watch.Elapsed.TotalMilliseconds - before);
                }
                ChargesHopSlices++;
                ChargesHopMaxSliceMs = System.Math.Max(ChargesHopMaxSliceMs, watch.Elapsed.TotalMilliseconds);
                if (!more) break;
                yield return null;
            }
            chargesHopPending = false;
            chargesHopJob = null;
            if (plan.Found) RememberChargesHop(feet, bonus, plan.Hop);
            step.demoDrag = plan.Found ? plan.Hop : chargesHopFallback;
            if (overlay != null && CanShowChargesHand(step)) overlay.ShowDemoDrag(step.demoDrag);
        }

        private bool CanShowChargesHand(TutorialStepSpec step) =>
            ReferenceEquals(Flow.Current, step) && InChargesStep && !respawning && !finishing && !buffOpen && !holdOn
            && !life.IsDead && sensor.IsGrounded && !launcher.IsAiming;

        private void CancelChargesHop()
        {
            if (!chargesHopPending) return;
            chargesHopPending = false;
            if (chargesHopJob != null) StopCoroutine(chargesHopJob);
            chargesHopJob = null;
            if (chargesHopStep != null && chargesHopStep.demoDrag.sqrMagnitude <= 0.0001f) chargesHopStep.demoDrag = chargesHopFallback;
        }

        private bool TryCachedChargesHop(Vector2 feet, float bonus, out Vector2 hop)
        {
            foreach (var entry in chargesHopCache)
            {
                if (!Mathf.Approximately(entry.Bonus, bonus) || !SameSpot(entry.Feet, feet)) continue;
                hop = entry.Hop;
                return true;
            }
            hop = Vector2.zero;
            return false;
        }

        private void RememberChargesHop(Vector2 feet, float bonus, Vector2 hop)
        {
            if (chargesHopCache.Count >= ChargesHopCacheSize) chargesHopCache.RemoveAt(0);
            chargesHopCache.Add((feet, bonus, hop));
        }

        private static bool SameSpot(Vector2 a, Vector2 b) =>
            Mathf.Abs(a.x - b.x) <= ChargesHopSameSpot && Mathf.Abs(a.y - b.y) <= ChargesHopSameSpot;

        private IEnumerator PlanChargesHop(Vector2 feet, float bonus, TutorialAirLaunchPlanner.HopPlan plan)
        {
            var z3 = TutorialChunkLibrary.Z3;
            var surface = TutorialAirLaunchPlanner.SurfaceIndex(plannerWorld, z3);
            plannerWorld.HeightBonus = bonus;
            return TutorialAirLaunchPlanner.PlanHop(plannerWorld, feet, surface, z3.MinX + 0.5f, z3.MaxX - 0.5f,
                TutorialChunkLibrary.Z4.S - AirApexMargin, AirFreezeRiseSpeed(balance), AirFreezeMinFeetY(balance), plan);
        }

        private bool TryPlanChargesHop(Vector2 feet, out Vector2 hop)
        {
            hop = Vector2.zero;
            if (plannerWorld == null) return false;
            var bonus = launcher.MaxLaunchHeightBonus;
            var plan = new TutorialAirLaunchPlanner.HopPlan();
            var work = PlanChargesHop(feet, bonus, plan);
            while (work.MoveNext()) { }
            if (!plan.Found) return false;
            RememberChargesHop(feet, bonus, plan.Hop);
            hop = plan.Hop;
            return true;
        }

        public const float ChargesHopSameSpot = 0.03f;
        public const double ChargesHopSliceMs = 4.0;
        private const int ChargesHopCacheSize = 4;

        public static float AirFreezeRiseSpeed(GameBalance b) => b != null ? b.tutorialAirFreezeRiseSpeed : 1f;

        public static float AirFreezeMinFeetY(GameBalance b) =>
            TutorialChunkLibrary.ZoneSurface(TutorialChunkLibrary.ZoneLaunch) + (b != null ? b.tutorialAirFreezeMinFeetAboveStart : 1f);

        public const float DemoHopSpread = 6f;
        public const float DemoGoodMargin = 1f;

        public const float AirApexMargin = 0.5f;

        private static int SurfaceIndexAt(PlannerWorld world, float x, float s)
        {
            for (var i = 0; i < world.Surfaces.Count; i++)
            {
                var surface = world.Surfaces[i];
                if (Mathf.Abs(surface.S - s) < 0.05f && x >= surface.X0 - 0.01f && x <= surface.X1) return i;
            }
            return -1;
        }

        private void Update()
        {
            if (!Ready || finishing) return;
            if (Input.GetKeyDown(KeyCode.Escape)) RequestSkip();
            RefreshPause();
            UpdateHandGate();
            if (SkipPromptOpen) return;
            UpdateAirFreeze();

            Flow.PlayerAirborne = PlayerAirborne;
            if (!respawning) Flow.Tick(Time.unscaledDeltaTime);
            UpdateDivePrompt();
            UpdateDiveLaunchPrompt();
            UpdateHazardWarn();
        }

        // Bàn tay kéo ẩn ngay khi phóng; chỉ hiện lại khi mèo đã đứng trên bục liên tục tutorialHandLandDelaySeconds.
        private void UpdateHandGate()
        {
            if (launchLatch && !sensor.IsGrounded) launchLatch = false;
            var standing = sensor.IsGrounded && !launchLatch && !respawning && !life.IsDead;
            handGroundTime = standing ? handGroundTime + Time.unscaledDeltaTime : 0f;
            if (overlay != null) overlay.DragHandGate = handGroundTime >= FeelConfig.Current.tutorialHandLandDelaySeconds;
        }

        private void CloseHandGate()
        {
            handGroundTime = 0f;
            if (overlay != null) overlay.DragHandGate = false;
        }

        private void UpdateDiveLaunchPrompt()
        {
            var step = Flow.Current;
            var inStep = step != null && step.id == TutorialStepId.Dive;
            var want = inStep && !respawning && !life.IsDead && !buffOpen && sensor.IsGrounded;
            if (want == diveLaunchPromptOn) return;
            diveLaunchPromptOn = want;
            if (overlay == null) return;
            if (want)
            {
                var plan = PlanDiveLaunch(PlannerFeet);
                DiveLaunchDrag = plan.Drag;
                DiveLaunchKind = plan.Kind;
                overlay.SetBodyKey(DiveLaunchFirstKey);
                overlay.SetDragPrompt(DiveLaunchDrag, true);
                return;
            }
            overlay.SetDragPrompt(Vector2.zero, false);
            if (inStep) overlay.SetBodyKey(TutorialSteps.ShortKey(TutorialStepId.Dive));
        }

        private DiveLaunch PlanDiveLaunch(Vector2 feet)
        {
            if (diveCourse == null)
                return new DiveLaunch(DiveLaunchKind.Fallback, new Vector2(0f, balance != null ? balance.maxDragDistance : 3f), false);
            diveCourse.World.HeightBonus = launcher.MaxLaunchHeightBonus;
            return TutorialDivePlanner.PlanLaunch(diveCourse, feet);
        }

        private void BeginHazardWarn()
        {
            if (!Ready || respawning || balance == null || balance.tutorialHazardWarnSeconds <= 0f) return;
            hazardWarnOn = true;
            TimeScaleService.BeginPrompt(balance.tutorialPromptTimeScale, balance.tutorialHazardWarnSeconds);
        }

        private void UpdateHazardWarn()
        {
            if (!hazardWarnOn) return;
            var step = Flow.Current;
            if (step == null || step.id != TutorialStepId.Hazard || !TimeScaleService.PromptActive) EndHazardWarn();
            else if (Input.GetMouseButtonDown(0) || HasTouchBegan()) EndHazardWarn();
        }

        private static bool HasTouchBegan()
        {
            for (var i = 0; i < Input.touchCount; i++)
                if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
            return false;
        }

        public void DismissHazardWarn() => EndHazardWarn();

        private void EndHazardWarn()
        {
            if (!hazardWarnOn) return;
            hazardWarnOn = false;
            TimeScaleService.ClearPrompt();
        }

        private void UpdateDivePrompt()
        {
            var step = Flow.Current;
            var want = step != null && step.id == TutorialStepId.Dive && !diveDoneInStep && !respawning && !life.IsDead
                       && !sensor.IsGrounded && rb.velocity.y <= DiveHintMaxRise(balance) && !launcher.IsAiming && !buffOpen;
            var goal = false;
            if (want && diveCourse != null)
            {
                var feet = PlannerFeet;
                goal = diveCourse.Window.Contains(feet);
                if (!goal && !divePromptOn && TutorialDivePlanner.Trace(diveCourse.World, feet, rb.velocity, diveCourse.Window).Entered)
                    want = false;
            }
            var baseScale = balance != null ? balance.tutorialDiveSlowMoScale : 0.45f;
            if (want != divePromptOn)
            {
                divePromptOn = want;
                if (overlay != null) overlay.SetTapPrompt(want);
                if (!want)
                {
                    diveGoalOn = false;
                    if (!launcher.IsAiming) TimeScaleService.ClearSlowMo();
                    return;
                }
                TimeScaleService.SetSlowMo(baseScale);
            }
            if (!want || goal == diveGoalOn) return;
            diveGoalOn = goal;
            DiveGoalTimeScale = goal ? DiveGoalScale() : 1f;
            TimeScaleService.SetSlowMo(goal ? DiveGoalTimeScale : baseScale);
        }

        private float DiveGoalScale()
        {
            var scale = balance != null ? balance.tutorialDiveGoalSlowMoScale : 0.25f;
            var floor = balance != null ? balance.tutorialDiveGoalMinSlowMoScale : 0.1f;
            var real = balance != null ? balance.tutorialDiveGoalRingRealSeconds : 0.8f;
            var left = TutorialDivePlanner.Trace(diveCourse.World, PlannerFeet, rb.velocity, diveCourse.Window).Seconds;
            return Mathf.Clamp(left / Mathf.Max(0.01f, real), Mathf.Min(floor, scale), scale);
        }

        private bool InChargesStep => Flow.Current != null && Flow.Current.id == TutorialStepId.Charges;

        private void UpdateAirFreeze()
        {
            if (!InChargesStep || holdOn || finishing || respawning || buffOpen || life.IsDead || launcher.IsAiming) return;
            var maxRise = AirFreezeRiseSpeed(balance);
            var minAbove = balance != null ? balance.tutorialAirFreezeMinFeetAboveStart : 1f;
            var feet = PlannerFeet;
            var above = feet.y - TutorialChunkLibrary.ZoneSurface(TutorialChunkLibrary.ZoneLaunch);
            if (!AirFreeze.ShouldEvaluate(sensor.IsGrounded, rb.velocity.y, maxRise, above, minAbove, launcher.CanLaunch)) return;
            var reachable = TryPlanAirLaunch(feet, out var drag);
            if (!AirFreeze.Evaluate(reachable)) return;
            AirFreezeDrag = drag;
            holdOn = true;
            TimeScaleService.SetHold(true);
            if (overlay == null) return;
            overlay.SetPanelHidden(false);
            overlay.ShowHintLine(AirFreezeKey, float.PositiveInfinity);
            overlay.SetDragPrompt(drag, true, ignoreGate: true);
        }

        private Vector2 PlannerFeet => new Vector2(Feet.x, Feet.y - SurfaceBaseY);

        private bool TryPlanAirLaunch(Vector2 feet, out Vector2 drag)
        {
            drag = Vector2.zero;
            if (plannerWorld == null) return false;
            var z3 = TutorialChunkLibrary.Z3;
            var surface = TutorialAirLaunchPlanner.SurfaceIndex(plannerWorld, z3);
            if (surface < 0) return false;
            var x0 = z3.MinX + 0.5f;
            var x1 = z3.MaxX - 0.5f;
            var cap = TutorialChunkLibrary.Z4.S - AirApexMargin;
            plannerWorld.HeightBonus = launcher.MaxLaunchHeightBonus;
            return TutorialAirLaunchPlanner.TryPlanAirShot(plannerWorld, feet, surface, x0, x1, cap, out drag, out _, out _);
        }

        private void ReleaseFreeze()
        {
            if (!holdOn) return;
            holdOn = false;
            TimeScaleService.SetHold(false);
            if (overlay == null) return;
            overlay.SetDragPrompt(Vector2.zero, false);
            overlay.HideHintLine();
        }

        private void OnStepStarted(TutorialStepSpec step)
        {
            if (Ready) RefreshDemo(step, false);
            launcher.Gate = step.gate;
            if (hud != null) hud.SetEnergyVisible(EnergyShownFrom(step.id));
            launcher.Energy.FillAtLeast(EnergyRules.RespawnFloor(balance));
            diveDoneInStep = false;
            diveLaunchPromptOn = false;
            ReleaseFreeze();
            pendingChargesHint = false;
            if (step.id == TutorialStepId.Charges) AirFreeze.Begin();
            EndHazardWarn();
            if (step.id == TutorialStepId.Hazard) BeginHazardWarn();
            if (overlay != null)
            {
                if (step.isFinale)
                {
                    finaleShown = true;
                    overlay.ShowFinale(step);
                    return;
                }
                overlay.ShowStep(step, step.IsConfirmOnly ? "tut.start" : null);
                ApplyGlow(step);
            }
        }

        public static bool EnergyShownFrom(TutorialStepId id) => id >= TutorialStepId.Fruit;

        private void OnStepCompleted(TutorialStepSpec step)
        {
            CancelChargesHop();
            ReleaseFreeze();
            if (overlay != null) overlay.ClearVisuals();
            EndHazardWarn();
            diveDoneInStep = true;
            diveLaunchPromptOn = false;
            if (Ready) UpdateDivePrompt();
        }

        private void ApplyGlow(TutorialStepSpec step)
        {
            if (step.highlight != TutorialHighlight.WorldZone) return;
            var zone = TutorialZone.Find(step.GoalZoneId);
            if (zone == null) return;
            var r = zone.WorldRect;
            overlay.SetGlowWorld(new Rect(r.xMin, r.yMin, r.width, GlowHeight));
        }

        private const float GlowHeight = 0.7f;

        private void OnTapped()
        {
            var step = Flow.Current;
            if (Ready && step != null && step.isNote && !step.isFinale) Confirm();
        }

        public void Confirm()
        {
            if (!Flow.IsRunning || SkipPromptOpen) return;
            Flow.Notify(new TutorialSignal(TutorialSignalKind.Confirm));
        }

        public void RequestSkip()
        {
            if (finishing || overlay == null || buffOpen) return;
            if (Flow.Current != null && Flow.Current.isFinale) return;
            if (overlay.IsSkipPromptOpen)
            {
                overlay.CloseSkipPrompt();
                RefreshPause();
                return;
            }
            var key = Mode == TutorialMode.Ftue ? "tut.skip_confirm" : "tut.exit_lesson_confirm";
            overlay.ShowSkipPrompt(Localization.Get(key), () => Skip());
            RefreshPause();
        }

        public void Skip()
        {
            if (finishing) return;
            if (Flow.IsRunning) Flow.Skip();
            else Exit();
        }

        private void RefreshPause()
        {
            var want = buffOpen || SkipPromptOpen;
            if (TimeScaleService.Paused != want) TimeScaleService.SetPaused(want);
        }

        private IEnumerator ChooseBuffRoutine()
        {
            yield return null;
            if (buffPanel == null || buffs == null || buffs.Length == 0)
            {
                Flow.Notify(new TutorialSignal(TutorialSignalKind.BuffPicked));
                yield break;
            }
            var choices = new List<RoguelikeBuff>(buffs);
            var coins = session != null ? session.RunCoins : 0;
            var price = balance != null ? balance.tutorialBuffPrice : 0;
            var prices = BuffShopRules.QuoteFlat(choices.Count, price, coins, guaranteeFree: true);
            RoguelikeBuff picked = null;
            var done = false;
            buffOpen = true;
            if (overlay != null) overlay.HideForBuffChoice();
            RefreshPause();
            buffPanel.Show(choices, buffRules, prices, coins, b => { picked = b; done = true; }, () => done = true);
            while (!done) yield return null;
            buffPanel.Hide();
            buffOpen = false;
            RefreshPause();

            if (picked != null && runBuffs.Add(picked.effect))
            {
                buffApplier?.Apply(runBuffs);
                var cost = prices[choices.IndexOf(picked)].Cost;
                if (cost > 0 && session != null) session.BeginStage(Mathf.Max(0, coins - cost), session.RunDisplayScore);
            }
            Flow.Notify(new TutorialSignal(TutorialSignalKind.BuffPicked));
        }

        private void OnLaunched(bool fromGround)
        {
            launchLatch = true;
            Flow.PlayerAirborne = true;
            CloseHandGate();
            if (InChargesStep)
            {
                CancelChargesHop();
                AirFreeze.OnLaunched(fromGround);
                ReleaseFreeze();
                if (overlay != null) overlay.SetDragPrompt(Vector2.zero, false);
            }
            Flow.Notify(new TutorialSignal(TutorialSignalKind.Launched, -1, fromGround ? 1 : 0));
        }

        private Vector2 Feet => body != null ? new Vector2(body.bounds.center.x, body.bounds.min.y) : (Vector2)life.transform.position;

        private void OnLanded()
        {
            launchLatch = false;
            Flow.PlayerAirborne = false;
            var feet = Feet;
            var height = Mathf.RoundToInt(feet.y - SurfaceBaseY);
            if (Ready && !respawning && !finishing && TutorialSafety.FellBelowStep(height, RespawnSurface(Flow.Current)))
            {
                safety.TryBlock(DeathCause.Fall);
                return;
            }
            if (InChargesStep)
            {
                AirFreeze.OnLanded();
                if (height < TutorialChunkLibrary.ZoneSurface(TutorialChunkLibrary.ZoneCharges)) ShowChargesAgain();
            }
            var stepAtLanding = Flow.Current;
            var raised = false;
            foreach (var zone in TutorialZone.All)
            {
                if (zone == null || !zone.ContainsFeet(feet)) continue;
                if (zone.ZoneId > furthestZone) furthestZone = zone.ZoneId;
                Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed, zone.ZoneId));
                raised = true;
            }
            if (!raised) Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed));

            for (var id = TutorialChunkLibrary.ZoneLaunch; id <= TutorialChunkLibrary.ZoneHazard; id++)
                if (TutorialChunkLibrary.ZoneSurface(id) <= height && id > furthestZone && TutorialZone.Find(id) != null) furthestZone = id;
            Flow.Notify(new TutorialSignal(TutorialSignalKind.HeightReached, -1, height));
            if (Ready && !respawning && !finishing && stepAtLanding != null && ReferenceEquals(stepAtLanding, Flow.Current))
                RefreshDemo(stepAtLanding, true);
        }

        private void OnGoalReachedEarly(TutorialStepSpec step)
        {
            if (overlay == null || string.IsNullOrEmpty(step.goalEarlyKey)) return;
            overlay.SetPanelHidden(false);
            overlay.ShowHintLine(step.goalEarlyKey, balance != null ? balance.tutorialGoalEarlyHintSeconds : 3f);
        }

        private float SurfaceBaseY
        {
            get
            {
                var start = TutorialZone.Find(TutorialChunkLibrary.ZoneStart);
                return start != null ? start.transform.position.y : Stage.PlayerStart.y;
            }
        }

        private void OnFruit(FruitType type, Vector3 position) =>
            Flow.Notify(new TutorialSignal(TutorialSignalKind.FruitCollected, -1, session.Combo.Count));

        private void OnCoin(Vector3 position) =>
            Flow.Notify(new TutorialSignal(TutorialSignalKind.CoinCollected, -1, session.Combo.Count));

        private void OnEnemyKilled(Vector3 position) => Flow.Notify(new TutorialSignal(TutorialSignalKind.EnemyKilled));

        private void OnPortal()
        {
            Flow.Notify(new TutorialSignal(TutorialSignalKind.PortalReached));
            var step = Flow.Current;
            var atPortal = step != null && step.id == TutorialStepId.Portal;
            if (atPortal && !buffStarted)
            {
                buffStarted = true;
                StartCoroutine(ChooseBuffRoutine());
            }
        }

        private void OnZoneEntered(int zoneId) => Flow.Notify(new TutorialSignal(TutorialSignalKind.ZoneEntered, zoneId));

        private void OnDive()
        {
            diveDoneInStep = true;
            Flow.Notify(new TutorialSignal(TutorialSignalKind.DiveStarted));
        }

        private void OnWallBounced() => Flow.Notify(new TutorialSignal(TutorialSignalKind.WallBounced));

        private int RespawnSurface(TutorialStepSpec step)
        {
            if (step == null || step.respawnZoneId < 0) return -1;
            return TutorialChunkLibrary.ZoneSurface(Mathf.Min(step.respawnZoneId, furthestZone));
        }

        private void OnSafetyReset(DeathCause cause)
        {
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
                rb.simulated = false;
            }
            launcher.CancelAim();
            HandleFailure(cause);
        }

        private void OnDied(DeathCause cause) => HandleFailure(cause);

        private void HandleFailure(DeathCause cause)
        {
            var step = Flow.Current;
            pendingEnemyHint = cause == DeathCause.Enemy && step != null && step.id == TutorialStepId.Stomp
                               && !string.IsNullOrEmpty(step.hintKey);
            ReleaseFreeze();
            if (InChargesStep)
            {
                AirFreeze.OnReset();
                pendingChargesHint = true;
            }
            if (!Flow.IsRunning)
            {
                StartCoroutine(RespawnRoutine(null));
                return;
            }
            Flow.Notify(new TutorialSignal(TutorialSignalKind.Died));
        }

        private void OnStepReset(TutorialStepSpec step) => StartCoroutine(RespawnRoutine(step));

        private Vector3 StepRespawnPoint(TutorialStepSpec step)
        {
            var zone = step != null && step.respawnZoneId >= 0 ? TutorialZone.Find(step.respawnZoneId) : null;
            return zone != null ? zone.RespawnPoint : Stage.PlayerStart;
        }

        public Vector3 RespawnPointFor(TutorialStepSpec step)
        {
            if (step == null || step.respawnZoneId < 0) return StepRespawnPoint(step);
            var zone = TutorialZone.Find(Mathf.Min(step.respawnZoneId, furthestZone));
            return zone != null ? zone.RespawnPoint : StepRespawnPoint(step);
        }

        private IEnumerator RespawnRoutine(TutorialStepSpec step)
        {
            if (respawning) yield break;
            respawning = true;
            launcher.InputEnabled = false;
            EndHazardWarn();
            ReleaseFreeze();
            if (divePromptOn)
            {
                divePromptOn = false;
                diveGoalOn = false;
                if (overlay != null) overlay.SetTapPrompt(false);
                TimeScaleService.ClearSlowMo();
            }
            var fade = balance != null ? balance.tutorialResetFadeSeconds : 0.15f;
            if (fader != null) yield return fader.FadeOut(fade);

            var point = RespawnPointFor(step ?? Flow.Current);
            life.RespawnAt(point, balance != null ? balance.tutorialRespawnInvulnerableSeconds : 1f);
            respawn.ResetForStage(point);
            launchLatch = false;
            CloseHandGate();
            RespawnCount++;
            safety.EndReset();
            respawning = false;
            launcher.InputEnabled = true;
            var current = Flow.Current;
            if (pendingEnemyHint && overlay != null && current != null && !string.IsNullOrEmpty(current.hintKey))
                overlay.ShowHintLine(current.hintKey, EnemyHintSeconds);
            pendingEnemyHint = false;
            if (pendingChargesHint) ShowChargesAgain();
            pendingChargesHint = false;

            if (fader != null) yield return fader.FadeIn(fade);
        }

        private void ShowChargesAgain()
        {
            if (overlay == null || !InChargesStep) return;
            RefreshChargesHop(Flow.Current);
            overlay.ShowStep(Flow.Current, null);
        }

        private const float EnemyHintSeconds = 3.5f;

        private void OnFlowFinished(bool skipped)
        {
            if (!skipped && Mode == TutorialMode.Lesson) TutorialProgress.MarkLessonDone(lessonIndex);
            Exit();
        }

        private void Exit()
        {
            if (finishing) return;
            finishing = true;
            launcher.InputEnabled = false;
            CancelChargesHop();
            ReleaseFreeze();
            if (overlay != null && !finaleShown) overlay.HideAll();
            TimeScaleService.SetPaused(false);
            TimeScaleService.ClearSlowMo();
            EndHazardWarn();
            if (Mode == TutorialMode.Ftue)
            {
                if (SaveSystem.Instance != null) SaveSystem.Instance.SetFtueCompleted(true);
            }
            else
            {
                HubLaunchIntent.RequestTutorialHub();
            }
            Finished = true;
            SceneLoader.Load(SceneId.Hub);
        }
    }
}
