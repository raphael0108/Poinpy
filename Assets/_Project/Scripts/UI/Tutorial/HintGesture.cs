using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Gợi ý thao tác bằng art của gói Tutorial (không có bàn tay): <b>Tap</b> = vòng chạm (TUT_Tap) co giãn tại một điểm;
    /// <b>Drag</b> = vòng chạm trượt từ A tới B (hướng ngón tay kéo) + mũi tên TUT_Drag quay theo hướng đó. Toạ độ viewport (0..1);
    /// đặt bằng anchor trên một RectTransform phủ kín màn nên không cần biết tỉ lệ màn. Chạy theo thời gian thật.
    /// </summary>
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

        public bool IsShown { get; private set; }
        public bool IsTap => IsShown && !dragging;
        public bool IsDrag => IsShown && dragging;

        private void Awake() => EnsureBooks();

        private void EnsureBooks()
        {
            if (fingerBook == null) fingerBook = Book(finger);
            if (arrowBook == null) arrowBook = Book(arrow);
        }

        private static UiSpriteFlipbook Book(Image image)
        {
            var book = image.GetComponent<UiSpriteFlipbook>();
            return book != null ? book : image.gameObject.AddComponent<UiSpriteFlipbook>();
        }

        public void ShowTap(Vector2 viewport)
        {
            Begin(false);
            from = to = viewport;
            arrow.gameObject.SetActive(false);
            fingerBook.Play(tapFrames, tapFps);
            Place(finger.rectTransform, viewport);
        }

        public void ShowDrag(Vector2 fromViewport, Vector2 toViewport)
        {
            Begin(true);
            from = fromViewport;
            to = toViewport;
            fingerBook.Play(tapFrames, tapFps);
            arrowBook.Play(dragFrames, dragFps);
            arrow.gameObject.SetActive(true);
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
