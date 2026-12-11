using System;
using Poinpy.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Poinpy.Meta
{
    /// <summary>
    /// Dịch vụ thành tựu + chỉ số (singleton hợp lệ, sống trên GameObject Bootstrap).
    /// Nghe <see cref="GameEvents"/> CHỈ khi đang ở scene Game (Tutorial/Lesson không tính) và gom vào bản "chờ" (<see cref="Pending"/>):
    /// không ghi đĩa mỗi quả/quái. Ghi vào save khi: có thành tựu vừa đạt (một giao dịch, rồi phát <see cref="Unlocked"/> cho popup), cuối run
    /// (<see cref="RecordRunEnd"/> – bảng xếp hạng + run chơi/thắng), rời scene Game, tạm dừng app. Mọi thay đổi save khác (Gacha, Shop, mở biome)
    /// cũng được kiểm tra qua <see cref="SaveSystem.Changed"/>.
    /// </summary>
    public class AchievementService : MonoBehaviour
    {
        public static AchievementService Instance { get; private set; }

        /// <summary>Thành tựu vừa đạt (đã ghi save) – popup "Đạt thành tựu!" nghe.</summary>
        public static event Action<AchievementDef> Unlocked;

        private readonly PlayerStats pending = new PlayerStats();
        private SaveSystem save;
        private bool inRun;
        private float lastTarget;
        private bool busy;

        /// <summary>Bộ đếm run đang chơi chưa ghi vào save (test).</summary>
        public PlayerStats Pending => pending;

        public static AchievementService Create(GameObject host)
        {
            if (Instance != null) return Instance;
            return host.AddComponent<AchievementService>(); // Awake chạy ngay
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

        // ---------- Nguồn số liệu ----------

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

        private void OnHeight(float best, float target)
        {
            if (!inRun) return;
            lastTarget = target;
            if (best <= pending.bestHeight) return;
            pending.bestHeight = best;
            Evaluate();
        }

        /// <summary>Chạm Portal = đã leo trọn độ cao của ải (độ cao tiến độ bị kẹp ở mục tiêu, nên lấy mục tiêu).</summary>
        private void OnPortal()
        {
            if (!inRun || lastTarget <= pending.bestHeight) return;
            pending.bestHeight = lastTarget;
            Evaluate();
        }

        private void OnSceneChanged(Scene previous, Scene next)
        {
            var wasRun = inRun;
            inRun = IsRunScene(next);
            if (wasRun && !inRun) Flush();
            lastTarget = 0f;
        }

        private static bool IsRunScene(Scene scene) => scene.name == SceneLoader.GetSceneName(SceneId.Game);

        // ---------- Ghi save ----------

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

        /// <summary>Có thành tựu nào vừa đủ ngưỡng (kể cả phần chờ của run)? Có → ghi save một giao dịch và báo popup.</summary>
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

        /// <summary>Cuối run (thắng/thua/thoát): cộng bộ đếm của run + run chơi/thắng, ghi bảng xếp hạng, mở thành tựu. Gọi đúng một lần mỗi run.</summary>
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

        /// <summary>Ghi phần chờ vào save (rời scene Game, tạm dừng app).</summary>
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

        /// <summary>Nhận thưởng một thành tựu: một giao dịch save (cộng xu + ghi đã nhận). Trả số xu nhận (0 = không nhận được).</summary>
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
