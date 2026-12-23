using System;
using Poinpy.Core;
using Poinpy.Run;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class RevivePanel : MonoBehaviour
    {
        [SerializeField] private Image overlay;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private Image countdownRing;
        [SerializeField] private GameObject countdownRoot;
        [SerializeField] private RectTransform card;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button homeButton;

        private readonly AchievementPopupLayer.HoldToken popupHold = new AchievementPopupLayer.HoldToken();
        private bool adReady = true;
        private bool busy;

        public event Action ReviveClicked;
        public event Action RestartClicked;
        public event Action HomeClicked;

        private void Awake()
        {
            reviveButton.onClick.AddListener(() => ReviveClicked?.Invoke());
            restartButton.onClick.AddListener(() => RestartClicked?.Invoke());
            homeButton.onClick.AddListener(() => HomeClicked?.Invoke());
        }

        public bool ReviveInteractable => reviveButton.gameObject.activeSelf && reviveButton.interactable;

        public bool ShowsNoAd => !adReady;

        public float RingFill => countdownRing != null ? countdownRing.fillAmount : 1f;

        public void Show(DeathCause cause, bool canAdRevive, float overlayAlpha, bool adReady = true)
        {
            var c = overlay.color;
            c.a = overlayAlpha;
            overlay.color = c;
            messageText.text = Localization.Get(ReviveRules.MessageKey(cause));
            reviveButton.gameObject.SetActive(canAdRevive);
            if (countdownRoot != null) countdownRoot.SetActive(canAdRevive);
            this.adReady = adReady;
            SetButtonsInteractable(true);
            gameObject.SetActive(true);
            RefreshLayout();
        }

        private void RefreshLayout()
        {
            if (card == null) return;
            var group = card.GetComponent<VerticalLayoutGroup>();
            var heights = new System.Collections.Generic.List<float>();
            foreach (RectTransform child in card)
                if (child.gameObject.activeSelf) heights.Add(child.sizeDelta.y);
            var height = ReviveRules.CardHeight(group != null ? group.padding.top : 0, group != null ? group.padding.bottom : 0,
                group != null ? group.spacing : 0f, heights);
            card.sizeDelta = new Vector2(card.sizeDelta.x, height);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        }

        public void Hide() => gameObject.SetActive(false);

        private void OnEnable() => popupHold.Set(true);

        private void OnDisable() => popupHold.Set(false);

        public void SetCountdown(float secondsLeft, float totalSeconds = 0f)
        {
            countdownText.text = Mathf.CeilToInt(secondsLeft).ToString();
            if (countdownRing != null && totalSeconds > 0f) countdownRing.fillAmount = Mathf.Clamp01(secondsLeft / totalSeconds);
        }

        public void SetAdReady(bool value)
        {
            if (adReady == value) return;
            adReady = value;
            ApplyReviveButton();
        }

        public void SetButtonsInteractable(bool value)
        {
            busy = !value;
            restartButton.interactable = value;
            homeButton.interactable = value;
            ApplyReviveButton();
        }

        private void ApplyReviveButton()
        {
            reviveButton.interactable = !busy && adReady;
            var label = reviveButton.GetComponentInChildren<LocalizedText>(true);
            if (label != null) label.Key = adReady ? "revive.watch" : "revive.noad";
        }
    }
}
