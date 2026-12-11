using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Kết quả <see cref="PopupFit.Compute"/>.</summary>
    public readonly struct PopupFitResult
    {
        public readonly float CardHeight;
        public readonly float ViewportHeight;
        public readonly bool Scrollable;

        public PopupFitResult(float cardHeight, float viewportHeight, bool scrollable)
        {
            CardHeight = cardHeight;
            ViewportHeight = viewportHeight;
            Scrollable = scrollable;
        }
    }

    /// <summary>Tính cỡ popup có vùng cuộn (thuần): thẻ = đầu + vùng nhìn + chân, không cao quá <c>available</c>; nội dung dài hơn vùng nhìn thì cho cuộn.</summary>
    public static class PopupFit
    {
        /// <param name="contentHeight">Chiều cao toàn bộ các hàng.</param>
        /// <param name="header">Phần cố định phía trên vùng cuộn (đệm + tiêu đề).</param>
        /// <param name="footer">Phần cố định phía dưới (nút Đóng + đệm).</param>
        /// <param name="available">Chiều cao tối đa của thẻ trên màn.</param>
        public static PopupFitResult Compute(float contentHeight, float header, float footer, float available)
        {
            var content = Mathf.Max(0f, contentHeight);
            var maxViewport = Mathf.Max(0f, available - header - footer);
            var viewport = Mathf.Min(content, maxViewport);
            return new PopupFitResult(header + viewport + footer, viewport, content > maxViewport + 0.5f);
        }
    }
}
