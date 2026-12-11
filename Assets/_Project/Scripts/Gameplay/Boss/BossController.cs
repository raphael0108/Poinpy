using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Boss BẤT TỬ: kinematic, gắn cứng vào đỉnh khung camera ngay dưới hàng HUD (không làm mượt), rộng
    /// <c>bossWidthRatio</c> × bề ngang màn, đung đưa ngang trong lòng tường (cách tường ≥ <c>bossWallMargin</c>).
    /// Đáy boss luôn cao hơn đầu player ≥ <c>bossMinPlayerGap</c>: player leo nhanh hơn camera (Cinemachine có damping)
    /// thì camera + boss bị đẩy lên ngay trong cùng frame. Không có điểm yếu / máu: qua ải bằng cách né skill và leo tới Portal.
    /// Chạm thân = chết. Chu kỳ do <see cref="BossBrain"/>: Idle → Telegraph (vẽ cảnh báo) → Attack → Idle.
    /// Số liệu từ <see cref="BossBalance"/> + <see cref="GameBalance"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [DefaultExecutionOrder(500)] // sau CinemachineBrain (0): đọc/sửa vị trí camera cuối cùng của frame, trước khi render
    public partial class BossController : MonoBehaviour
    {
        private const float StripHeight = 1.2f;
        private const float StripLockProgress = 0.5f;
        private const float WaveRowGap = 2.6f;
        private const float MinionReapBelowCamera = 3f;

        private static readonly int IdleState = Animator.StringToHash("Idle");
        private static readonly int MoveState = Animator.StringToHash("Move");
        private static readonly int TelegraphState = Animator.StringToHash("Telegraph");
        private static readonly int AttackState = Animator.StringToHash("Attack");

        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D[] colliders;
        [Tooltip("Nửa kích thước thân (u) ở scale 1 – builder ghi từ collider; Collider2D.bounds chưa đáng tin ngay sau Instantiate.")]
        [SerializeField] private Vector2 bodyExtents = new Vector2(1.5f, 1.2f);

        private sealed class WaveRow
        {
            public SpriteRenderer Strip;
            public float Offset;
            public float LockedY;
            public bool Locked;
        }

        private readonly List<GameObject> minions = new List<GameObject>();
        private readonly List<GameObject> warnings = new List<GameObject>();
        private readonly List<WaveRow> rows = new List<WaveRow>();
        private readonly List<BossShockwave> waves = new List<BossShockwave>();

        private Rigidbody2D rb;
        private BossDefinition definition;
        private BossBalance data;
        private GameBalance balance;
        private PlayerLife life;
        private Collider2D playerCollider;
        private Camera cam;
        private bool initialized;
        private bool isMoving;
        private int waveDirection = 1;
        private float stageStartY;
        private float stageTargetHeight;
        private int currentState = -1;
        private Vector2 extents;
        private float width;
        private float playerHeadOffset;
        private float cameraFloorY = float.NegativeInfinity;

        public BossBrain Brain { get; private set; }
        public float Width => width;
        /// <summary>Đáy thân boss (world Y).</summary>
        public float BottomY => transform.position.y - extents.y;
        /// <summary>Nửa kích thước thân sau khi co theo <c>bossWidthRatio</c>.</summary>
        public Vector2 ScaledExtents => extents;
        public int Minions => minions.Count(m => m != null);
        /// <summary>0..1 tiến độ leo của player trong ải (độ cao / độ cao Portal) – điều khiển độ dày skill.</summary>
        public float Progress => life == null || stageTargetHeight <= 0f
            ? 0f
            : Mathf.Clamp01((life.transform.position.y - stageStartY) / stageTargetHeight);

        /// <summary>Chiều cao thân sau khi co theo <c>bossWidthRatio</c> – RunDirector tính khoảng trống phía trên Portal từ đây.</summary>
        public float ScaledHeight(GameBalance b) =>
            bodyExtents.y * 2f * BossLayout.Scale(bodyExtents.x * 2f, BossLayout.Width(b.levelWidth, b.bossWidthRatio));

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (colliders == null || colliders.Length == 0) colliders = GetComponentsInChildren<Collider2D>();
        }

        /// <summary>Gọi ngay sau Instantiate (cùng frame, trước Update đầu).</summary>
        public void Initialize(BossDefinition boss, BossBalance bossData, GameBalance gameBalance, PlayerLife player, Camera camera,
            float startY, float targetHeight)
        {
            definition = boss;
            data = bossData;
            balance = gameBalance;
            life = player;
            playerCollider = player != null ? player.GetComponent<Collider2D>() : null;
            cam = camera;
            stageStartY = startY;
            stageTargetHeight = targetHeight;
            Brain = new BossBrain(new BossTimings(bossData.skillCooldownSeconds, bossData.telegraphSeconds, bossData.attackSeconds), boss.skills);
            Brain.PhaseChanged += OnPhaseChanged;

            width = BossLayout.Width(balance.levelWidth, balance.bossWidthRatio);
            var scale = BossLayout.Scale(bodyExtents.x * 2f, width);
            transform.localScale = Vector3.one * scale;
            extents = bodyExtents * scale;

            // Đỉnh đầu so với pivot player; player vừa bị dịch chuyển (sang ải) nên đồng bộ physics trước khi đọc bounds.
            Physics2D.SyncTransforms();
            playerHeadOffset = playerCollider != null ? playerCollider.bounds.max.y - player.transform.position.y : 1f;

            initialized = true;
            cameraFloorY = float.NegativeInfinity;
            KeepAbovePlayer();
            ApplyPosition(TargetPosition());
            PlayLoop(IdleState);
        }

        private void OnEnable() => GameEvents.PlayerRespawned += OnPlayerRespawned;

        private void OnDisable()
        {
            GameEvents.PlayerRespawned -= OnPlayerRespawned;
            if (Brain != null) Brain.PhaseChanged -= OnPhaseChanged;
        }

        // ---------- Vòng đời ----------

        private void Update()
        {
            if (!initialized || life == null || life.IsDead) return;

            Brain.Tick(Time.deltaTime);
            UpdateWarnings();
            UpdateTint();
            if (Brain.Phase == BossPhase.Idle) PlayLoop(isMoving ? MoveState : IdleState);
            ReapMinions();
        }

        private void LateUpdate()
        {
            if (!initialized) return;
            KeepAbovePlayer();
            var target = TargetPosition();
            isMoving = Mathf.Abs(target.x - transform.position.x) > 0.001f;
            ApplyPosition(target);
        }

        private void OnPlayerRespawned()
        {
            if (!initialized) return;
            cameraFloorY = float.NegativeInfinity; // hồi sinh ở checkpoint thấp hơn: camera được hạ theo player
            Brain.ResetCycle();
            ClearAttacks();
            PlayLoop(IdleState);
        }

        // ---------- Vị trí ----------

        private Vector2 TargetPosition() => new Vector2(
            BossLayout.SwayX(cam.transform.position.x, balance.chunkWidthCells, width, balance.bossWallMargin,
                balance.bossSwayRange, balance.bossSwaySpeed, Time.time),
            BossLayout.AnchorY(cam.transform.position.y, cam.orthographicSize * 2f, balance.bossHudReserveRatio, extents.y * 2f));

        /// <summary>Đỉnh đầu player (world Y); lấy vị trí cao hơn giữa transform (nội suy) và rigidbody (vật lý).</summary>
        public float PlayerHeadY
        {
            get
            {
                var y = life.transform.position.y;
                var body = playerCollider != null ? playerCollider.attachedRigidbody : null;
                if (body != null && body.simulated) y = Mathf.Max(y, body.position.y);
                return y + playerHeadOffset;
            }
        }

        /// <summary>
        /// Camera (Cinemachine damping) có thể trễ sau player: nếu đáy boss sẽ thấp hơn đầu player + bossMinPlayerGap
        /// thì đẩy camera lên ngay frame này (boss neo theo camera nên lên cùng). Camera ở ải Boss không bao giờ hạ
        /// xuống dưới mức đã đẩy (trừ khi hồi sinh).
        /// </summary>
        private void KeepAbovePlayer()
        {
            if (cam == null || life == null) return;
            var p = cam.transform.position;
            var y = Mathf.Max(p.y, cameraFloorY);
            if (!life.IsDead)
                y = Mathf.Max(y, BossLayout.MinCameraYForGap(PlayerHeadY, balance.bossMinPlayerGap, cam.orthographicSize * 2f,
                    balance.bossHudReserveRatio, extents.y * 2f));
            // Khung quá thấp (cửa sổ ngang/thiết bị lạ) thì không đẩy camera quá nửa khung kẻo player rơi khỏi màn (chết Fall).
            y = Mathf.Max(p.y, Mathf.Min(y, life.transform.position.y + cam.orthographicSize * 0.5f));
            cameraFloorY = y;
            if (y > p.y) cam.transform.position = new Vector3(p.x, y, p.z);
        }

        private void ApplyPosition(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            rb.position = position;
        }

        // ---------- Pha ----------

        private void OnPhaseChanged(BossPhase phase, BossSkillKind skill)
        {
            switch (phase)
            {
                case BossPhase.Idle:
                    PlayLoop(isMoving ? MoveState : IdleState);
                    break;
                case BossPhase.Telegraph:
                    BeginTelegraph(skill);
                    PlayLoop(TelegraphState);
                    break;
                case BossPhase.Attack:
                    Attack(skill); // dùng hàng cảnh báo đã khoá để sinh sóng, rồi mới xoá
                    GameEvents.RaiseBossSkillFired(transform.position);
                    ClearWarnings();
                    PlayLoop(AttackState);
                    break;
            }
        }

        private void BeginTelegraph(BossSkillKind skill)
        {
            ClearWarnings();
            switch (skill)
            {
                case BossSkillKind.JumpSlamShockwave:
                    waveDirection = -waveDirection;
                    var count = BossLayout.Scale(data.shockwaveCount, Progress, balance.bossIntensityBonus, balance.bossMaxShockwaveRows);
                    foreach (var offset in RowOffsets(count))
                    {
                        var strip = BossWarning.CreateBlock("SlamWarning", transform.parent, new Color(1f, 0.2f, 0.15f, 0.3f), 18);
                        warnings.Add(strip.gameObject);
                        rows.Add(new WaveRow { Strip = strip, Offset = offset });
                    }
                    UpdateSlamStrips();
                    break;
                case BossSkillKind.SpawnMinions:
                    foreach (var spawn in MinionSpawnPoints())
                    {
                        var marker = BossWarning.CreateBlock("MinionWarning", transform.parent, new Color(1f, 0.85f, 0.2f, 0.5f), 18);
                        marker.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
                        marker.transform.position = spawn;
                        warnings.Add(marker.gameObject);
                    }
                    break;
                default:
                    if (IsStrikeSkill(skill)) BeginStrikeTelegraph(skill);
                    else Debug.LogWarning($"[BossController] Skill {skill} chưa hỗ trợ – bỏ qua.");
                    break;
            }
        }

        private void Attack(BossSkillKind skill)
        {
            switch (skill)
            {
                case BossSkillKind.JumpSlamShockwave:
                    SpawnShockwaves();
                    break;
                case BossSkillKind.SpawnMinions:
                    SpawnMinions();
                    break;
                default:
                    if (IsStrikeSkill(skill)) StrikeAttack(skill);
                    break;
            }
        }

        // ---------- JumpSlamShockwave: dậm tạo sóng quét ngang vùng đang chơi ----------

        private float PlayerBandY() => playerCollider != null ? playerCollider.bounds.center.y : life.transform.position.y;

        private float HalfView() => cam.orthographicSize * cam.aspect + 1f;

        /// <summary>Hàng sóng quanh độ cao player: 0, +gap, −gap, … (hàng chính trước).</summary>
        private static IEnumerable<float> RowOffsets(int count)
        {
            for (var i = 0; i < count; i++)
                yield return i == 0 ? 0f : (i % 2 == 1 ? 1 : -1) * WaveRowGap * ((i + 1) / 2);
        }

        private void UpdateSlamStrips()
        {
            if (rows.Count == 0) return;
            var halfView = HalfView();
            var centerX = cam.transform.position.x;
            foreach (var row in rows)
            {
                if (row.Strip == null) continue;
                if (!row.Locked)
                {
                    row.LockedY = PlayerBandY() + row.Offset;
                    if (Brain.PhaseProgress >= StripLockProgress) row.Locked = true;
                }
                row.Strip.transform.position = new Vector3(centerX, row.LockedY, 0f);
                row.Strip.transform.localScale = new Vector3(halfView * 2f, StripHeight, 1f);
                var c = row.Strip.color;
                c.a = row.Locked ? BossWarning.BlinkAlpha(Time.time, Brain.PhaseProgress, 0.45f, 0.8f)
                                 : BossWarning.BlinkAlpha(Time.time, Brain.PhaseProgress, 0.2f, 0.4f);
                row.Strip.color = c;
            }
        }

        private void SpawnShockwaves()
        {
            waves.RemoveAll(w => w == null);
            var halfView = HalfView();
            var centerX = cam.transform.position.x;
            foreach (var row in rows)
                waves.Add(BossShockwave.Spawn(transform.parent, centerX - waveDirection * halfView, centerX + waveDirection * halfView,
                    row.LockedY, StripHeight, data.shockwaveSpeed, life, new Color(1f, 0.45f, 0.2f, 0.95f)));
        }

        // ---------- SpawnMinions ----------

        /// <summary>Slime con rơi từ đáy boss, rải đều dưới thân (số lượng tăng nhẹ theo tiến độ, trần <c>bossMaxMinions</c> cùng lúc).</summary>
        private IEnumerable<Vector3> MinionSpawnPoints()
        {
            var cap = Mathf.Max(0, balance.bossMaxMinions);
            var wanted = BossLayout.Scale(data.minionCount, Progress, balance.bossIntensityBonus, cap);
            var count = Mathf.Max(0, Mathf.Min(wanted, cap - Minions));
            var y = transform.position.y - extents.y - 0.4f;
            var spread = width * 0.6f;
            for (var i = 0; i < count; i++)
            {
                var t = count == 1 ? 0f : (float)i / (count - 1) - 0.5f;
                yield return new Vector3(transform.position.x + t * spread, y, 0f);
            }
        }

        private void SpawnMinions()
        {
            if (definition.minionPrefab == null) return;
            foreach (var point in MinionSpawnPoints().ToList())
            {
                var minion = Instantiate(definition.minionPrefab, point, Quaternion.identity, transform.parent);
                foreach (var mc in minion.GetComponentsInChildren<Collider2D>())
                    foreach (var bc in colliders)
                        if (bc != null) Physics2D.IgnoreCollision(mc, bc);
                minions.Add(minion);
            }
        }

        private void ReapMinions()
        {
            var bottom = cam.transform.position.y - cam.orthographicSize - MinionReapBelowCamera;
            for (var i = minions.Count - 1; i >= 0; i--)
            {
                var m = minions[i];
                if (m == null) { minions.RemoveAt(i); continue; }
                if (m.transform.position.y >= bottom) continue;
                Destroy(m);
                minions.RemoveAt(i);
            }
        }

        // ---------- Cảnh báo / dọn ----------

        private void UpdateWarnings()
        {
            if (Brain.Phase != BossPhase.Telegraph) return;
            UpdateSlamStrips();
            UpdateStrikeWarnings();
            foreach (var w in warnings)
            {
                if (w == null || w.name == "SlamWarning" || w.name == "StrikeWarning") continue;
                var sr = w.GetComponent<SpriteRenderer>();
                var c = sr.color;
                c.a = BossWarning.BlinkAlpha(Time.time, Brain.PhaseProgress, 0.3f, 0.9f);
                sr.color = c;
            }
        }

        private void ClearWarnings()
        {
            foreach (var w in warnings) if (w != null) Destroy(w);
            warnings.Clear();
            rows.Clear();
            strikeWarnings.Clear();
        }

        private void ClearAttacks()
        {
            ClearWarnings();
            foreach (var w in waves) if (w != null) Destroy(w.gameObject);
            waves.Clear();
            ClearStrikes();
            foreach (var m in minions) if (m != null) Destroy(m);
            minions.Clear();
        }

        // ---------- Hiển thị ----------

        private void UpdateTint()
        {
            if (spriteRenderer == null) return;
            var color = Color.white;
            if (Brain.Phase == BossPhase.Telegraph)
                color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.4f), BossWarning.BlinkAlpha(Time.time, Brain.PhaseProgress, 0f, 0.8f));
            spriteRenderer.color = color;
        }

        private void PlayLoop(int state)
        {
            if (animator == null || state == currentState) return;
            currentState = state;
            animator.Play(state, 0, 0f);
        }
    }
}
