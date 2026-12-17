using Poinpy.Core;
using Poinpy.Gameplay;
using UnityEngine;

namespace Poinpy.Run
{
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
            if (justExpired || timer.IsExpired) life.Die(DeathCause.TimeUp);
        }

        public void ExtendAfterAd()
        {
            if (timer == null) return;
            timer.Extend(balance != null ? balance.speedRushReviveBonusSeconds : 15f);
            shownSeconds = -1;
            Publish();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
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
