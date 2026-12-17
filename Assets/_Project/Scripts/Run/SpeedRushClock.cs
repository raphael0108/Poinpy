using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Đồng hồ ải Speed Rush: bật khi <see cref="GameEvents.StageStarted"/> báo ải Speed Rush, đếm theo thời gian thật
    /// nhưng dừng khi Pause/Hồi sinh (<see cref="TimeScaleService.Paused"/>), khi fade/dựng ải và khi player đang chết.
    /// Hết giờ → <see cref="DeathCause.TimeUp"/>; <see cref="GameFlowController"/> gọi <see cref="ExtendAfterAd"/> khi xem quảng cáo.
    /// </summary>
    public class SpeedRushClock : MonoBehaviour
    {
        [SerializeField] private PlayerLife life;
        [SerializeField] private RunDirector director;

        private StageTimer timer;
        private GameBalance balance;
        private int shownSeconds = -1;
        private bool shownWarning;

        public bool Active => timer != null;
        public float Remaining => timer != null ? timer.Remaining : 0f;

        private void OnEnable() => GameEvents.StageStarted += OnStageStarted;

        private void OnDisable() => GameEvents.StageStarted -= OnStageStarted;

        private void OnStageStarted(int index, int total, StageType type, int biome)
        {
            balance = GameContext.Balance;
            timer = type == StageType.SpeedRush && balance != null ? new StageTimer(balance.speedRushTimeLimit) : null;
            shownSeconds = -1;
            Publish();
        }

        private void Update()
        {
            if (timer == null) return;
            if (TimeScaleService.Paused || life.IsDead || (director != null && director.Transitioning)) return;

            var justExpired = timer.Tick(FrameTime.UnscaledDelta);
            Publish();
            // Còn sống mà đồng hồ đã 0 (vừa chết hết giờ rồi hồi sinh trong lúc bất tử…): chết lại.
            if (justExpired || timer.IsExpired) life.Die(DeathCause.TimeUp);
        }

        /// <summary>Quảng cáo hồi sinh sau khi hết giờ: +<c>speedRushReviveBonusSeconds</c> giây (đồng hồ còn đúng bấy nhiêu).</summary>
        public void ExtendAfterAd()
        {
            if (timer == null) return;
            timer.Extend(balance != null ? balance.speedRushReviveBonusSeconds : 15f);
            shownSeconds = -1;
            Publish();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Chỉ cho test/debug: đặt đồng hồ còn đúng <paramref name="seconds"/> giây.</summary>
        public void DebugSetRemaining(float seconds)
        {
            if (timer == null) return;
            timer = new StageTimer(seconds);
            shownSeconds = -1;
            Publish();
        }
#endif

        private void Publish()
        {
            if (timer == null)
            {
                GameEvents.RaiseStageTimerChanged(-1f, false);
                return;
            }
            var warning = timer.IsWarning(balance != null ? balance.speedRushWarningSeconds : 10f);
            var seconds = Mathf.CeilToInt(timer.Remaining);
            if (seconds == shownSeconds && warning == shownWarning) return;
            shownSeconds = seconds;
            shownWarning = warning;
            GameEvents.RaiseStageTimerChanged(timer.Remaining, warning);
        }
    }
}
