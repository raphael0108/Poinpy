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
    public class RunDirector : MonoBehaviour
    {
        private const int MaxGenerateAttempts = 5;
        private const float ProgressStep = 0.05f;
        private const int BuffSeedSalt = 1000;
        private const float StompCoinRise = 0.8f;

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
        private BuffShopRules shopRules;
        private RunBuffApplier buffApplier;
        private readonly List<RoguelikeBuff> pickedBuffs = new List<RoguelikeBuff>();

        public RunState Run { get; private set; }
        public PlayerShield Shield { get; private set; }
        public BiomeConfig Biome { get; private set; }
        public StageBuildResult Stage { get; private set; }
        public StageFraming Framing { get; private set; }
        public bool Transitioning { get; private set; }
        public int BiomeCount => catalog != null ? catalog.Count : 1;

        public event Action RunWon;

        private void Awake()
        {
            balance = GameContext.Balance;
            var request = RunLauncher.TryConsume(out var pending) ? pending : new RunRequest(0, RunLauncher.NewSeed());
            var seed = debugSeed >= 0 ? debugSeed : request.Seed;
            buffRules = balance != null ? BuffRules.FromBalance(balance) : default;
            shopRules = balance != null ? BuffShopRules.FromBalance(balance) : new BuffShopRules(null, 0);
            var skin = ResolveSkin(request.SkinId);
            Run = new RunState(request.BiomeIndex, seed, balance != null ? balance.stagesPerRun : 4, buffRules, skin);
            if (DevShortcuts.Enabled && request.Dev.HasValue) Run.DevStartAt(request.Dev.Value.StageIndex, request.Dev.Value.Coins);
            if (launcher != null) PlayerSkinApplier.Apply(launcher.gameObject, GameContext.SkinCatalog, skin.SkinId);
            Shield = life != null ? life.GetComponent<PlayerShield>() ?? life.gameObject.AddComponent<PlayerShield>() : null;
            if (balance != null && launcher != null) buffApplier = new RunBuffApplier(launcher, balance, skin);
            Biome = catalog != null ? catalog.Get(Run.BiomeIndex) : null;
            Debug.Log($"[RunDirector] Run mới: biome {Run.BiomeIndex} ({(Biome != null ? Biome.biomeId : "?")}), seed {Run.Seed}.");
        }

        private SkinLoadout ResolveSkin(string requestedId)
        {
            if (balance == null) return SkinLoadout.None(requestedId);
            var id = requestedId;
            if (string.IsNullOrEmpty(id) && SaveSystem.Instance != null) id = SaveSystem.Instance.Data.equippedSkin;
            if (string.IsNullOrEmpty(id)) id = balance.defaultSkinId;
            return SkinLoadout.From(balance, id);
        }

        private void OnEnable()
        {
            GameEvents.PortalReached += OnPortalReached;
            GameEvents.EnemyKilled += OnEnemyKilled;
        }

        private void OnDisable()
        {
            GameEvents.PortalReached -= OnPortalReached;
            GameEvents.EnemyKilled -= OnEnemyKilled;
        }

        private void OnEnemyKilled(Vector3 position)
        {
            if (Transitioning || Run == null || Run.Finished) return;
            var drop = position + Vector3.up * StompCoinRise;
            for (var i = CoinRules.StompCoins(balance); i > 0; i--) GameEvents.RaiseCoinCollected(drop);
        }

        private void Start()
        {
            if (DevShortcuts.Enabled) DevSkipButton.Create(this);
            StartCoroutine(StageRoutine(first: true));
        }

        public bool DevSkipStage()
        {
            if (!DevShortcuts.Enabled || Transitioning || Run == null || Run.Finished || life == null || life.IsDead) return false;
            GameEvents.RaisePortalReached();
            return true;
        }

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
            session.BeginStage(Run.CompletedCoins, Run.CompletedScore);
            StartCoroutine(AfterPortalRoutine(hasNext));
        }

        private IEnumerator AfterPortalRoutine(bool hasNext)
        {
            var pull = FeelConfig.Current.portalPullSeconds;
            if (pull > 0f) yield return new WaitForSecondsRealtime(pull);
            if (hasNext) yield return AdvanceRoutine();
            else RunWon?.Invoke();
        }

        private IEnumerator AdvanceRoutine()
        {
            if (buffPanel != null) yield return ChooseBuff();
            yield return StageRoutine(first: false);
        }

        private IEnumerator ChooseBuff()
        {
            var rng = new SeededRandom(SeededRandom.SubSeed(Run.Seed, BuffSeedSalt + Run.StageIndex));
            var count = balance != null ? balance.buffChoicesPerStage : 3;
            var choices = BuffPool.Draw(buffPanel.Pool, Run.Buffs, BuffMode.Solo, count, rng);
            if (choices.Count == 0) yield break;

            var coins = Run.CompletedCoins;
            var prices = shopRules.Quote(choices, Run.Buffs, coins);
            RoguelikeBuff picked = null;
            var done = false;
            TimeScaleService.SetPaused(true);
            buffPanel.Show(choices, buffRules, prices, coins, buff => { picked = buff; done = true; }, () => done = true);
            while (!done) yield return null;
            buffPanel.Hide();
            TimeScaleService.SetPaused(false);

            if (picked == null) yield break;
            var price = prices[choices.IndexOf(picked)];
            if (!Run.Buffs.CanOffer(picked.effect) || !Run.TrySpend(price.Cost)) yield break;
            Run.Buffs.Add(picked.effect);
            session.BeginStage(Run.CompletedCoins, Run.CompletedScore);
            if (!pickedBuffs.Exists(b => b.effect == picked.effect)) pickedBuffs.Add(picked);
            RaiseBuffs();
        }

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
            life.EndPortalProtection();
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
            playTest = ChunkPlayTest.TryBuild(type, rules, Run.BiomeIndex, Run.CurrentStageSeed, out layout);
#endif
            for (var attempt = 0; !playTest && attempt < MaxGenerateAttempts; attempt++)
            {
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
            Shield?.ResetForStage(Run.Skin.ShieldsPerStage);
            buffApplier?.Apply(Run.Buffs);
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

        private float BossTopAbovePortal()
        {
            var prefab = Biome != null && Biome.boss != null ? Biome.boss.prefab : null;
            var controller = prefab != null ? prefab.GetComponent<BossController>() : null;
            if (controller == null) return StageFraming.TopAbovePortal;
            var aspect = cameraRig != null ? cameraRig.Aspect : Screen.height > 0 ? (float)Screen.width / Screen.height : 9f / 16f;
            var viewHeight = 2f * CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, aspect);
            return BossLayout.TopAbovePortal(viewHeight, balance.bossHudReserveRatio, controller.ScaledHeight(balance), balance.bossPortalClearance);
        }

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
                var margin = balance != null ? balance.cameraFallMargin : 0f;
                killZone.position = new Vector3(p.x, Framing.KillZoneY - margin, p.z);
            }
        }
    }
}
