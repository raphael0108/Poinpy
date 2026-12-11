using System;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>Event toàn cục giữa các hệ thống. Thêm event mới ở đây thay vì gọi chéo singleton.</summary>
    public static class GameEvents
    {
        public static event Action<SceneId> SceneLoadStarted;
        public static event Action<SceneId> SceneLoaded;

        // Gameplay – player
        /// <summary>Tham số: phóng từ mặt đất?</summary>
        public static event Action<bool> PlayerLaunched;
        public static event Action PlayerLanded;
        /// <summary>Bắt đầu kéo ngắm (hiện đường ngắm + slow-mo).</summary>
        public static event Action AimStarted;
        /// <summary>Bắt đầu dậm xuống.</summary>
        public static event Action DiveStarted;
        /// <summary>Player chạm đất: vị trí chân, tốc độ rơi ngay trước va chạm (units/s), vừa dậm xuống?</summary>
        public static event Action<Vector3, float, bool> PlayerImpact;
        /// <summary>Boss tung chiêu (bắt đầu pha Attack): vị trí boss.</summary>
        public static event Action<Vector3> BossSkillFired;
        /// <summary>Player nảy khỏi tường.</summary>
        public static event Action WallBounced;
        /// <summary>Run kết thúc: true = thắng (qua Portal ải cuối), false = thua (hết hồi sinh).</summary>
        public static event Action<bool> RunEnded;
        public static event Action<DeathCause> PlayerDied;
        public static event Action PlayerRespawned;
        /// <summary>Khiên vừa chặn một đòn chết người; tham số: vị trí player.</summary>
        public static event Action<Vector3> ShieldBroken;
        /// <summary>Số khiên còn lại, tối đa (đầu ải, sau khi vỡ).</summary>
        public static event Action<int, int> ShieldsChanged;

        // Gameplay – thu thập / chiến đấu (vị trí thế giới dùng cho thông báo nổi)
        public static event Action<FruitType, Vector3> FruitCollected;
        public static event Action<Vector3> CoinCollected;
        public static event Action<Vector3> EnemyKilled;
        public static event Action<Vector3> CheckpointActivated;

        // Ải – HUD nghe các event này
        public static event Action<int> ScoreChanged;
        /// <summary>Số lần phóng combo, hệ số hiện tại.</summary>
        public static event Action<int, float> ComboChanged;
        public static event Action<int> StageCoinsChanged;
        /// <summary>Lượt phóng còn lại, tối đa.</summary>
        public static event Action<int, int> LaunchChargesChanged;
        /// <summary>Ải mới bắt đầu: chỉ số ải (0..), tổng số ải, loại ải, chỉ số biome.</summary>
        public static event Action<int, int, StageType, int> StageStarted;
        /// <summary>Ải vừa lộ ra sau fade vào (input đã mở): banner mục tiêu hiện ở đây.</summary>
        public static event Action StageRevealed;
        /// <summary>Player chạm Portal cuối ải.</summary>
        public static event Action PortalReached;
        /// <summary>Độ cao cần leo của ải mới (units) và độ cao các checkpoint (tính từ sàn xuất phát).</summary>
        public static event Action<float, float[]> StageHeightsConfigured;
        /// <summary>Độ cao cao nhất đã đạt trong ải, độ cao cần leo.</summary>
        public static event Action<float, float> HeightProgressChanged;

        /// <summary>Đồng hồ Speed Rush: giây còn lại (&lt; 0 = ải không có đồng hồ → ẩn), đang cảnh báo (≤ speedRushWarningSeconds).</summary>
        public static event Action<float, bool> StageTimerChanged;

        /// <summary>Danh sách buff roguelike của run đổi (chọn mới / dùng mạng dự phòng): HUD vẽ lại icon.</summary>
        public static event Action<System.Collections.Generic.IReadOnlyList<BuffChip>> BuffsChanged;

        internal static void RaiseBuffsChanged(System.Collections.Generic.IReadOnlyList<BuffChip> chips) => BuffsChanged?.Invoke(chips);
        internal static void RaiseSceneLoadStarted(SceneId id) => SceneLoadStarted?.Invoke(id);
        internal static void RaiseSceneLoaded(SceneId id) => SceneLoaded?.Invoke(id);

        internal static void RaisePlayerLaunched(bool fromGround) => PlayerLaunched?.Invoke(fromGround);
        internal static void RaisePlayerLanded() => PlayerLanded?.Invoke();
        internal static void RaiseAimStarted() => AimStarted?.Invoke();
        internal static void RaiseDiveStarted() => DiveStarted?.Invoke();
        internal static void RaisePlayerImpact(Vector3 feet, float fallSpeed, bool fromDive) => PlayerImpact?.Invoke(feet, fallSpeed, fromDive);
        internal static void RaiseBossSkillFired(Vector3 position) => BossSkillFired?.Invoke(position);
        internal static void RaiseWallBounced() => WallBounced?.Invoke();
        internal static void RaiseRunEnded(bool won) => RunEnded?.Invoke(won);
        internal static void RaisePlayerDied(DeathCause cause) => PlayerDied?.Invoke(cause);
        internal static void RaisePlayerRespawned() => PlayerRespawned?.Invoke();
        internal static void RaiseShieldBroken(Vector3 position) => ShieldBroken?.Invoke(position);
        internal static void RaiseShieldsChanged(int remaining, int max) => ShieldsChanged?.Invoke(remaining, max);

        internal static void RaiseFruitCollected(FruitType type, Vector3 position) => FruitCollected?.Invoke(type, position);
        internal static void RaiseCoinCollected(Vector3 position) => CoinCollected?.Invoke(position);
        internal static void RaiseEnemyKilled(Vector3 position) => EnemyKilled?.Invoke(position);
        internal static void RaiseCheckpointActivated(Vector3 respawnPoint) => CheckpointActivated?.Invoke(respawnPoint);

        internal static void RaiseScoreChanged(int score) => ScoreChanged?.Invoke(score);
        internal static void RaiseComboChanged(int count, float multiplier) => ComboChanged?.Invoke(count, multiplier);
        internal static void RaiseStageCoinsChanged(int coins) => StageCoinsChanged?.Invoke(coins);
        internal static void RaiseStageStarted(int index, int total, StageType type, int biome) => StageStarted?.Invoke(index, total, type, biome);
        internal static void RaiseStageRevealed() => StageRevealed?.Invoke();
        internal static void RaisePortalReached() => PortalReached?.Invoke();
        internal static void RaiseStageHeightsConfigured(float target, float[] checkpoints) => StageHeightsConfigured?.Invoke(target, checkpoints);
        internal static void RaiseHeightProgressChanged(float best, float target) => HeightProgressChanged?.Invoke(best, target);
        internal static void RaiseStageTimerChanged(float remainingSeconds, bool warning) => StageTimerChanged?.Invoke(remainingSeconds, warning);
        internal static void RaiseLaunchChargesChanged(int remaining, int max) => LaunchChargesChanged?.Invoke(remaining, max);
    }
}
