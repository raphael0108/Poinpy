using System;
using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class TutorialOverlay : MonoBehaviour
    {
        private const float PlayerHalfWidth = 0.12f;
        private const float PlayerHalfHeight = 0.07f;
        private const float PanelFollowRate = 12f;
        private const float GlowPaddingViewport = 0.01f;
        private const float GlowPulseHz = 1.2f;
        public const float AirHintScale = 1.5f;
        private static readonly Vector2 GestureAnchor = new Vector2(0.5f, 0.4f);

        [SerializeField] private RectTransform panel;
        [SerializeField] private LocalizedText titleText;
        [SerializeField] private LocalizedText bodyText;
        [SerializeField] private LocalizedText hintLine;
        [SerializeField] private Button confirmButton;
        [SerializeField] private LocalizedText confirmLabel;
        [SerializeField] private Button skipButton;
        [Tooltip("Nền khung: chỉ nhận chạm (đóng thẻ ghi chú) ở bước ghi chú; các bước khác để chạm xuyên xuống game (vùng ngắm).")]
        [SerializeField] private Image panelImage;
        [SerializeField] private Button noteButton;
        [SerializeField] private SpotlightMask mask;
        [SerializeField] private HintGesture gesture;
        [SerializeField] private Image glow;
        [SerializeField] private ConfirmPopup skipPopup;
        [Tooltip("Màn kết \"Bạn đã sẵn sàng!\": phủ tối toàn màn, chữ to giữa màn, chạm bất kỳ đâu để tiếp.")]
        [SerializeField] private GameObject finale;
        [SerializeField] private LocalizedText finaleTitle;
        [SerializeField] private LocalizedText finaleBody;
        [SerializeField] private Button finaleButton;

        private Camera cam;
        private Transform player;
        private float switchSeconds = 1f;
        private PanelSlot slot = PanelSlot.Bottom;
        private float slotChangedAt = float.NegativeInfinity;
        private float panelY = TutorialPanelPlacement.BottomSlot.center.y;
        private bool centered;
        private bool hasGlowWorld;
        private Rect glowWorld;
        private float hintLineUntil = float.PositiveInfinity;
        private bool panelHidden;
        private bool followDrag;
        private Vector2 followDemo;

        public event Action ConfirmClicked;
        public event Action SkipClicked;
        public event Action NoteTapped;

        public string TitleKey => titleText != null ? titleText.Key : null;
        public string BodyKey => bodyText != null ? bodyText.Key : null;
        public string HintLineKey => hintLine != null && hintLine.gameObject.activeSelf ? hintLine.Key : null;
        public bool PanelVisible => panel != null && panel.gameObject.activeSelf;
        public bool ConfirmVisible => confirmButton != null && confirmButton.gameObject.activeInHierarchy;
        public bool SkipVisible => skipButton != null && skipButton.gameObject.activeInHierarchy;
        public bool NoteTappable => noteButton != null && noteButton.interactable && panelImage != null && panelImage.raycastTarget;
        public SpotlightMask Mask => mask;
        public HintGesture Gesture => gesture;
        public bool GlowVisible => glow != null && glow.gameObject.activeSelf;
        public PanelSlot Slot => slot;
        public Button SkipButton => skipButton;
        public bool FinaleVisible => finale != null && finale.activeSelf;
        public string FinaleTitleKey => finaleTitle != null ? finaleTitle.Key : null;
        public bool IsSkipPromptOpen => skipPopup != null && skipPopup.IsOpen;
        public bool PanelHiddenByCoach => panelHidden;
        public RectTransform Panel => panel;
        public RectTransform TitleRect => titleText != null ? (RectTransform)titleText.transform : null;
        public RectTransform BodyRect => bodyText != null ? (RectTransform)bodyText.transform : null;
        public RectTransform HintLineRect => hintLine != null ? (RectTransform)hintLine.transform : null;

        public float PanelHeightFraction
        {
            get
            {
                if (panel == null) return TutorialPanelPlacement.MaxHeightFraction;
                var canvas = panel.GetComponentInParent<Canvas>();
                var root = canvas != null ? (RectTransform)canvas.rootCanvas.transform : null;
                var total = root != null && root.rect.height > 1f ? root.rect.height : TutorialPanelPlacement.ReferenceHeight;
                return panel.rect.height / total;
            }
        }

        public void SetPanelHidden(bool hidden)
        {
            panelHidden = hidden;
            if (panel != null) panel.gameObject.SetActive(!hidden);
            if (!hidden) RebuildPanelLayout();
        }

        public void RebuildPanelLayout()
        {
            if (panel != null && panel.gameObject.activeInHierarchy) LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }

        private void Awake()
        {
            if (confirmButton != null) confirmButton.onClick.AddListener(() => ConfirmClicked?.Invoke());
            if (skipButton != null) skipButton.onClick.AddListener(() => SkipClicked?.Invoke());
            if (noteButton != null) noteButton.onClick.AddListener(() => NoteTapped?.Invoke());
            if (finaleButton != null) finaleButton.onClick.AddListener(() => NoteTapped?.Invoke());
            HideAll();
        }

        public void Bind(Camera gameCamera, Transform playerTransform, float panelSwitchSeconds)
        {
            cam = gameCamera;
            player = playerTransform;
            switchSeconds = Mathf.Max(0f, panelSwitchSeconds);
        }

        public void ShowStep(TutorialStepSpec step, string confirmKey)
        {
            ClearVisuals();
            if (finale != null) finale.SetActive(false);
            panelHidden = false;
            panel.gameObject.SetActive(true);
            titleText.Key = step.titleKey;
            bodyText.Key = step.bodyKey;

            var hasConfirm = !string.IsNullOrEmpty(confirmKey);
            confirmButton.gameObject.SetActive(hasConfirm);
            if (hasConfirm) confirmLabel.Key = confirmKey;
            panelImage.raycastTarget = step.isNote;
            if (noteButton != null) noteButton.interactable = step.isNote;
            skipButton.gameObject.SetActive(true);

            centered = hasConfirm;
            if (centered) panelY = 0.5f;

            RebuildPanelLayout();
            if (step.gate.hasPressArea) mask.Show(step.gate.pressArea);
            if (step.hintKind == TutorialHintKind.Drag && step.demoDrag.sqrMagnitude > 0.0001f) ShowDragHint(step.demoDrag);
        }

        public void ShowFinale(TutorialStepSpec step)
        {
            ClearVisuals();
            panelHidden = false;
            if (panel != null) panel.gameObject.SetActive(false);
            if (skipPopup != null) skipPopup.Close();
            finaleTitle.Key = step.titleKey;
            finaleBody.Key = step.bodyKey;
            finale.SetActive(true);
        }

        private void ShowDragHint(Vector2 demoDrag)
        {
            if (cam == null) return;
            followDrag = false;
            gesture.ShowDrag(GestureAnchor, DragTarget(GestureAnchor, demoDrag));
        }

        private Vector2 DragTarget(Vector2 from, Vector2 demoDrag)
        {
            var height = 2f * cam.orthographicSize;
            var width = height * cam.aspect;
            var to = from - new Vector2(demoDrag.x / width, demoDrag.y / height);
            return new Vector2(Mathf.Clamp(to.x, 0.08f, 0.92f), Mathf.Clamp(to.y, 0.08f, 0.92f));
        }

        private bool TryPlayerViewport(out Vector2 viewport)
        {
            viewport = GestureAnchor;
            if (cam == null || player == null) return false;
            var p = cam.WorldToViewportPoint(player.position);
            viewport = new Vector2(p.x, p.y);
            return true;
        }

        private void ShowFollowDrag(Vector2 demoDrag)
        {
            followDemo = demoDrag;
            TryPlayerViewport(out var from);
            followDrag = true;
            gesture.ShowDrag(from, DragTarget(from, demoDrag), AirHintScale);
        }

        public void SetTapPrompt(bool on)
        {
            if (on) gesture.ShowTap(GestureAnchor);
            else if (gesture.IsTap) gesture.Hide();
        }

        public void SetDragPrompt(Vector2 demoDrag, bool on)
        {
            if (on && demoDrag.sqrMagnitude > 0.0001f && cam != null) ShowFollowDrag(demoDrag);
            else if (gesture.IsDrag) { followDrag = false; gesture.Hide(); }
        }

        public void SetTitleKey(string key)
        {
            if (titleText != null) titleText.Key = key;
        }

        public void SetBodyKey(string key)
        {
            if (bodyText != null) bodyText.Key = key;
            RebuildPanelLayout();
        }

        public void SetGlowWorld(Rect worldRect)
        {
            glowWorld = worldRect;
            hasGlowWorld = true;
        }

        public void ShowHintLine(string key, float seconds)
        {
            hintLine.Key = key;
            hintLine.gameObject.SetActive(true);
            hintLineUntil = Time.unscaledTime + seconds;
        }

        public void HideHintLine()
        {
            hintLineUntil = float.PositiveInfinity;
            if (hintLine != null) hintLine.gameObject.SetActive(false);
        }

        public void ClearVisuals()
        {
            followDrag = false;
            if (mask != null) mask.Hide();
            if (gesture != null) gesture.Hide();
            if (glow != null) glow.gameObject.SetActive(false);
            hasGlowWorld = false;
            HideHintLine();
        }

        public void HideForBuffChoice()
        {
            ClearVisuals();
            panelHidden = false;
            if (panel != null) panel.gameObject.SetActive(false);
            if (skipPopup != null) skipPopup.Close();
        }

        public void HideAll()
        {
            ClearVisuals();
            panelHidden = false;
            if (panel != null) panel.gameObject.SetActive(false);
            if (finale != null) finale.SetActive(false);
            if (skipPopup != null) skipPopup.Close();
        }

        public void ShowSkipPrompt(string message, Action yes)
        {
            if (skipPopup != null) skipPopup.Show(message, yes);
        }

        public void CloseSkipPrompt()
        {
            if (skipPopup != null) skipPopup.Close();
        }

        private void LateUpdate()
        {
            if (hintLine != null && hintLine.gameObject.activeSelf && Time.unscaledTime >= hintLineUntil) HideHintLine();
            if (followDrag && gesture.IsDrag && TryPlayerViewport(out var from))
                gesture.Retarget(from, DragTarget(from, followDemo));
            if (!PanelVisible) return;

            var glowView = UpdateGlow();
            UpdatePanel(glowView);
        }

        private Rect? UpdateGlow()
        {
            if (glow == null) return null;
            Rect? view = null;
            if (hasGlowWorld && cam != null)
            {
                var a = cam.WorldToViewportPoint(new Vector3(glowWorld.xMin, glowWorld.yMin, 0f));
                var b = cam.WorldToViewportPoint(new Vector3(glowWorld.xMax, glowWorld.yMax, 0f));
                view = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            }

            if (!view.HasValue)
            {
                glow.gameObject.SetActive(false);
                return null;
            }
            var r = view.Value;
            glow.gameObject.SetActive(true);
            var rt = glow.rectTransform;
            rt.anchorMin = new Vector2(r.xMin - GlowPaddingViewport * 0.5f, r.yMin - GlowPaddingViewport);
            rt.anchorMax = new Vector2(r.xMax + GlowPaddingViewport * 0.5f, r.yMax + GlowPaddingViewport);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * GlowPulseHz * Mathf.PI * 2f);
            var c = glow.color;
            c.a = Mathf.Lerp(0.18f, 0.5f, pulse);
            glow.color = c;
            return r;
        }

        private void UpdatePanel(Rect? highlight)
        {
            if (!centered && cam != null && player != null)
            {
                var p = cam.WorldToViewportPoint(player.position);
                var playerRect = TutorialPanelPlacement.Around(new Vector2(p.x, p.y), new Vector2(PlayerHalfWidth, PlayerHalfHeight));
                var wanted = TutorialPanelPlacement.Choose(slot, playerRect, highlight, PanelHeightFraction);
                if (wanted != slot && Time.unscaledTime - slotChangedAt >= switchSeconds)
                {
                    slot = wanted;
                    slotChangedAt = Time.unscaledTime;
                }
            }

            var targetY = centered ? 0.5f : TutorialPanelPlacement.SlotRect(slot, PanelHeightFraction).center.y;
            panelY = Mathf.Lerp(panelY, targetY, 1f - Mathf.Exp(-PanelFollowRate * Time.unscaledDeltaTime));
            panel.anchorMin = new Vector2(TutorialPanelPlacement.PanelXMin, panelY);
            panel.anchorMax = new Vector2(TutorialPanelPlacement.PanelXMax, panelY);
            panel.anchoredPosition = Vector2.zero;
        }
    }
}
