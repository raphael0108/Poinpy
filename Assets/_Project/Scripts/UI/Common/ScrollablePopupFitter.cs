using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class ScrollablePopupFitter : MonoBehaviour
    {
        [SerializeField] private RectTransform card;
        [SerializeField] private RectTransform viewport;
        [SerializeField] private RectTransform content;
        [SerializeField] private ScrollRect scroll;
        [Tooltip("Phần cố định phía trên vùng cuộn (đệm + tiêu đề).")]
        [SerializeField] private float header = 180f;
        [Tooltip("Phần cố định phía dưới (nút Đóng + đệm).")]
        [SerializeField] private float footer = 210f;
        [Range(0.5f, 1f)] [SerializeField] private float maxScreenFraction = 0.92f;

        private Vector2 lastCanvasSize;

        public PopupFitResult Last { get; private set; }
        public RectTransform Card => card;
        public RectTransform Content => content;
        public ScrollRect Scroll => scroll;

        private float lastPreferred = -1f;

        private void OnEnable()
        {
            lastPreferred = -1f;
            Refit();
        }

        private void LateUpdate()
        {
            if (!NeedsRefit()) return;
            Refit();
        }

        private bool NeedsRefit()
        {
            if (CanvasSize() != lastCanvasSize) return true;
            if (Mathf.Abs(PreferredContentHeight() - lastPreferred) > 0.5f) return true;
            return Mathf.Abs(viewport.rect.height - Last.ViewportHeight) > 0.5f;
        }

        private float PreferredContentHeight()
        {
            var group = content.GetComponent<VerticalLayoutGroup>();
            if (group == null) return LayoutUtility.GetPreferredHeight(content);
            var total = (float)group.padding.vertical;
            var count = 0;
            foreach (RectTransform row in content)
            {
                if (!row.gameObject.activeSelf) continue;
                total += row.rect.height;
                count++;
            }
            return total + (count > 1 ? group.spacing * (count - 1) : 0f);
        }

        private Vector2 CanvasSize()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return Vector2.zero;
            return ((RectTransform)canvas.rootCanvas.transform).rect.size;
        }

        public void Refit()
        {
            Canvas.ForceUpdateCanvases();
            var size = CanvasSize();
            lastCanvasSize = size;
            if (size.y > 0f) Fit(size.y);
        }

        public PopupFitResult Fit(float canvasHeight)
        {
            lastPreferred = PreferredContentHeight();
            content.sizeDelta = new Vector2(content.sizeDelta.x, lastPreferred);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            Last = PopupFit.Compute(lastPreferred, header, footer, canvasHeight * maxScreenFraction);
            card.sizeDelta = new Vector2(card.sizeDelta.x, Last.CardHeight);
            viewport.sizeDelta = new Vector2(viewport.sizeDelta.x, Last.ViewportHeight);
            scroll.vertical = Last.Scrollable;
            if (!Last.Scrollable) content.anchoredPosition = Vector2.zero;
            return Last;
        }
    }
}
