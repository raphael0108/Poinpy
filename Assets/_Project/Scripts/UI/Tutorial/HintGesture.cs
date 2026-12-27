using Poinpy.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class HintGesture : MonoBehaviour
    {
        public const float DragSeconds = 1.2f;
        public const float DragPauseSeconds = 0.5f;
        public const float TapScale = 2.2f;
        public const float TapPulse = 0.12f;
        public const float TapPulseHz = 1.6f;
        public const float TrailThicknessCanvas = 14f;

        private static readonly Color TrailColor = new Color(1f, 0.85f, 0.3f, 0.85f);
        private static readonly Color EndColor = new Color(1f, 0.85f, 0.3f, 0.55f);
        private static readonly Color OutlineColor = new Color(0.1f, 0.05f, 0.25f, 0.85f);
        private const float OutlineGrow = 1.22f;

        [SerializeField] private Image finger;
        [SerializeField] private Image arrow;
        [SerializeField] private Sprite[] tapFrames;
        [SerializeField] private float tapFps = 8f;

        private UiSpriteFlipbook fingerBook;
        private CanvasGroup group;
        private float alpha;
        private Image outline;
        private Image endMarker;
        private bool dragging;
        private Vector2 from;
        private Vector2 to;
        private float clock;
        private Vector3 fingerBaseScale = Vector3.one;
        private bool scalesCaptured;

        public Vector2 From => from;
        public Vector2 To => to;
        public float Scale { get; private set; } = 1f;
        public bool IsShown { get; private set; }
        public bool IsTap => IsShown && !dragging;
        public bool IsDrag => IsShown && dragging;
        // Hide() chỉ đổi IsShown; hình còn mờ dần (không nhận chạm) rồi mới tắt GameObject.
        public bool IsFadingOut => !IsShown && gameObject.activeSelf;
        public float Alpha => alpha;

        public Vector2 ScreenFrom => ViewportToScreen(from);
        public Vector2 ScreenTo => ViewportToScreen(to);
        public Vector2 FingerScreen => RectToScreen(finger.rectTransform);
        public float TrailLengthPixels => arrow.rectTransform.sizeDelta.x * CanvasScale();
        public float FingerDiameterPixels => finger.rectTransform.rect.width * finger.rectTransform.lossyScale.x * Scale;
        public bool FingerVisible => IsShown && finger.enabled && finger.gameObject.activeInHierarchy && finger.color.a > 0.1f;
        public bool OutlineVisible => outline != null && outline.gameObject.activeSelf && outline.sprite != null;
        public bool EndMarkerVisible => endMarker != null && endMarker.gameObject.activeSelf;
        public Vector2 EndMarkerScreen => endMarker != null ? RectToScreen(endMarker.rectTransform) : Vector2.zero;
        public RectTransform FingerRect => finger.rectTransform;
        public RectTransform OutlineRect => outline != null ? outline.rectTransform : null;
        public RectTransform EndMarkerRect => endMarker != null ? endMarker.rectTransform : null;
        public RectTransform TrailRect => arrow.rectTransform;

        public float HalfExtentPixels(bool tap)
        {
            EnsureBooks();
            var size = finger.rectTransform.rect.size;
            var grow = tap ? TapScale * (1f + TapPulse) * OutlineGrow : 1f;
            return 0.5f * Mathf.Max(size.x, size.y) * Mathf.Abs(fingerBaseScale.y) * grow * CanvasScale();
        }

        public Rect ScreenBounds()
        {
            var half = Vector2.one * HalfExtentPixels(!dragging);
            var a = dragging ? ScreenFrom : FingerScreen;
            var b = dragging ? ScreenTo : a;
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x) - half.x, Mathf.Min(a.y, b.y) - half.y,
                Mathf.Max(a.x, b.x) + half.x, Mathf.Max(a.y, b.y) + half.y);
        }

        private void Awake() => EnsureBooks();

        private void EnsureBooks()
        {
            if (fingerBook == null) fingerBook = Book(finger);
            if (group == null && !TryGetComponent(out group)) group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            if (scalesCaptured) return;
            scalesCaptured = true;
            fingerBaseScale = finger.rectTransform.localScale;
            var staleBook = arrow.GetComponent<UiSpriteFlipbook>();
            if (staleBook != null) Destroy(staleBook);
            arrow.sprite = null;
            arrow.preserveAspect = false;
            arrow.color = TrailColor;
            outline = MakeLayer("TapOutline", OutlineColor, finger.rectTransform.sizeDelta, finger.transform.GetSiblingIndex());
            endMarker = MakeLayer("DragEnd", EndColor, finger.rectTransform.sizeDelta, -1);
            arrow.transform.SetAsFirstSibling();
            finger.transform.SetAsLastSibling();
        }

        private Image MakeLayer(string layerName, Color color, Vector2 size, int siblingIndex)
        {
            var go = new GameObject(layerName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            if (siblingIndex >= 0) go.transform.SetSiblingIndex(siblingIndex);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.color = color;
            image.rectTransform.sizeDelta = size;
            go.SetActive(false);
            return image;
        }

        private void ApplyScale(float scale)
        {
            Scale = scale;
            finger.rectTransform.localScale = fingerBaseScale * scale;
        }

        private static UiSpriteFlipbook Book(Image image)
        {
            var book = image.GetComponent<UiSpriteFlipbook>();
            return book != null ? book : image.gameObject.AddComponent<UiSpriteFlipbook>();
        }

        public void ShowTap(Vector2 viewport)
        {
            Begin(false);
            ApplyScale(TapScale);
            from = to = viewport;
            arrow.gameObject.SetActive(false);
            endMarker.gameObject.SetActive(false);
            fingerBook.Play(tapFrames, tapFps);
            outline.sprite = tapFrames != null && tapFrames.Length > 0 ? tapFrames[0] : null;
            outline.gameObject.SetActive(true);
            Place(finger.rectTransform, viewport);
            Place(outline.rectTransform, viewport);
            TickTap();
        }

        public void ShowDrag(Vector2 fromViewport, Vector2 toViewport, float scale = 1f)
        {
            Begin(true);
            ApplyScale(scale);
            fingerBook.Play(tapFrames, tapFps);
            outline.gameObject.SetActive(false);
            arrow.gameObject.SetActive(true);
            endMarker.sprite = tapFrames != null && tapFrames.Length > 0 ? tapFrames[0] : null;
            endMarker.rectTransform.localScale = fingerBaseScale * scale;
            endMarker.gameObject.SetActive(true);
            Retarget(fromViewport, toViewport);
        }

        public void MoveTap(Vector2 viewport)
        {
            if (dragging) return;
            from = to = viewport;
            Place(finger.rectTransform, viewport);
            Place(outline.rectTransform, viewport);
        }

        public void Retarget(Vector2 fromViewport, Vector2 toViewport)
        {
            from = fromViewport;
            to = toViewport;
            var a = ViewportToScreen(from);
            var b = ViewportToScreen(to);
            var delta = b - a;
            var arrowRt = arrow.rectTransform;
            Place(arrowRt, (from + to) * 0.5f);
            arrowRt.localScale = Vector3.one;
            arrowRt.sizeDelta = new Vector2(delta.magnitude / CanvasScale(), TrailThicknessCanvas);
            arrowRt.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            Place(endMarker.rectTransform, to);
            Tick();
        }

        public void Hide()
        {
            IsShown = false;
            if (!gameObject.activeInHierarchy || FadeSeconds <= 0f) SetAlpha(0f);
        }

        private void Begin(bool drag)
        {
            EnsureBooks();
            dragging = drag;
            IsShown = true;
            clock = 0f;
            if (!gameObject.activeSelf) SetAlpha(0f);
            gameObject.SetActive(true);
            if (FadeSeconds <= 0f) SetAlpha(1f);
        }

        private static float FadeSeconds => FeelConfig.Current.tutorialSwitchSeconds;

        private void SetAlpha(float value)
        {
            alpha = Mathf.Clamp01(value);
            if (group != null) group.alpha = alpha;
            if (!IsShown && alpha <= 0f && gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void Update()
        {
            var seconds = FadeSeconds;
            var step = seconds > 0f ? Time.unscaledDeltaTime / seconds : 1f;
            SetAlpha(Mathf.MoveTowards(alpha, IsShown ? 1f : 0f, step));
            if (!gameObject.activeSelf) return;
            clock += Time.unscaledDeltaTime;
            Tick();
        }

        private void Tick()
        {
            if (!dragging)
            {
                TickTap();
                return;
            }
            var t = Mathf.Clamp01((clock % (DragSeconds + DragPauseSeconds)) / DragSeconds);
            Place(finger.rectTransform, Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
        }

        private void TickTap()
        {
            var pulse = 1f + TapPulse * Mathf.Sin(clock * TapPulseHz * Mathf.PI * 2f);
            finger.rectTransform.localScale = fingerBaseScale * (Scale * pulse);
            outline.rectTransform.localScale = fingerBaseScale * (Scale * pulse * OutlineGrow);
        }

        private float CanvasScale()
        {
            var canvas = finger.canvas != null ? finger.canvas.rootCanvas : null;
            return canvas != null && canvas.scaleFactor > 0.0001f ? canvas.scaleFactor : 1f;
        }

        private static Vector2 ViewportToScreen(Vector2 viewport) => new Vector2(viewport.x * Screen.width, viewport.y * Screen.height);

        private static Vector2 RectToScreen(RectTransform rt) => RectTransformUtility.WorldToScreenPoint(null, rt.position);

        private static void Place(RectTransform rt, Vector2 viewport)
        {
            rt.anchorMin = rt.anchorMax = viewport;
            rt.anchoredPosition = Vector2.zero;
        }
    }
}
