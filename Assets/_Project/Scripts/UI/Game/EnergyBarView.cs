using Poinpy.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class EnergyBarView : MonoBehaviour
    {
        [SerializeField] private UiProgressBar bar;
        [SerializeField] private Image fill;
        [Tooltip("Dòng \"Hết năng lượng – ăn quả để nạp!\" – hiện 1 lần mỗi run khi lần đầu không đủ năng lượng cho một cú phóng.")]
        [SerializeField] private GameObject emptyHint;
        [SerializeField] private bool showEmptyHint = true;

        private bool low;
        private bool hintShown;
        private float hintHideAt;

        public float Value => bar != null ? bar.Value : 0f;
        public bool IsLow => low;
        public bool IsHintShowing => emptyHint != null && emptyHint.activeSelf;
        public bool ShowEmptyHint
        {
            get => showEmptyHint;
            set => showEmptyHint = value;
        }

        private bool visible = true;
        private float fadeAlpha = 1f;

        public bool IsVisible => visible;
        public float Alpha => Group.alpha;

        public void SetVisible(bool value)
        {
            visible = value;
            Group.alpha = visible ? fadeAlpha : 0f;
            if (!visible && emptyHint != null) emptyHint.SetActive(false);
        }

        public void SetFade(float alpha)
        {
            fadeAlpha = alpha;
            if (visible) Group.alpha = alpha;
        }

        private CanvasGroup group;
        private CanvasGroup Group
        {
            get
            {
                if (group == null) group = GetComponent<CanvasGroup>();
                if (group == null) group = gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
                return group;
            }
        }

        private void Awake()
        {
            if (emptyHint != null) emptyHint.SetActive(false);
            ApplyColor(false);
        }

        private void OnEnable() => GameEvents.EnergyChanged += OnEnergy;

        private void OnDisable() => GameEvents.EnergyChanged -= OnEnergy;

        private void OnEnergy(int current, int max, bool canAffordLaunch)
        {
            var ratio = max > 0 ? (float)current / max : 0f;
            if (bar != null) bar.Value = ratio;
            var balance = GameContext.Balance;
            low = !canAffordLaunch || (balance != null && ratio <= balance.energyLowWarnRatio);
            ApplyColor(low);
            if (!canAffordLaunch && showEmptyHint && IsVisible && !hintShown && emptyHint != null)
            {
                hintShown = true;
                emptyHint.SetActive(true);
                hintHideAt = Time.unscaledTime + FeelConfig.Current.energyEmptyHintSeconds;
            }
        }

        private void Update()
        {
            if (low) ApplyColor(TimerWarningRules.BlinkOn(Time.unscaledTime, FeelConfig.Current.energyLowBlinkHz));
            if (IsHintShowing && Time.unscaledTime >= hintHideAt) emptyHint.SetActive(false);
        }

        private void ApplyColor(bool red)
        {
            if (fill == null) return;
            var feel = FeelConfig.Current;
            fill.color = red ? feel.energyLowColor : feel.energyFillColor;
        }
    }
}
