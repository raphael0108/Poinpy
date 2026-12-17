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
    /// <summary>
    /// Điều khiển scene Tutorial: dựng Intro Stage từ chunk cố định, nối tín hiệu gameplay vào
    /// <see cref="TutorialFlow"/>, áp <see cref="InputGate"/> theo bước, đặt lại player tại điểm của bước khi chết (không bao giờ thua),
    /// và kết thúc → lưu <c>ftueCompleted</c> (mode Ftue) → Hub. Scene này KHÔNG có <c>GameFlowController</c>/<c>RunSettlement</c>
    /// nên không thể cộng coin/thưởng. Mọi thứ gọi từ ngoài dùng được ngay sau Awake; dựng ải chạy ở Start như <see cref="RunDirector"/>.
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        /// <summary>Test: ép tỉ lệ khung (batch có thể là cửa sổ ngang). null = theo màn hình.</summary>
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
        private bool hazardWarnOn;
        private bool diveDoneInStep;
        private bool pendingEnemyHint;
        private int furthestZone;
        private float thinSurfaceY;
        private float lastFeetY;
        private int lessonIndex = -1;
        private int lessonFirst;
        private int lessonLast;

        public TutorialMode Mode { get; private set; }
        public TutorialFlow Flow { get; private set; }
        public StageLayout Layout { get; private set; }
        public StageBuildResult Stage { get; private set; }
        public IReadOnlyList<TutorialStepSpec> Steps => steps;
        public PlayerLife Life => life;
        public PlayerLauncher Launcher => launcher;
        public StageSession Session => session;
        public TutorialOverlay Overlay => overlay;
        /// <summary>Ải đã dựng và flow đã chạy.</summary>
        public bool Ready { get; private set; }
        public bool Respawning => respawning;
        /// <summary>Bảng chọn buff đang mở (game đang tạm dừng).</summary>
        public bool BuffOpen => buffOpen;
        /// <summary>Hộp xác nhận Bỏ qua đang mở (game đang tạm dừng).</summary>
        public bool SkipPromptOpen => overlay != null && overlay.IsSkipPromptOpen;
        /// <summary>Đang hiện vòng chạm + slow-mo nhẹ của bước Dậm xuống.</summary>
        public bool DivePromptActive => divePromptOn;
        /// <summary>Đang trong khung dừng cảnh báo bẫy (slow-mo gần như đứng hình, chạm để bỏ qua).</summary>
        public bool HazardWarnActive => hazardWarnOn;
        /// <summary>Số lần đặt lại player (chết/rơi).</summary>
        public int RespawnCount { get; private set; }
        /// <summary>Thoát scene xong (đã ghi save nếu cần, đã gọi load Hub).</summary>
        public bool Finished { get; private set; }

        private void Awake()
        {
            balance = GameContext.Balance;
            TutorialLauncher.TryConsume(out var request);
            Mode = request.Mode;
            steps = TutorialSteps.CreateDefault(balance);
            ResolveRange(request);

            Flow = new TutorialFlow(steps) { StrictNotes = Mode == TutorialMode.Lesson };
            if (worldFx != null) worldFx.Bind(Flow);
            buffRules = balance != null ? BuffRules.FromBalance(balance) : default;
            runBuffs = new RunBuffs(buffRules);
            if (balance != null && launcher != null) buffApplier = new RunBuffApplier(launcher, balance, SkinLoadout.None(null));

            dive = life.GetComponent<PlayerDive>();
            wall = life.GetComponent<PlayerWallBounce>();
            body = life.GetComponent<Collider2D>();
            sensor = life.GetComponent<PlayerGroundSensor>();
            rb = life.GetComponent<Rigidbody2D>();
            ApplyEquippedSkin();

            if (hud != null)
            {
                hud.SetPauseVisible(false);
                hud.SetStageLabelKey("tut.stage_label"); // "Hướng dẫn", không phải "Khu Vườn – Ải 1/1"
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

        /// <summary>Chỉ ngoại hình skin đang mặc; KHÔNG áp buff skin/khiên (lượt luôn 2 như lời dạy).</summary>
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
            life.Died -= OnDied;
            if (overlay != null)
            {
                overlay.ConfirmClicked -= Confirm;
                overlay.NoteTapped -= Confirm;
                overlay.SkipClicked -= RequestSkip;
            }
            TimeScaleService.SetPaused(false);
            TimeScaleService.ClearSlowMo();
            EndHazardWarn();
        }

        private void Start() => StartCoroutine(BeginRoutine());

        // ---------- Dựng ải ----------

        private IEnumerator BeginRoutine()
        {
            launcher.InputEnabled = false;
            if (AspectOverride.HasValue && cameraRig != null) cameraRig.SetAspectOverride(AspectOverride);
            if (fader != null) fader.SetBlack(true);

            if (!BuildStage())
            {
                Debug.LogError("[TutorialDirector] Không dựng được Intro Stage – giữ màn đen.", this);
                yield break;
            }
            FillDemoDrags();
            var thinReference = TutorialZone.Find(TutorialChunkLibrary.ZoneStart);
            var floorY = thinReference != null ? thinReference.transform.position.y : Stage.PlayerStart.y;
            thinSurfaceY = floorY + TutorialChunkLibrary.Thin.S;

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
            lastFeetY = Feet.y;
            Flow.Begin(lessonFirst, lessonLast);
            if (fader != null) yield return fader.FadeIn(balance != null ? balance.stageFadeSeconds : 0.35f);
            Ready = true;
            launcher.InputEnabled = true;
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

        /// <summary>Hướng kéo mẫu (units) cho các bước có gợi ý Drag, tính từ điểm đặt lại của bước tới bục đích (cũng là dữ liệu cho gợi ý Drag).</summary>
        private void FillDemoDrags()
        {
            var world = TutorialLaunchPlanner.FromLayout(Layout, PlannerPhysics.From(balance, Physics2D.gravity.y));
            foreach (var step in steps)
            {
                if (step.hintKind != TutorialHintKind.Drag) continue;
                var goal = step.GoalZoneId;
                if (goal < 0) continue;
                var from = StepRespawnPoint(step) - Stage.PlayerStart;
                var target = TutorialZone.Find(goal);
                if (target == null) continue;
                var r = target.WorldRect;
                var surface = SurfaceIndexAt(world, r.xMin, target.transform.position.y - Stage.PlayerStart.y);
                if (surface < 0) continue;
                step.demoDrag = TutorialLaunchPlanner.DemoDrag(world, new Vector2(from.x, from.y), surface,
                    Mathf.Max(r.xMin, world.Surfaces[surface].X0) + 0.3f, Mathf.Min(r.xMax, world.Surfaces[surface].X1) - 0.3f);
            }
        }

        private static int SurfaceIndexAt(PlannerWorld world, float x, float s)
        {
            for (var i = 0; i < world.Surfaces.Count; i++)
            {
                var surface = world.Surfaces[i];
                if (Mathf.Abs(surface.S - s) < 0.05f && x >= surface.X0 - 0.01f && x <= surface.X1) return i;
            }
            return -1;
        }

        // ---------- Vòng lặp ----------

        private void Update()
        {
            if (!Ready || finishing) return;
            if (Input.GetKeyDown(KeyCode.Escape)) RequestSkip(); // Back (Android) / Esc = hộp xác nhận Bỏ qua
            RefreshPause();
            if (SkipPromptOpen) return; // game đang dừng: không đếm thời gian bước/thẻ, không nhắc

            if (!respawning) Flow.Tick(Time.unscaledDeltaTime);
            UpdateDivePrompt();
            UpdatePassThroughHint();
            UpdateHazardWarn();
        }

        /// <summary>
        /// Đầu bước Bẫy (mọi chế độ: kể cả Replay/Lesson): <see cref="TimeScaleService.BeginPrompt"/> làm game gần như đứng hình
        /// <c>tutorialHazardWarnSeconds</c> giây thật, <see cref="TutorialWorldFx"/> nhấp TUT_Hazard_Warning trên từng bẫy, viền sáng của bước lo phần zone.
        /// Chạm màn hình để bỏ qua sớm; hết giờ / hết bước / chết / thoát thì trả timeScale.
        /// </summary>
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

        /// <summary>Bỏ qua khung dừng ngay (chạm màn hình; test gọi trực tiếp).</summary>
        public void DismissHazardWarn() => EndHazardWarn();

        private void EndHazardWarn()
        {
            if (!hazardWarnOn) return;
            hazardWarnOn = false;
            TimeScaleService.ClearPrompt();
        }

        /// <summary>
        /// Bước Dậm xuống: chỉ khi player ĐANG TRÊN KHÔNG (gần đỉnh quỹ đạo hoặc đang rơi) mới hiện vòng chạm + slow-mo nhẹ để kịp chạm;
        /// chạm đất / đã dậm / hết bước / đang ngắm / đang đặt lại → tắt cả hai ngay.
        /// </summary>
        private void UpdateDivePrompt()
        {
            var step = Flow.Current;
            var maxRise = balance != null ? balance.tutorialDiveHintMaxRiseSpeed : 3f;
            var want = step != null && step.id == TutorialStepId.Dive && !diveDoneInStep && !respawning && !life.IsDead
                       && !sensor.IsGrounded && rb.velocity.y <= maxRise && !launcher.IsAiming && !buffOpen;
            if (want == divePromptOn) return;
            divePromptOn = want;
            if (overlay != null) overlay.SetTapPrompt(want);
            if (want) TimeScaleService.SetSlowMo(balance != null ? balance.tutorialDiveSlowMoScale : 0.45f);
            else if (!launcher.IsAiming) TimeScaleService.ClearSlowMo(); // đang ngắm thì slow-mo của ngắm lo
        }

        /// <summary>Bước Lượt phóng: bay xuyên bục mỏng từ dưới lên → nhắc "không hồi lượt".</summary>
        private void UpdatePassThroughHint()
        {
            var feet = Feet;
            var step = Flow.Current;
            if (overlay != null && step != null && step.id == TutorialStepId.Charges && !string.IsNullOrEmpty(step.hintKey)
                && lastFeetY < thinSurfaceY && feet.y >= thinSurfaceY)
            {
                var thin = TutorialChunkLibrary.Thin;
                if (feet.x >= thin.MinX && feet.x <= thin.MaxX) overlay.ShowHintLine(step.hintKey, 2.5f);
            }
            lastFeetY = feet.y;
        }

        // ---------- Bước ----------

        private void OnStepStarted(TutorialStepSpec step)
        {
            launcher.Gate = step.gate;
            diveDoneInStep = false;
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

        /// <summary>Hết bước = tắt MỌI thứ của bước đó (gợi ý, lớp tối, dòng nhắc, slow-mo); bước kế (nếu có) dựng lại từ đầu.</summary>
        private void OnStepCompleted(TutorialStepSpec step)
        {
            if (overlay != null) overlay.ClearVisuals();
            EndHazardWarn();
            diveDoneInStep = true; // chặn vòng chạm của bước cũ
            if (Ready) UpdateDivePrompt();
        }

        private void ApplyGlow(TutorialStepSpec step)
        {
            if (step.highlight != TutorialHighlight.WorldZone) return;
            var zone = TutorialZone.Find(step.GoalZoneId);
            if (zone == null) return;
            var r = zone.WorldRect;
            overlay.SetGlowWorld(new Rect(r.xMin, r.yMin, r.width, GlowHeight)); // dải sát mặt bục
        }

        private const float GlowHeight = 0.7f;

        /// <summary>Bấm nút xác nhận (Welcome), chạm thẻ ghi chú hoặc chạm màn kết.</summary>
        public void Confirm()
        {
            if (!Flow.IsRunning || SkipPromptOpen) return;
            Flow.Notify(new TutorialSignal(TutorialSignalKind.Confirm));
        }

        /// <summary>Bấm Bỏ qua / Back: hỏi xác nhận (Ftue: "Bỏ qua hướng dẫn?"; bài luyện tập: "Thoát bài luyện tập?"). Bấm lần nữa = đóng hộp.</summary>
        public void RequestSkip()
        {
            if (finishing || overlay == null || buffOpen) return;
            if (Flow.Current != null && Flow.Current.isFinale) return; // màn kết không có Bỏ qua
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

        /// <summary>Bỏ qua ngay, không hỏi (đã xác nhận).</summary>
        public void Skip()
        {
            if (finishing) return;
            if (Flow.IsRunning) Flow.Skip();
            else Exit();
        }

        /// <summary>Tạm dừng game khi có hộp xác nhận / bảng buff; ngược lại chạy bình thường.</summary>
        private void RefreshPause()
        {
            var want = buffOpen || SkipPromptOpen;
            if (TimeScaleService.Paused != want) TimeScaleService.SetPaused(want);
        }

        private IEnumerator ChooseBuffRoutine()
        {
            yield return null; // sau khi StepStarted trả về hết
            if (buffPanel == null || buffs == null || buffs.Length == 0)
            {
                Flow.Notify(new TutorialSignal(TutorialSignalKind.BuffPicked));
                yield break;
            }
            var choices = new List<RoguelikeBuff>(buffs);
            RoguelikeBuff picked = null;
            buffOpen = true;
            if (overlay != null) overlay.HideForBuffChoice();
            RefreshPause();
            buffPanel.Show(choices, buffRules, b => picked = b);
            while (picked == null) yield return null;
            buffPanel.Hide();
            buffOpen = false;
            RefreshPause();

            if (runBuffs.Add(picked.effect)) buffApplier?.Apply(runBuffs); // áp tới hết tutorial, không lưu
            Flow.Notify(new TutorialSignal(TutorialSignalKind.BuffPicked));
        }

        // ---------- Tín hiệu gameplay ----------

        private void OnLaunched(bool fromGround) =>
            Flow.Notify(new TutorialSignal(TutorialSignalKind.Launched, -1, fromGround ? 1 : 0));

        private Vector2 Feet => body != null ? new Vector2(body.bounds.center.x, body.bounds.min.y) : (Vector2)life.transform.position;

        private void OnLanded()
        {
            var feet = Feet;
            var raised = false;
            foreach (var zone in TutorialZone.All)
            {
                if (zone == null || !zone.ContainsFeet(feet)) continue;
                if (zone.ZoneId > furthestZone) furthestZone = zone.ZoneId;
                Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed, zone.ZoneId));
                raised = true;
            }
            if (!raised) Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed));

            // Bục bất kỳ (kể cả không thuộc zone nào): đáp cao hơn đích của bước thì bước đó và các bước dưới tự qua.
            var height = Mathf.RoundToInt(feet.y - SurfaceBaseY);
            for (var id = TutorialChunkLibrary.ZoneLaunch; id <= TutorialChunkLibrary.ZoneHazard; id++)
                if (TutorialChunkLibrary.ZoneSurface(id) <= height && id > furthestZone && TutorialZone.Find(id) != null) furthestZone = id;
            Flow.Notify(new TutorialSignal(TutorialSignalKind.HeightReached, -1, height));
        }

        /// <summary>y thế giới của mặt sàn xuất phát (S = 0).</summary>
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

        /// <summary>Chạm Cổng đích: bước Portal ghi nhận rồi mới hiện màn chọn buff (1/3). Cổng chỉ báo một lần.</summary>
        private void OnPortal()
        {
            Flow.Notify(new TutorialSignal(TutorialSignalKind.PortalReached)); // bay thẳng tới cổng: các bước dưới tự qua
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
            diveDoneInStep = true; // đã dậm: tắt vòng chạm + slow-mo ở frame kế
            Flow.Notify(new TutorialSignal(TutorialSignalKind.DiveStarted));
        }

        private void OnWallBounced() => Flow.Notify(new TutorialSignal(TutorialSignalKind.WallBounced));

        private void OnDied(DeathCause cause)
        {
            var step = Flow.Current;
            pendingEnemyHint = cause == DeathCause.Enemy && step != null && step.id == TutorialStepId.Stomp
                               && !string.IsNullOrEmpty(step.hintKey);
            if (!Flow.IsRunning)
            {
                StartCoroutine(RespawnRoutine(null)); // vẫn không được kẹt ở trạng thái chết
                return;
            }
            Flow.Notify(new TutorialSignal(TutorialSignalKind.Died));
        }

        // ---------- Đặt lại (không bao giờ thua) ----------

        private void OnStepReset(TutorialStepSpec step) => StartCoroutine(RespawnRoutine(step));

        /// <summary>Điểm đặt lại theo thiết kế của bước (zone <see cref="TutorialStepSpec.respawnZoneId"/>, không có thì điểm xuất phát).</summary>
        private Vector3 StepRespawnPoint(TutorialStepSpec step)
        {
            var zone = step != null && step.respawnZoneId >= 0 ? TutorialZone.Find(step.respawnZoneId) : null;
            return zone != null ? zone.RespawnPoint : Stage.PlayerStart;
        }

        /// <summary>
        /// Điểm đặt lại: như <see cref="StepRespawnPoint"/> nhưng không bao giờ cao hơn bục xa nhất người chơi đã đáp
        /// (thẻ ghi chú cho phép người chơi leo chậm hơn bước, nên chết không được dịch chuyển họ lên trên).
        /// </summary>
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
            if (divePromptOn)
            {
                divePromptOn = false;
                if (overlay != null) overlay.SetTapPrompt(false);
                TimeScaleService.ClearSlowMo();
            }
            var fade = balance != null ? balance.tutorialRespawnFadeSeconds : 0.3f;
            if (fader != null) yield return fader.FadeOut(fade);

            var point = RespawnPointFor(step ?? Flow.Current);
            life.RespawnAt(point, balance != null ? balance.tutorialRespawnInvulnerableSeconds : 1f);
            respawn.ResetForStage(point);
            RespawnCount++;
            lastFeetY = Feet.y;

            if (fader != null) yield return fader.FadeIn(fade);
            respawning = false;
            launcher.InputEnabled = true;
            var current = Flow.Current;
            if (pendingEnemyHint && overlay != null && current != null && !string.IsNullOrEmpty(current.hintKey))
                overlay.ShowHintLine(current.hintKey, EnemyHintSeconds);
            pendingEnemyHint = false;
        }

        private const float EnemyHintSeconds = 3.5f;

        // ---------- Kết thúc ----------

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
            if (overlay != null && !finaleShown) overlay.HideAll(); // màn kết ở lại tới khi Hub nạp xong (không lộ ải phía sau)
            TimeScaleService.SetPaused(false);
            TimeScaleService.ClearSlowMo();
            EndHazardWarn();
            if (Mode == TutorialMode.Ftue)
            {
                if (SaveSystem.Instance != null) SaveSystem.Instance.SetFtueCompleted(true); // JSON + PlayerPrefs, trước khi load Hub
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
