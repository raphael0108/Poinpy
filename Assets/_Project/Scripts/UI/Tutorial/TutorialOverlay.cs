using System;
using Poinpy.Core;
using Poinpy.Gameplay;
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
        private const float DragEdgeMargin = 0.02f;
        private static readonly Vector2 GestureAnchor = new Vector2(0.5f, 0.4f);

        [SerializeField] private RectTransform panel;
        [SerializeField] private LocalizedText titleText;
        [SerializeField] private LocalizedText bodyText;
        [SerializeField] private LocalizedText hintLine;
        [SerializeField] private Button confirmButton;
        [SerializeField] private LocalizedText confirmLabel;
        [Tooltip("Nút Bỏ qua ở góc trên phải (chỗ nút Tạm dừng của Game), tách khỏi dải chữ: hiện cùng dải nhưng không mờ theo.")]
        [SerializeField] private Button skipButton;
        [Tooltip("Nền khung: KHÔNG bao giờ nhận chạm – chạm/kéo luôn xuyên xuống game.")]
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
        private Collider2D playerBody;
        private float switchSeconds = 1f;
        private CanvasGroup panelGroup;
        private bool faded;
        private float fadeChangedAt = float.NegativeInfinity;
        private bool noteTap;
        private bool hasGlowWorld;
        private Rect glowWorld;
        private float hintLineUntil = float.PositiveInfinity;
        private bool panelHidden;
        private bool followDrag;
        private bool followTap;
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
        public bool NoteTappable => noteTap;
        public SpotlightMask Mask => mask;
        public HintGesture Gesture => gesture;
        public bool GlowVisible => glow != null && glow.gameObject.activeSelf;
        public bool PanelFaded => faded;
        public float PanelAlpha => panelGroup != null ? panelGroup.alpha : 1f;
        public Button SkipButton => skipButton;
        public bool FinaleVisible => finale != null && finale.activeSelf;
        public string FinaleTitleKey => finaleTitle != null ? finaleTitle.Key : null;
        public bool IsSkipPromptOpen => skipPopup != null && skipPopup.IsOpen;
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
            SetPanelActive(!hidden);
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
            if (panel != null && !panel.TryGetComponent(out panelGroup)) panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            if (panelImage != null) panelImage.raycastTarget = false;
            if (noteButton != null) noteButton.interactable = false;
            if (mask != null) mask.DisableRaycasts();
            if (glow != null) glow.raycastTarget = false;
            PlaceStrip();
            HideAll();
        }

        public void Bind(Camera gameCamera, Transform playerTransform, float panelSwitchSeconds)
        {
            cam = gameCamera;
            player = playerTransform;
            playerBody = playerTransform != null ? playerTransform.GetComponent<Collider2D>() : null;
            switchSeconds = Mathf.Max(0f, panelSwitchSeconds);
        }

        public void ShowStep(TutorialStepSpec step, string confirmKey)
        {
            ClearVisuals();
            if (finale != null) finale.SetActive(false);
            panelHidden = false;
            SetPanelActive(true);
            titleText.Key = step.titleKey;
            bodyText.Key = step.bodyKey;

            var hasConfirm = !string.IsNullOrEmpty(confirmKey);
            confirmButton.gameObject.SetActive(hasConfirm);
            if (hasConfirm) confirmLabel.Key = confirmKey;
            panelImage.raycastTarget = false;
            noteTap = step.isNote && !step.isFinale;

            RebuildPanelLayout();
            PlaceStrip();
            if (step.hasSpotlight) mask.Show(step.spotlight);
            if (step.hintKind == TutorialHintKind.Drag && step.demoDrag.sqrMagnitude > 0.0001f) ShowDragHint(step.demoDrag);
        }

        public void ShowFinale(TutorialStepSpec step)
        {
            ClearVisuals();
            noteTap = false;
            panelHidden = false;
            SetPanelActive(false);
            if (skipPopup != null) skipPopup.Close();
            finaleTitle.Key = step.titleKey;
            finaleBody.Key = step.bodyKey;
            finale.SetActive(true);
        }

        private void ShowDragHint(Vector2 demoDrag)
        {
            if (cam == null) return;
            ShowFollowDrag(demoDrag);
        }

        public void ShowDemoDrag(Vector2 demoDrag)
        {
            if (demoDrag.sqrMagnitude > 0.0001f) ShowDragHint(demoDrag);
            else if (gesture.IsDrag) { followDrag = false; gesture.Hide(); }
        }

        private void DragSegment(Vector2 anchorViewport, Vector2 demoDrag, out Vector2 fromViewport, out Vector2 toViewport) =>
            DragSegment(anchorViewport, demoDrag, new Vector2(Screen.width, Screen.height), AimGeometry.PixelsPerUnit(cam),
                out fromViewport, out toViewport);

        public static void DragSegment(Vector2 anchorViewport, Vector2 demoDrag, Vector2 size, float pixelsPerUnit,
            out Vector2 fromViewport, out Vector2 toViewport)
        {
            var a = Vector2.Scale(anchorViewport, size);
            var b = a + AimGeometry.FingerDelta(demoDrag, pixelsPerUnit);
            var shift = Vector2.zero;
            var margin = DragEdgeMargin * Mathf.Min(size.x, size.y);
            shift.x = EdgeShift(Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x), margin, size.x - margin);
            shift.y = EdgeShift(Mathf.Min(a.y, b.y), Mathf.Max(a.y, b.y), margin, size.y - margin);
            fromViewport = new Vector2((a.x + shift.x) / size.x, (a.y + shift.y) / size.y);
            toViewport = new Vector2((b.x + shift.x) / size.x, (b.y + shift.y) / size.y);
        }

        private static float EdgeShift(float lo, float hi, float min, float max)
        {
            if (lo < min) return min - lo;
            if (hi > max) return max - hi;
            return 0f;
        }

        private float CanvasScale()
        {
            var canvas = panel != null ? panel.GetComponentInParent<Canvas>(true) : null;
            return canvas != null && canvas.rootCanvas.scaleFactor > 0.0001f ? canvas.rootCanvas.scaleFactor : 1f;
        }

        public float StripTopPixels
        {
            get
            {
                if (panel == null || !(panel.parent is RectTransform safe)) return 0f;
                var c = new Vector3[4];
                safe.GetWorldCorners(c);
                return c[0].y + TutorialPanelPlacement.TopPixels * CanvasScale();
            }
        }

        public bool HandOverStrip
        {
            get
            {
                if (panel == null || gesture == null || !gesture.IsShown) return false;
                var c = new Vector3[4];
                panel.GetWorldCorners(c);
                var strip = Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, Mathf.Max(c[2].y, StripTopPixels));
                return TutorialPanelPlacement.OverlapArea(strip, gesture.ScreenBounds()) > 0f;
            }
        }

        public bool TryPlayerViewport(out Vector2 viewport)
        {
            viewport = GestureAnchor;
            if (cam == null || player == null) return false;
            var world = playerBody != null && playerBody.enabled ? playerBody.bounds.center : player.position;
            var p = cam.WorldToViewportPoint(world);
            viewport = new Vector2(p.x, p.y);
            return true;
        }

        private void ShowFollowDrag(Vector2 demoDrag)
        {
            followDemo = demoDrag;
            TryPlayerViewport(out var anchor);
            followDrag = true;
            followTap = false;
            DragSegment(anchor, demoDrag, out var from, out var to);
            gesture.ShowDrag(from, to);
            if (Debug.isDebugBuild && !Application.isEditor)
                Debug.Log($"[TutorialHand] drag={demoDrag} fromViewport=({from.x:0.0000},{from.y:0.0000}) toViewport=({to.x:0.0000},{to.y:0.0000}) Screen={Screen.width}x{Screen.height}");
        }

        public void SetTapPrompt(bool on)
        {
            if (on)
            {
                TryPlayerViewport(out var at);
                followDrag = false;
                followTap = true;
                gesture.ShowTap(at);
            }
            else if (gesture.IsTap)
            {
                followTap = false;
                gesture.Hide();
            }
        }

        public void SetDragPrompt(Vector2 demoDrag, bool on)
        {
            if (on && demoDrag.sqrMagnitude > 0.0001f && cam != null) ShowFollowDrag(demoDrag);
            else if (gesture.IsDrag) { followDrag = false; gesture.Hide(); }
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
            if (bodyText != null) bodyText.gameObject.SetActive(false);
            hintLineUntil = Time.unscaledTime + seconds;
            RebuildPanelLayout();
        }

        public void HideHintLine()
        {
            hintLineUntil = float.PositiveInfinity;
            if (hintLine != null) hintLine.gameObject.SetActive(false);
            if (bodyText != null) bodyText.gameObject.SetActive(true);
            RebuildPanelLayout();
        }

        public void ClearVisuals()
        {
            followDrag = false;
            followTap = false;
            if (mask != null) mask.Hide();
            if (gesture != null) gesture.Hide();
            if (glow != null) glow.gameObject.SetActive(false);
            hasGlowWorld = false;
            HideHintLine();
        }

        public void HideForBuffChoice()
        {
            ClearVisuals();
            noteTap = false;
            panelHidden = false;
            SetPanelActive(false);
            if (skipPopup != null) skipPopup.Close();
        }

        public void HideAll()
        {
            ClearVisuals();
            noteTap = false;
            panelHidden = false;
            SetPanelActive(false);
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
            if (followDrag && gesture.IsDrag && TryPlayerViewport(out var anchor))
            {
                DragSegment(anchor, followDemo, out var from, out var to);
                gesture.Retarget(from, to);
            }
            else if (followTap && gesture.IsTap && TryPlayerViewport(out var at))
                gesture.MoveTap(at);
            if (!PanelVisible) return;

            UpdateGlow();
            UpdatePanel();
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

        private void UpdatePanel()
        {
            PlaceStrip();
            Rect? playerRect = null;
            if (cam != null && player != null)
            {
                var p = cam.WorldToViewportPoint(player.position);
                playerRect = TutorialPanelPlacement.Around(new Vector2(p.x, p.y), new Vector2(PlayerHalfWidth, PlayerHalfHeight));
            }
            var wantFaded = TutorialPanelPlacement.CoversPlayer(PanelViewport(), playerRect) || HandOverStrip;
            if (wantFaded != faded && (wantFaded || Time.unscaledTime - fadeChangedAt >= switchSeconds))
            {
                faded = wantFaded;
                fadeChangedAt = Time.unscaledTime;
            }
            if (panelGroup == null) return;
            var target = faded ? TutorialPanelPlacement.FadedAlpha : 1f;
            panelGroup.alpha = Mathf.Lerp(panelGroup.alpha, target, 1f - Mathf.Exp(-PanelFollowRate * Time.unscaledDeltaTime));
            panelGroup.blocksRaycasts = !faded;
        }

        private Rect PanelViewport()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return TutorialPanelPlacement.StripRect(PanelHeightFraction);
            var c = new Vector3[4];
            panel.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x / Screen.width, c[0].y / Screen.height, c[2].x / Screen.width, c[2].y / Screen.height);
        }

        private void SetPanelActive(bool on)
        {
            if (panel != null) panel.gameObject.SetActive(on);
            if (skipButton != null) skipButton.gameObject.SetActive(on);
        }

        private void PlaceStrip()
        {
            if (panel == null) return;
            panel.anchorMin = new Vector2(TutorialPanelPlacement.PanelXMin, 0f);
            panel.anchorMax = new Vector2(TutorialPanelPlacement.PanelXMax, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.anchoredPosition = new Vector2(0f, TutorialPanelPlacement.BottomMargin);
        }
    }
}
