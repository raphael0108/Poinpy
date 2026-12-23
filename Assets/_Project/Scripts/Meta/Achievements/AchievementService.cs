using System;
using Poinpy.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Poinpy.Meta
{
    public class AchievementService : MonoBehaviour
    {
        public static AchievementService Instance { get; private set; }

        public static event Action<AchievementDef> Unlocked;

        private readonly PlayerStats pending = new PlayerStats();
        private SaveSystem save;
        private bool inRun;
        private bool busy;

        // Độ cao cộng dồn của run – để riêng, vì pending bị xoá mỗi lần mở thành tựu hoặc Flush giữa run.
        private float runHeightBanked;
        private float stageHeightBest;
        private float stageTarget;
        private bool stageBanked;

        public PlayerStats Pending => pending;

        /// <summary>Tổng độ cao các ải đã qua trong run + độ cao cao nhất đang đạt ở ải hiện tại.</summary>
        public float RunHeight => runHeightBanked + (stageBanked ? 0f : stageHeightBest);

        internal bool InRun { get => inRun; set => inRun = value; }

        public static AchievementService Create(GameObject host)
        {
            if (Instance != null) return Instance;
            return host.AddComponent<AchievementService>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            GameEvents.FruitCollected += OnFruit;
            GameEvents.CoinCollected += OnCoin;
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.ComboChanged += OnCombo;
            GameEvents.HeightProgressChanged += OnHeight;
            GameEvents.PortalReached += OnPortal;
            GameEvents.StageStarted += OnStageStarted;
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        private void OnDisable()
        {
            GameEvents.FruitCollected -= OnFruit;
            GameEvents.CoinCollected -= OnCoin;
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.ComboChanged -= OnCombo;
            GameEvents.HeightProgressChanged -= OnHeight;
            GameEvents.PortalReached -= OnPortal;
            GameEvents.StageStarted -= OnStageStarted;
            SceneManager.activeSceneChanged -= OnSceneChanged;
        }

        private void Start()
        {
            inRun = IsRunScene(SceneManager.GetActiveScene());
            Evaluate();
        }

        private void OnDestroy()
        {
            if (save != null) save.Changed -= Evaluate;
            if (Instance == this) Instance = null;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Flush();
        }

        private void OnFruit(FruitType type, Vector3 position)
        {
            if (!inRun) return;
            pending.fruits++;
            Evaluate();
        }

        private void OnCoin(Vector3 position)
        {
            if (inRun) pending.coinsPicked++;
        }

        private void OnEnemyKilled(Vector3 position)
        {
            if (!inRun) return;
            pending.stomps++;
            Evaluate();
        }

        private void OnCombo(int count, float multiplier)
        {
            if (!inRun || count <= pending.bestCombo) return;
            pending.bestCombo = count;
            Evaluate();
        }

        internal void OnStageStarted(int index, int total, StageType type, int biome)
        {
            if (!inRun) return;
            if (index == 0) runHeightBanked = 0f;
            stageHeightBest = 0f;
            stageTarget = 0f;
            stageBanked = false;
        }

        internal void OnHeight(float best, float target)
        {
            if (!inRun) return;
            stageTarget = target;
            if (stageBanked || best <= stageHeightBest) return;
            stageHeightBest = best;
            ReportRunHeight();
        }

        internal void OnPortal()
        {
            if (!inRun || stageBanked) return;
            stageBanked = true;
            runHeightBanked += Math.Max(stageTarget, stageHeightBest);
            stageHeightBest = 0f;
            ReportRunHeight();
        }

        private void ReportRunHeight()
        {
            var height = RunHeight;
            if (height <= pending.bestHeight) return;
            pending.bestHeight = height;
            Evaluate();
        }

        internal void ResetRunHeight()
        {
            runHeightBanked = 0f;
            stageHeightBest = 0f;
            stageTarget = 0f;
            stageBanked = false;
        }

        private void OnSceneChanged(Scene previous, Scene next)
        {
            var wasRun = inRun;
            inRun = IsRunScene(next);
            if (wasRun && !inRun) Flush();
            ResetRunHeight();
        }

        private static bool IsRunScene(Scene scene) => scene.name == SceneLoader.GetSceneName(SceneId.Game);

        private SaveSystem Save
        {
            get
            {
                var current = SaveSystem.Instance;
                if (current == save) return save;
                if (save != null) save.Changed -= Evaluate;
                save = current;
                if (save != null) save.Changed += Evaluate;
                return save;
            }
        }

        private static bool IsLegendary(string skinId)
        {
            var balance = Bootstrap.Balance;
            return balance != null && balance.TryGetSkinRarity(skinId, out var rarity) && rarity == Rarity.Legendary;
        }

        public void Evaluate()
        {
            if (busy || Save == null) return;
            var table = AchievementTable.Current;
            if (AchievementTracker.Reached(save.Data, pending, table, IsLegendary).Count == 0) return;

            busy = true;
            try
            {
                System.Collections.Generic.List<AchievementDef> unlocked = null;
                var ok = save.Transact(d =>
                {
                    d.stats.Add(pending);
                    unlocked = AchievementTracker.Unlock(d, null, table, IsLegendary);
                    return true;
                });
                if (!ok) return;
                pending.Clear();
                foreach (var def in unlocked) Unlocked?.Invoke(def);
            }
            finally
            {
                busy = false;
            }
        }

        public RunRecordResult RecordRunEnd(RunSummary run)
        {
            if (Save == null) return new RunRecordResult();
            RunRecordResult result = null;
            busy = true;
            try
            {
                var ok = save.Transact(d =>
                {
                    result = RunRecorder.Apply(d, pending, run, DateTime.UtcNow.Ticks, AchievementTable.Current, IsLegendary);
                    return true;
                });
                if (!ok) return new RunRecordResult();
                pending.Clear();
            }
            finally
            {
                busy = false;
            }
            foreach (var def in result.Unlocked) Unlocked?.Invoke(def);
            return result;
        }

        public void Flush()
        {
            if (Save == null || pending.IsEmpty) return;
            busy = true;
            try
            {
                if (save.Transact(d => { d.stats.Add(pending); return true; })) pending.Clear();
            }
            finally
            {
                busy = false;
            }
        }

        public static int Claim(string achievementId)
        {
            var system = SaveSystem.Instance;
            if (system == null) return 0;
            var reward = 0;
            system.Transact(d => AchievementTracker.TryClaim(d, AchievementTable.Current, achievementId, out reward));
            return reward;
        }
    }
}
