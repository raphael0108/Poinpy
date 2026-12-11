using Poinpy.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Core
{
    /// <summary>
    /// Nghe <see cref="GameEvents"/> (+ <see cref="UiButtonFeedback.Clicked"/>) rồi gọi <see cref="AudioManager"/> – code gameplay không tự gọi âm thanh.
    /// Nhạc: SceneLoaded → nhạc scene; StageStarted → Boss/Gameplay (cùng bản = không phát lại); RunEnded → jingle thắng/thua.
    /// Cùng GameObject với <see cref="AudioManager"/> (Boot, DontDestroyOnLoad).
    /// </summary>
    [RequireComponent(typeof(AudioManager))]
    public class AudioEventBridge : MonoBehaviour
    {
        private AudioManager audioManager;
        private int comboCount = 1;
        private float comboMultiplier = 1f;

        private void Awake() => audioManager = GetComponent<AudioManager>();

        private void OnEnable()
        {
            GameEvents.SceneLoaded += OnSceneLoaded;
            GameEvents.StageStarted += OnStageStarted;
            GameEvents.RunEnded += OnRunEnded;
            GameEvents.PlayerLaunched += OnLaunched;
            GameEvents.PlayerLanded += OnLanded;
            GameEvents.PlayerDied += OnDied;
            GameEvents.PlayerRespawned += OnRespawned;
            GameEvents.AimStarted += OnAimStarted;
            GameEvents.DiveStarted += OnDiveStarted;
            GameEvents.WallBounced += OnWallBounced;
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.FruitCollected += OnFruit;
            GameEvents.CoinCollected += OnCoin;
            GameEvents.ComboChanged += OnCombo;
            GameEvents.ShieldBroken += OnShieldBroken;
            GameEvents.CheckpointActivated += OnCheckpoint;
            GameEvents.PortalReached += OnPortal;
            GameEvents.StageTimerChanged += OnTimer;
            UiButtonFeedback.Clicked += OnUiClicked;
        }

        private void OnDisable()
        {
            GameEvents.SceneLoaded -= OnSceneLoaded;
            GameEvents.StageStarted -= OnStageStarted;
            GameEvents.RunEnded -= OnRunEnded;
            GameEvents.PlayerLaunched -= OnLaunched;
            GameEvents.PlayerLanded -= OnLanded;
            GameEvents.PlayerDied -= OnDied;
            GameEvents.PlayerRespawned -= OnRespawned;
            GameEvents.AimStarted -= OnAimStarted;
            GameEvents.DiveStarted -= OnDiveStarted;
            GameEvents.WallBounced -= OnWallBounced;
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.FruitCollected -= OnFruit;
            GameEvents.CoinCollected -= OnCoin;
            GameEvents.ComboChanged -= OnCombo;
            GameEvents.ShieldBroken -= OnShieldBroken;
            GameEvents.CheckpointActivated -= OnCheckpoint;
            GameEvents.PortalReached -= OnPortal;
            GameEvents.StageTimerChanged -= OnTimer;
            UiButtonFeedback.Clicked -= OnUiClicked;
        }

        // ---------- Nhạc ----------

        private void OnSceneLoaded(SceneId scene)
        {
            comboCount = 1;
            comboMultiplier = 1f;
            var music = MusicRules.ForScene(scene);
            if (music != MusicId.None) audioManager.PlayMusic(music);
        }

        private void OnStageStarted(int index, int total, StageType type, int biome) =>
            audioManager.PlayMusic(MusicRules.ForStage(type));

        private void OnRunEnded(bool won) => audioManager.PlayMusic(won ? MusicId.WinJingle : MusicId.LoseJingle);

        // ---------- SFX gameplay ----------

        private void OnLaunched(bool fromGround) => audioManager.PlaySfx(fromGround ? SfxId.Launch : SfxId.LaunchAir);

        private void OnLanded() => audioManager.PlaySfx(SfxId.Land);

        private void OnDied(DeathCause cause) => audioManager.PlaySfx(SfxCatalog.ForDeath(cause));

        private void OnRespawned() => audioManager.PlaySfx(SfxId.Revive);

        private void OnAimStarted() => audioManager.PlaySfx(SfxId.AimStart);

        private void OnDiveStarted() => audioManager.PlaySfx(SfxId.DiveStart);

        private void OnWallBounced() => audioManager.PlaySfx(SfxId.WallBounce);

        private void OnEnemyKilled(Vector3 position) => audioManager.PlaySfx(SfxId.Stomp);

        private void OnFruit(FruitType type, Vector3 position)
        {
            var feel = FeelConfig.Current;
            audioManager.PlaySfx(SfxId.FruitCollect, ComboPitch.Multiplier(comboCount, feel.comboPitchSemitones, feel.comboPitchMax));
        }

        private void OnCoin(Vector3 position) => audioManager.PlaySfx(SfxId.CoinPickup);

        private void OnCombo(int count, float multiplier)
        {
            if (multiplier > comboMultiplier && multiplier > 1f) audioManager.PlaySfx(SfxId.ComboUp);
            comboCount = Mathf.Max(1, count);
            comboMultiplier = multiplier;
        }

        private void OnShieldBroken(Vector3 position) => audioManager.PlaySfx(SfxId.ShieldBreak);

        private void OnCheckpoint(Vector3 position) => audioManager.PlaySfx(SfxId.Checkpoint);

        private void OnPortal() => audioManager.PlaySfx(SfxId.Portal);

        /// <summary>Mỗi giây trong 10s cuối (sự kiện chỉ bắn khi số giây đổi): tích tắc; ≤ ngưỡng khẩn cấp dùng tiếng cao/gắt hơn.</summary>
        private void OnTimer(float remainingSeconds, bool warning)
        {
            if (!warning || remainingSeconds <= 0f) return;
            var urgent = TimerWarningRules.IsUrgent(remainingSeconds, FeelConfig.Current.timerUrgentSeconds);
            audioManager.PlaySfx(urgent ? SfxId.TimerTickUrgent : SfxId.TimerTick);
        }

        // ---------- UI ----------

        private void OnUiClicked(Button button) => audioManager.PlaySfx(SfxId.UiClick);
    }
}
