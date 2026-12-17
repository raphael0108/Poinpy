using System;
using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Toàn bộ lớp hướng dẫn trên màn Tutorial: khung hướng dẫn (tiêu đề + 1–2 dòng + dòng nhắc), lớp tối chặn chạm ngoài vùng
    /// (<see cref="SpotlightMask"/>), viền sáng quanh mục tiêu, gợi ý Tap/Drag (<see cref="HintGesture"/>), nút Bỏ qua + hộp xác nhận.
    /// Khung đặt ở một trong hai khe nằm NGOÀI HUD (<see cref="TutorialPanelPlacement"/>) và tự đổi khe để né player/highlight.
    /// <see cref="ShowStep"/> luôn dọn sạch mọi thứ của bước trước trước khi hiện bước mới, và <see cref="HideAll"/> tắt hết –
    /// không có đường nào để chữ/gợi ý của bước cũ còn sót lại.
    /// </summary>
    public class TutorialOverlay : MonoBehaviour
    {
        private const float PlayerHalfWidth = 0.12f;
        private const float PlayerHalfHeight = 0.07f;
        private const float PanelFollowRate = 12f;
        private const float GlowPaddingViewport = 0.01f;
        private const float GlowPulseHz = 1.2f;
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
        [Tooltip("Ô lượt phóng của HUD (highlight bước Lượt phóng).")]
        [SerializeField] private RectTransform chargesTarget;

        private Camera cam;
        private Transform player;
        private float switchSeconds = 1f;
        private PanelSlot slot = PanelSlot.Bottom;
        private float slotChangedAt = float.NegativeInfinity;
        private float panelY = TutorialPanelPlacement.BottomSlot.center.y;
        private bool centered;
        private bool hasGlowWorld;
        private Rect glowWorld;
        private bool useChargesGlow;
        private float hintLineUntil = float.PositiveInfinity;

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

        private void Awake()
        {
            if (confirmButton != null) confirmButton.onClick.AddListener(() => ConfirmClicked?.Invoke());
            if (skipButton != null) skipButton.onClick.AddListener(() => SkipClicked?.Invoke());
            if (noteButton != null) noteButton.onClick.AddListener(() => NoteTapped?.Invoke());
            if (finaleButton != null) finaleButton.onClick.AddListener(() => NoteTapped?.Invoke());
            HideAll();
        }

        /// <summary>Camera game + player để tính vị trí viewport (né player, đặt highlight/gợi ý theo thế giới).</summary>
        public void Bind(Camera gameCamera, Transform playerTransform, float panelSwitchSeconds)
        {
            cam = gameCamera;
            player = playerTransform;
            switchSeconds = Mathf.Max(0f, panelSwitchSeconds);
        }

        // ---------- Bước ----------

        /// <param name="confirmKey">Khoá chuỗi nút xác nhận (Welcome/Complete); null = không có nút.</param>
        public void ShowStep(TutorialStepSpec step, string confirmKey)
        {
            ClearVisuals();
            if (finale != null) finale.SetActive(false);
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

            if (step.gate.hasPressArea) mask.Show(step.gate.pressArea);
            useChargesGlow = step.highlight == TutorialHighlight.HudCharges && chargesTarget != null;
            if (step.hintKind == TutorialHintKind.Drag && step.demoDrag.sqrMagnitude > 0.0001f) ShowDragHint(step.demoDrag);
        }

        /// <summary>Màn kết: tắt khung hướng dẫn (và nút Bỏ qua trong đó), phủ tối toàn màn, hiện chữ to giữa màn.</summary>
        public void ShowFinale(TutorialStepSpec step)
        {
            ClearVisuals();
            if (panel != null) panel.gameObject.SetActive(false);
            if (skipPopup != null) skipPopup.Close();
            finaleTitle.Key = step.titleKey;
            finaleBody.Key = step.bodyKey;
            finale.SetActive(true);
        }

        private void ShowDragHint(Vector2 demoDrag)
        {
            if (cam == null) return;
            var height = 2f * cam.orthographicSize;
            var width = height * cam.aspect;
            var from = GestureAnchor;
            var to = from - new Vector2(demoDrag.x / width, demoDrag.y / height); // ngón tay đi NGƯỢC hướng bay
            to = new Vector2(Mathf.Clamp(to.x, 0.08f, 0.92f), Mathf.Clamp(to.y, 0.08f, 0.92f));
            gesture.ShowDrag(from, to);
        }

        /// <summary>Vòng chạm (bước Dậm xuống) – chỉ gọi khi player đang trên không.</summary>
        public void SetTapPrompt(bool on)
        {
            if (on) gesture.ShowTap(GestureAnchor);
            else if (gesture.IsTap) gesture.Hide();
        }

        public void SetGlowWorld(Rect worldRect)
        {
            glowWorld = worldRect;
            hasGlowWorld = true;
        }

        /// <summary>Dòng nhắc ngắn dưới chữ chính (vd. "Bay xuyên bục không hồi lượt!"); tự ẩn sau <paramref name="seconds"/> giây thật.</summary>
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

        /// <summary>Tắt gợi ý/lớp tối/viền sáng/dòng nhắc (không tắt khung chữ).</summary>
        public void ClearVisuals()
        {
            if (mask != null) mask.Hide();
            if (gesture != null) gesture.Hide();
            if (glow != null) glow.gameObject.SetActive(false);
            hasGlowWorld = false;
            useChargesGlow = false;
            HideHintLine();
        }

        /// <summary>Bảng chọn buff mở: ẩn thẻ hướng dẫn (và gợi ý) để không chồng lên tiêu đề "Chọn 1 sức mạnh". Bước kế dựng lại thẻ qua <see cref="ShowStep"/>.</summary>
        public void HideForBuffChoice()
        {
            ClearVisuals();
            if (panel != null) panel.gameObject.SetActive(false);
            if (skipPopup != null) skipPopup.Close();
        }

        /// <summary>Tắt toàn bộ lớp hướng dẫn (hết bước / kết thúc).</summary>
        public void HideAll()
        {
            ClearVisuals();
            if (panel != null) panel.gameObject.SetActive(false);
            if (finale != null) finale.SetActive(false);
            if (skipPopup != null) skipPopup.Close();
        }

        // ---------- Bỏ qua ----------

        public void ShowSkipPrompt(string message, Action yes)
        {
            if (skipPopup != null) skipPopup.Show(message, yes);
        }

        public void CloseSkipPrompt()
        {
            if (skipPopup != null) skipPopup.Close();
        }

        // ---------- Mỗi frame ----------

        private void LateUpdate()
        {
            if (hintLine != null && hintLine.gameObject.activeSelf && Time.unscaledTime >= hintLineUntil) HideHintLine();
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
            else if (useChargesGlow)
            {
                view = ViewportOf(chargesTarget);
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

        private static Rect ViewportOf(RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners); // Canvas Overlay: world = pixel màn hình
            var w = Mathf.Max(1f, Screen.width);
            var h = Mathf.Max(1f, Screen.height);
            return Rect.MinMaxRect(corners[0].x / w, corners[0].y / h, corners[2].x / w, corners[2].y / h);
        }

        private void UpdatePanel(Rect? highlight)
        {
            if (!centered && cam != null && player != null)
            {
                var p = cam.WorldToViewportPoint(player.position);
                var playerRect = TutorialPanelPlacement.Around(new Vector2(p.x, p.y), new Vector2(PlayerHalfWidth, PlayerHalfHeight));
                var wanted = TutorialPanelPlacement.Choose(slot, playerRect, highlight);
                if (wanted != slot && Time.unscaledTime - slotChangedAt >= switchSeconds)
                {
                    slot = wanted;
                    slotChangedAt = Time.unscaledTime;
                }
            }

            var targetY = centered ? 0.5f : TutorialPanelPlacement.SlotRect(slot).center.y;
            panelY = Mathf.Lerp(panelY, targetY, 1f - Mathf.Exp(-PanelFollowRate * Time.unscaledDeltaTime));
            // Rộng theo khe (co theo canvas), chỉ cao cố định → không tràn mép ở tỉ lệ hẹp.
            panel.anchorMin = new Vector2(TutorialPanelPlacement.PanelXMin, panelY);
            panel.anchorMax = new Vector2(TutorialPanelPlacement.PanelXMax, panelY);
            panel.anchoredPosition = Vector2.zero;
        }
    }
}
