using System.Collections;
using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class StageGoalBanner : MonoBehaviour
    {
        [SerializeField] private LocalizedText label;
        [SerializeField] private float holdSeconds = 2.5f;
        [SerializeField] private float fadeSeconds = 0.6f;

        private CanvasGroup group;
        private Coroutine routine;
        private StageType pendingType;

        public bool IsShowing => group != null && group.alpha > 0.001f;
        public string CurrentKey => label != null ? label.Key : null;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var balance = GameContext.Balance;
            if (balance != null)
            {
                holdSeconds = balance.stageGoalHoldSeconds;
                fadeSeconds = balance.stageGoalFadeSeconds;
            }
            Hide();
        }

        private void OnEnable()
        {
            GameEvents.StageStarted += OnStageStarted;
            GameEvents.StageRevealed += OnStageRevealed;
        }

        private void OnDisable()
        {
            GameEvents.StageStarted -= OnStageStarted;
            GameEvents.StageRevealed -= OnStageRevealed;
        }

        private void OnStageStarted(int index, int total, StageType type, int biome)
        {
            pendingType = type;
            Hide();
        }

        private void OnStageRevealed()
        {
            if (!StageGoal.IsEnabled(SaveSystem.Instance != null ? SaveSystem.Instance.Data : null)) return;
            Show(pendingType);
        }

        public void Show(StageType type)
        {
            if (routine != null) StopCoroutine(routine);
            label.Key = StageGoal.KeyFor(type, StageTimerRules.HasTimer(type, GameContext.Balance));
            group.alpha = 1f;
            routine = StartCoroutine(Run());
        }

        public void Hide()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            if (group != null) group.alpha = 0f;
        }

        private IEnumerator Run()
        {
            var end = Time.unscaledTime + holdSeconds;
            while (Time.unscaledTime < end) yield return null;
            var t = 0f;
            while (t < fadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / Mathf.Max(0.0001f, fadeSeconds));
                yield return null;
            }
            routine = null;
            Hide();
        }
    }
}
