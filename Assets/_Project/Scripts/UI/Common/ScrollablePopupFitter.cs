using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Giữ popup nhiều hàng (Cài đặt) nằm gọn trong màn ở mọi tỉ lệ/ngôn ngữ: thẻ cao vừa nội dung nhưng không quá
    /// <see cref="maxScreenFraction"/> chiều cao canvas; nội dung dài hơn thì vùng giữa cuộn được (tiêu đề + nút Đóng đứng yên).
    /// Chạy khi mở và khi canvas đổi kích thước (xoay màn hình, đổi tỉ lệ).
    /// </summary>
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

        // Lần kích hoạt đầu, OnEnable của popup chạy TRƯỚC OnEnable của các hàng con (chữ localize, kit sprite, canvas chưa
        // có cỡ) nên số đo lúc đó có thể sai (vùng cuộn co về ~0). Tự đo lại mỗi frame: đổi cỡ canvas, đổi chiều cao nội dung,
        // hoặc vùng nhìn lệch so với kết quả đã tính → tính lại. Khi ổn định thì chỉ tốn một phép đo nhẹ.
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

        /// <summary>
        /// Chiều cao nội dung tính thẳng từ các hàng đang hiện (đệm + chiều cao hàng + khe của VerticalLayoutGroup). Không hỏi hệ thống layout:
        /// ở lần kích hoạt đầu nó chưa chạy nên trả 0 / giữ giá trị mặc định 100px (lỗi thật đã gặp).
        /// </summary>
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

        /// <summary>Tính lại theo canvas hiện tại.</summary>
        public void Refit()
        {
            Canvas.ForceUpdateCanvases(); // canvas + CanvasScaler có cỡ thật trước khi đo
            var size = CanvasSize();
            lastCanvasSize = size;
            if (size.y > 0f) Fit(size.y);
        }

        /// <summary>Tính lại với chiều cao canvas cho trước (test các tỉ lệ màn).</summary>
        public PopupFitResult Fit(float canvasHeight)
        {
            lastPreferred = PreferredContentHeight();
            content.sizeDelta = new Vector2(content.sizeDelta.x, lastPreferred); // đừng chờ ContentSizeFitter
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
