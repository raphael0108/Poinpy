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
        private bool glowShown;
        private Rect glowShownWorld;
        private float glowFade;
        private float hintLineUntil = float.PositiveInfinity;
        private CanvasGroup bodyGroup;
        private CanvasGroup hintGroup;
        private string wantBody;
        private string wantHint;
        private string shownBody;
        private string shownHint;
        private float textAlpha = 1f;
        private int textPhase;
        private bool dragGate = true;
        private bool wantDragOn;
        private bool dragForced;
        private Vector2 wantDrag;
        private bool panelHidden;
        private bool followDrag;
        private bool followTap;
        private Vector2 followDemo;

        public event Action ConfirmClicked;
        public event Action SkipClicked;
        public event Action NoteTapped;

        public string TitleKey => titleText != null ? titleText.Key : null;
        // Khóa đích (đổi ngay); chữ trên màn chỉ đổi khi đã mờ hết (ShownBodyKey/ShownHintKey).
        public string BodyKey => wantBody;
        public string HintLineKey => wantHint;
        public string ShownBodyKey => shownBody;
        public string ShownHintKey => shownHint;
        public float TextAlpha => textAlpha;
        public bool TextSettled => textPhase == 0;
        public bool GlowWanted => hasGlowWorld;
        public float GlowFade => glowShown ? glowFade : 0f;
        public Rect GlowShownWorld => glowShownWorld;
        // Director mở cổng khi mèo đã đứng trên bục đủ lâu; bàn tay kéo chỉ hiện khi cổng mở (trừ lúc đứng hình).
        public bool DragHandGate
        {
            get => dragGate;
            set
            {
                if (dragGate == value) return;
                dragGate = value;
                SyncDrag();
            }
        }
        public bool DragHandWanted => wantDragOn;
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
            bodyGroup = TextGroup(bodyText);
            hintGroup = TextGroup(hintLine);
            shownBody = wantBody = bodyText != null ? bodyText.Key : null;
            if (panelImage != null) panelImage.raycastTarget = false;
            if (noteButton != null) noteButton.interactable = false;
            if (mask != null) mask.DisableRaycasts();
            if (glow != null) glow.raycastTarget = false;
            PlaceStrip();
            HideAll();
        }

        private static CanvasGroup TextGroup(LocalizedText text)
        {
            if (text == null) return null;
            if (!text.TryGetComponent(out CanvasGroup group)) group = text.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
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
            var wasHidden = !PanelVisible;
            ClearVisuals();
            if (finale != null) finale.SetActive(false);
            panelHidden = false;
            SetPanelActive(true);
            titleText.Key = step.titleKey;
            wantBody = step.bodyKey;
            if (wasHidden) ShowTextNow(true);
            else RequestText();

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

        private void ShowDragHint(Vector2 demoDrag) => RequestDrag(demoDrag, false);

        public void ShowDemoDrag(Vector2 demoDrag)
        {
            if (demoDrag.sqrMagnitude > 0.0001f) ShowDragHint(demoDrag);
            else ClearDrag();
        }

        private void RequestDrag(Vector2 demoDrag, bool force)
        {
            wantDragOn = true;
            wantDrag = demoDrag;
            dragForced = force;
            SyncDrag();
        }

        private void ClearDrag()
        {
            wantDragOn = false;
            dragForced = false;
            SyncDrag();
        }

        private void SyncDrag()
        {
            if (gesture == null) return;
            var on = wantDragOn && (dragGate || dragForced) && cam != null;
            if (on)
            {
                if (!gesture.IsDrag || !followDrag || followDemo != wantDrag) ShowFollowDrag(wantDrag);
            }
            else if (gesture.IsDrag)
            {
                followDrag = false;
                gesture.Hide();
            }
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

        // ignoreGate: bàn tay hiện cả khi mèo đang bay (lúc đứng hình chờ kéo thêm lần nữa).
        public void SetDragPrompt(Vector2 demoDrag, bool on, bool ignoreGate = false)
        {
            if (on && demoDrag.sqrMagnitude > 0.0001f && cam != null) RequestDrag(demoDrag, ignoreGate);
            else ClearDrag();
        }

        public void SetBodyKey(string key)
        {
            wantBody = key;
            RequestText();
        }

        public void SetGlowWorld(Rect worldRect)
        {
            glowWorld = worldRect;
            hasGlowWorld = true;
        }

        public void ShowHintLine(string key, float seconds)
        {
            wantHint = key;
            hintLineUntil = Time.unscaledTime + seconds;
            RequestText();
        }

        public void HideHintLine()
        {
            hintLineUntil = float.PositiveInfinity;
            wantHint = null;
            RequestText();
        }

        private static float FadeSeconds => FeelConfig.Current.tutorialSwitchSeconds;

        // Nền dải đứng yên; chỉ chữ mờ ra, đổi nội dung, rồi mờ vào. Đổi liên tiếp thì lúc chữ tắt hẳn mới lấy khóa mới nhất.
        private void RequestText()
        {
            if (wantBody == shownBody && wantHint == shownHint)
            {
                if (textPhase < 0) textPhase = 1;
                return;
            }
            if (FadeSeconds <= 0f || panel == null || !panel.gameObject.activeInHierarchy)
            {
                ShowTextNow(false);
                return;
            }
            textPhase = -1;
        }

        private void ShowTextNow(bool fadeIn)
        {
            ApplyText();
            var animate = fadeIn && FadeSeconds > 0f;
            SetTextAlpha(animate ? 0f : 1f);
            textPhase = animate ? 1 : 0;
        }

        private void ApplyText()
        {
            if (bodyText != null)
            {
                if (wantBody != null && bodyText.Key != wantBody) bodyText.Key = wantBody;
                bodyText.gameObject.SetActive(wantHint == null);
            }
            if (hintLine != null)
            {
                if (wantHint != null) hintLine.Key = wantHint;
                hintLine.gameObject.SetActive(wantHint != null);
            }
            shownBody = wantBody;
            shownHint = wantHint;
            RebuildPanelLayout();
        }

        private void SetTextAlpha(float value)
        {
            textAlpha = Mathf.Clamp01(value);
            if (bodyGroup != null) bodyGroup.alpha = textAlpha;
            if (hintGroup != null) hintGroup.alpha = textAlpha;
        }

        private void UpdateText()
        {
            if (textPhase == 0) return;
            if (!PanelVisible)
            {
                ShowTextNow(false);
                return;
            }
            var seconds = FadeSeconds;
            var step = seconds > 0f ? Time.unscaledDeltaTime / seconds : 1f;
            if (textPhase < 0)
            {
                SetTextAlpha(textAlpha - step);
                if (textAlpha > 0f) return;
                ApplyText();
                textPhase = 1;
                return;
            }
            SetTextAlpha(textAlpha + step);
            if (textAlpha >= 1f) textPhase = 0;
        }

        public void ClearVisuals()
        {
            followDrag = false;
            followTap = false;
            wantDragOn = false;
            dragForced = false;
            if (mask != null) mask.Hide();
            if (gesture != null) gesture.Hide();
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
            if (wantHint != null && Time.unscaledTime >= hintLineUntil) HideHintLine();
            UpdateText();
            SyncDrag();
            if (followDrag && gesture.IsDrag && TryPlayerViewport(out var anchor))
            {
                DragSegment(anchor, followDemo, out var from, out var to);
                gesture.Retarget(from, to);
            }
            else if (followTap && gesture.IsTap && TryPlayerViewport(out var at))
                gesture.MoveTap(at);
            UpdateGlow();
            if (!PanelVisible) return;

            UpdatePanel();
        }

        // Vệt sáng bục đích: mờ ra ở bục cũ rồi mới mờ vào ở bục mới, không nhảy chỗ khi còn sáng.
        private Rect? UpdateGlow()
        {
            if (glow == null) return null;
            var want = hasGlowWorld && cam != null && PanelVisible;
            var seconds = FadeSeconds;
            var step = seconds > 0f ? Time.unscaledDeltaTime / seconds : 1f;
            if (glowShown && (!want || glowShownWorld != glowWorld))
            {
                glowFade = Mathf.MoveTowards(glowFade, 0f, step);
                if (glowFade <= 0f) glowShown = false;
            }
            else if (want)
            {
                if (!glowShown)
                {
                    glowShown = true;
                    glowShownWorld = glowWorld;
                    glowFade = seconds > 0f ? 0f : 1f;
                }
                glowFade = Mathf.MoveTowards(glowFade, 1f, step);
            }

            if (!glowShown || cam == null)
            {
                glow.gameObject.SetActive(false);
                return null;
            }
            var a = cam.WorldToViewportPoint(new Vector3(glowShownWorld.xMin, glowShownWorld.yMin, 0f));
            var b = cam.WorldToViewportPoint(new Vector3(glowShownWorld.xMax, glowShownWorld.yMax, 0f));
            var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            glow.gameObject.SetActive(true);
            var rt = glow.rectTransform;
            rt.anchorMin = new Vector2(r.xMin - GlowPaddingViewport * 0.5f, r.yMin - GlowPaddingViewport);
            rt.anchorMax = new Vector2(r.xMax + GlowPaddingViewport * 0.5f, r.yMax + GlowPaddingViewport);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * GlowPulseHz * Mathf.PI * 2f);
            var c = glow.color;
            c.a = Mathf.Lerp(0.18f, 0.5f, pulse) * glowFade;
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
