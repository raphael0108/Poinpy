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
    /// Điều khiển một run trong scene Game: nhận <see cref="RunRequest"/> từ <see cref="RunLauncher"/>
    /// (mở thẳng scene Game → Khu Vườn, seed ngẫu nhiên), dựng lần lượt <c>stagesPerRun</c> ải, chuyển ải qua Portal có fade.
    /// Mỗi ải: sinh layout theo seed con → kiểm tra → dựng → đặt lại player/lượt/checkpoint/combo → camera bounds + KillZone.
    /// Sau ải 1–3 hiện màn chọn buff (<see cref="BuffChoicePanel"/>), buff áp bởi <see cref="RunBuffApplier"/>. Rơi vực theo camera: <see cref="FallDeathLine"/>.
    /// </summary>
    public class RunDirector : MonoBehaviour
    {
        private const int MaxGenerateAttempts = 5;
        private const float ProgressStep = 0.05f;
        /// <summary>Tách chuỗi seed rút buff khỏi seed sinh ải (SubSeed(seed, 0..N)).</summary>
        private const int BuffSeedSalt = 1000;

        [SerializeField] private StageBuilder builder;
        [SerializeField] private ChunkPool chunkPool;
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
        [Tooltip("≥ 0: dùng seed này cho mọi run (tái lập lỗi). < 0: seed từ Hub / ngẫu nhiên.")]
        [SerializeField] private int debugSeed = -1;

        private GameBalance balance;
        private float bestHeight;
        private float lastRaisedHeight;
        private BuffRules buffRules;
        private RunBuffApplier buffApplier;
        /// <summary>Buff đã chọn theo thứ tự chọn, mỗi loại hiệu ứng một phần tử (cộng dồn hiện bằng số).</summary>
        private readonly List<RoguelikeBuff> pickedBuffs = new List<RoguelikeBuff>();

        public RunState Run { get; private set; }
        /// <summary>Khiên của player (skin Legendary); luôn có sau Awake, 0 khiên với skin khác.</summary>
        public PlayerShield Shield { get; private set; }
        public BiomeConfig Biome { get; private set; }
        public StageBuildResult Stage { get; private set; }
        public StageFraming Framing { get; private set; }
        /// <summary>Đang fade/dựng ải: không Pause, không chết.</summary>
        public bool Transitioning { get; private set; }
        public int BiomeCount => catalog != null ? catalog.Count : 1;

        /// <summary>Qua Portal ải cuối (<see cref="RunState.Won"/> = true). <see cref="GameFlowController"/> chốt thưởng.</summary>
        public event Action RunWon;

        private void Awake()
        {
            balance = GameContext.Balance;
            var request = RunLauncher.TryConsume(out var pending) ? pending : new RunRequest(0, RunLauncher.NewSeed());
            var seed = debugSeed >= 0 ? debugSeed : request.Seed;
            buffRules = balance != null ? BuffRules.FromBalance(balance) : default;
            var skin = ResolveSkin(request.SkinId);
            Run = new RunState(request.BiomeIndex, seed, balance != null ? balance.stagesPerRun : 4, buffRules, skin);
            if (launcher != null) PlayerSkinApplier.Apply(launcher.gameObject, GameContext.SkinCatalog, skin.SkinId);
            Shield = life != null ? life.GetComponent<PlayerShield>() ?? life.gameObject.AddComponent<PlayerShield>() : null;
            if (balance != null && launcher != null) buffApplier = new RunBuffApplier(launcher, balance, skin);
            Biome = catalog != null ? catalog.Get(Run.BiomeIndex) : null;
            Debug.Log($"[RunDirector] Run mới: biome {Run.BiomeIndex} ({(Biome != null ? Biome.biomeId : "?")}), seed {Run.Seed}.");
        }

        /// <summary>Skin của run: chụp từ Hub; mở thẳng scene Game thì đọc save, không có save → skin mặc định.</summary>
        private SkinLoadout ResolveSkin(string requestedId)
        {
            if (balance == null) return SkinLoadout.None(requestedId);
            var id = requestedId;
            if (string.IsNullOrEmpty(id) && SaveSystem.Instance != null) id = SaveSystem.Instance.Data.equippedSkin;
            if (string.IsNullOrEmpty(id)) id = balance.defaultSkinId;
            return SkinLoadout.From(balance, id);
        }

        private void OnEnable() => GameEvents.PortalReached += OnPortalReached;

        private void OnDisable() => GameEvents.PortalReached -= OnPortalReached;

        private void Start() => StartCoroutine(StageRoutine(first: true));

        private void Update()
        {
            if (Transitioning || Stage == null || life == null || life.IsDead) return;
            var height = life.transform.position.y - Stage.PlayerStart.y;
            if (height <= bestHeight) return;
            bestHeight = Mathf.Min(height, Framing.TargetHeight);
            if (bestHeight - lastRaisedHeight < ProgressStep && bestHeight < Framing.TargetHeight) return;
            lastRaisedHeight = bestHeight;
            GameEvents.RaiseHeightProgressChanged(bestHeight, Framing.TargetHeight);
        }

        private float FadeSeconds => balance != null ? balance.stageFadeSeconds : 0.35f;

        private void OnPortalReached()
        {
            if (Transitioning || Run == null || Run.Finished || life.IsDead) return;
            Transitioning = true;
            launcher.InputEnabled = false;
            life.Freeze();
            TimeScaleService.ClearSlowMo();

            var hasNext = Run.CompleteStage(session.Coins, session.Score.Total);
            // Điểm/coin ải vừa qua đã cộng vào RunState: session chuyển sang "tổng run" ngay để không tính hai lần.
            session.BeginStage(Run.CompletedCoins, Run.CompletedScore);
            StartCoroutine(AfterPortalRoutine(hasNext));
        }

        /// <summary>Chờ hiệu ứng Portal hút player (FeelDirector, thời gian thật) rồi mới chọn buff / chốt thắng run.</summary>
        private IEnumerator AfterPortalRoutine(bool hasNext)
        {
            var pull = FeelConfig.Current.portalPullSeconds;
            if (pull > 0f) yield return new WaitForSecondsRealtime(pull);
            if (hasNext) yield return AdvanceRoutine();
            else RunWon?.Invoke();
        }

        /// <summary>Sau ải 1–3: chọn buff (game đứng yên), xong mới fade sang ải kế.</summary>
        private IEnumerator AdvanceRoutine()
        {
            // CompleteStage chỉ trả true khi ải vừa qua không phải ải cuối → luôn có buff ở đây.
            if (buffPanel != null) yield return ChooseBuff();
            yield return StageRoutine(first: false);
        }

        private IEnumerator ChooseBuff()
        {
            var rng = new SeededRandom(SeededRandom.SubSeed(Run.Seed, BuffSeedSalt + Run.StageIndex));
            var count = balance != null ? balance.buffChoicesPerStage : 3;
            var choices = BuffPool.Draw(buffPanel.Pool, Run.Buffs, BuffMode.Solo, count, rng);
            if (choices.Count == 0) yield break;

            RoguelikeBuff picked = null;
            TimeScaleService.SetPaused(true);
            buffPanel.Show(choices, buffRules, buff => picked = buff);
            while (picked == null) yield return null;
            buffPanel.Hide();
            TimeScaleService.SetPaused(false);

            if (!Run.Buffs.Add(picked.effect)) yield break;
            if (!pickedBuffs.Exists(b => b.effect == picked.effect)) pickedBuffs.Add(picked);
            RaiseBuffs();
        }

        /// <summary>Dùng 1 mạng dự phòng nếu có; HUD cập nhật icon.</summary>
        public bool TryUseExtraLife()
        {
            if (Run == null || !Run.Buffs.TryConsumeExtraLife()) return false;
            RaiseBuffs();
            return true;
        }

        private void RaiseBuffs()
        {
            var chips = new List<BuffChip>(pickedBuffs.Count);
            foreach (var buff in pickedBuffs)
            {
                var life = buff.effect == BuffEffect.ExtraLife;
                var count = life ? Run.Buffs.ExtraLivesRemaining : Run.Buffs.Count(buff.effect);
                chips.Add(new BuffChip(buff.icon, life ? Mathf.Max(count, 1) : count, life && count == 0));
            }
            GameEvents.RaiseBuffsChanged(chips);
        }

        private IEnumerator StageRoutine(bool first)
        {
            Transitioning = true;
            launcher.InputEnabled = false;
            if (fader != null)
            {
                if (first) fader.SetBlack(true);
                else yield return fader.FadeOut(FadeSeconds);
            }

            if (!BuildCurrentStage())
            {
                Debug.LogError("[RunDirector] Không dựng được ải – giữ màn đen. Kiểm tra ChunkPool / BiomeCatalog.", this);
                yield break;
            }

            if (fader != null) yield return fader.FadeIn(FadeSeconds);
            life.EndPortalProtection(); // ải mới đã hiện xong: hết bảo vệ Cổng (bật từ lúc chạm Cổng, xem PlayerLife.Freeze)
            launcher.InputEnabled = true;
            Transitioning = false;
            GameEvents.RaiseStageRevealed();
        }

        private bool BuildCurrentStage()
        {
            if (builder == null || chunkPool == null || Biome == null || balance == null) return false;

            var type = Run.CurrentStageType;
            var rules = GenerationRules.FromBalance(balance, type);
            rules.EnemyBehaviors = Biome.EnemyBehaviors();
            StageLayout layout = null;
            var playTest = false;
#if UNITY_EDITOR
            playTest = ChunkPlayTest.TryBuild(type, rules, Run.BiomeIndex, Run.CurrentStageSeed, out layout); // Poinpy/Chunk/Play Test
#endif
            for (var attempt = 0; !playTest && attempt < MaxGenerateAttempts; attempt++)
            {
                // Lần đầu dùng đúng seed ải (tái lập được); thất bại thì thử seed con khác.
                var seed = attempt == 0 ? Run.CurrentStageSeed : SeededRandom.SubSeed(Run.CurrentStageSeed, attempt);
                layout = StageGenerator.Generate(chunkPool.chunks, type, Run.BiomeIndex, rules, seed);
                if (layout.Errors.Count == 0) break;
                Debug.LogWarning($"[RunDirector] Sinh ải {type} thất bại (lần {attempt + 1}): {string.Join("; ", layout.Errors)}");
            }
            if (layout == null || layout.Errors.Count > 0) return false;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!playTest)
            foreach (var error in StageLayoutValidator.Validate(layout, rules))
                Debug.LogError($"[RunDirector] Ải {type} seed {layout.Seed}: {error}", this);
#endif

            Stage = builder.Build(layout, Biome);
            Framing = StageFraming.For(Stage, type == StageType.Boss ? BossTopAbovePortal() : StageFraming.TopAbovePortal);

            life.ResetForStage(Stage.PlayerStart);
            Shield?.ResetForStage(Run.Skin.ShieldsPerStage); // hồi khiên khi sang ải; hồi sinh trong cùng ải không đi qua đây
            buffApplier?.Apply(Run.Buffs); // trước ResetForStage để hồi đầy theo số lượt tối đa mới
            launcher.ResetForStage();
            respawn.ResetForStage(Stage.PlayerStart);
            session.BeginStage(Run.CompletedCoins, Run.CompletedScore);
            ApplyFraming();
            if (cameraRig != null)
            {
                cameraRig.SetPlayerScreenY(type == StageType.Boss ? balance.bossPlayerScreenY : (float?)null);
                cameraRig.Warp();
            }
            if (type == StageType.Boss) SpawnBoss();

            bestHeight = 0f;
            lastRaisedHeight = 0f;
            GameEvents.RaiseStageStarted(Run.StageIndex, Run.StageCount, type, Run.BiomeIndex);
            GameEvents.RaiseStageHeightsConfigured(Framing.TargetHeight, CheckpointHeights());
            GameEvents.RaiseHeightProgressChanged(0f, Framing.TargetHeight);
            return true;
        }

        /// <summary>
        /// Khoảng từ Portal tới mép trên camera ở ải Boss: HUD + thân boss (đã co theo bossWidthRatio) + khoảng trống Portal–đáy boss,
        /// để boss treo trên Portal mà không che. Không có prefab boss → khoảng mặc định.
        /// </summary>
        private float BossTopAbovePortal()
        {
            var prefab = Biome != null && Biome.boss != null ? Biome.boss.prefab : null;
            var controller = prefab != null ? prefab.GetComponent<BossController>() : null;
            if (controller == null) return StageFraming.TopAbovePortal;
            var aspect = cameraRig != null ? cameraRig.Aspect : Screen.height > 0 ? (float)Screen.width / Screen.height : 9f / 16f;
            var viewHeight = 2f * CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, aspect);
            return BossLayout.TopAbovePortal(viewHeight, balance.bossHudReserveRatio, controller.ScaledHeight(balance), balance.bossPortalClearance);
        }

        /// <summary>Ải Boss: dựng boss dưới StageRoot (bị huỷ cùng ải). Boss chưa có prefab → ải chạy như Hybrid.</summary>
        private void SpawnBoss()
        {
            var definition = Biome.boss;
            var data = definition != null ? balance.GetBoss(definition.bossId) : null;
            if (definition == null || definition.prefab == null || data == null)
            {
                Debug.LogWarning($"[RunDirector] Boss '{(definition != null ? definition.bossId : "?")}' chưa có prefab/số liệu – ải Boss chạy như Hybrid.");
                return;
            }
            var cam = Camera.main;
            var boss = Instantiate(definition.prefab, Stage.PlayerStart, Quaternion.identity, builder.Root).GetComponent<BossController>();
            if (boss == null)
            {
                Debug.LogError($"[RunDirector] Prefab boss '{definition.bossId}' thiếu BossController.", this);
                return;
            }
            boss.Initialize(definition, data, balance, life, cam, Stage.PlayerStart.y, Framing.TargetHeight);
        }

        private float[] CheckpointHeights()
        {
            var heights = new float[Stage.Checkpoints.Count];
            for (var i = 0; i < heights.Length; i++) heights[i] = Stage.Checkpoints[i].y - Stage.PlayerStart.y;
            return heights;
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
                // KillZone chỉ còn là lưới an toàn dưới sàn xuất phát, thấp hơn đường rơi vực của camera một lề.
                var margin = balance != null ? balance.cameraFallMargin : 0f;
                killZone.position = new Vector3(p.x, Framing.KillZoneY - margin, p.z);
            }
        }
    }
}
