using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class HintGesture : MonoBehaviour
    {
        public const float DragSeconds = 1.2f;
        public const float DragPauseSeconds = 0.5f;

        [SerializeField] private Image finger;
        [SerializeField] private Image arrow;
        [SerializeField] private Sprite[] tapFrames;
        [SerializeField] private Sprite[] dragFrames;
        [SerializeField] private float tapFps = 8f;
        [SerializeField] private float dragFps = 10f;

        private UiSpriteFlipbook fingerBook;
        private UiSpriteFlipbook arrowBook;
        private bool dragging;
        private Vector2 from;
        private Vector2 to;
        private float clock;
        private Vector3 fingerBaseScale = Vector3.one;
        private Vector3 arrowBaseScale = Vector3.one;
        private bool scalesCaptured;

        public Vector2 From => from;
        public float Scale { get; private set; } = 1f;
        public bool IsShown { get; private set; }
        public bool IsTap => IsShown && !dragging;
        public bool IsDrag => IsShown && dragging;

        private void Awake() => EnsureBooks();

        private void EnsureBooks()
        {
            if (fingerBook == null) fingerBook = Book(finger);
            if (arrowBook == null) arrowBook = Book(arrow);
            if (scalesCaptured) return;
            scalesCaptured = true;
            fingerBaseScale = finger.rectTransform.localScale;
            arrowBaseScale = arrow.rectTransform.localScale;
        }

        private void ApplyScale(float scale)
        {
            Scale = scale;
            finger.rectTransform.localScale = fingerBaseScale * scale;
            arrow.rectTransform.localScale = arrowBaseScale * scale;
        }

        private static UiSpriteFlipbook Book(Image image)
        {
            var book = image.GetComponent<UiSpriteFlipbook>();
            return book != null ? book : image.gameObject.AddComponent<UiSpriteFlipbook>();
        }

        public void ShowTap(Vector2 viewport)
        {
            Begin(false);
            ApplyScale(1f);
            from = to = viewport;
            arrow.gameObject.SetActive(false);
            fingerBook.Play(tapFrames, tapFps);
            Place(finger.rectTransform, viewport);
        }

        public void ShowDrag(Vector2 fromViewport, Vector2 toViewport, float scale = 1f)
        {
            Begin(true);
            ApplyScale(scale);
            fingerBook.Play(tapFrames, tapFps);
            arrowBook.Play(dragFrames, dragFps);
            arrow.gameObject.SetActive(true);
            Retarget(fromViewport, toViewport);
        }

        public void Retarget(Vector2 fromViewport, Vector2 toViewport)
        {
            from = fromViewport;
            to = toViewport;
            Place(arrow.rectTransform, (from + to) * 0.5f);
            var delta = new Vector2((to.x - from.x) * Screen.width, (to.y - from.y) * Screen.height);
            arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            Tick();
        }

        public void Hide()
        {
            IsShown = false;
            gameObject.SetActive(false);
        }

        private void Begin(bool drag)
        {
            EnsureBooks();
            dragging = drag;
            IsShown = true;
            clock = 0f;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!IsShown) return;
            clock += Time.unscaledDeltaTime;
            Tick();
        }

        private void Tick()
        {
            if (!dragging) return;
            var t = Mathf.Clamp01((clock % (DragSeconds + DragPauseSeconds)) / DragSeconds);
            Place(finger.rectTransform, Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
        }

        private static void Place(RectTransform rt, Vector2 viewport)
        {
            rt.anchorMin = rt.anchorMax = viewport;
            rt.anchoredPosition = Vector2.zero;
        }
    }
}
