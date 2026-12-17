using UnityEngine;

namespace Poinpy.UI
{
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

    public static class PopupFit
    {
        public static PopupFitResult Compute(float contentHeight, float header, float footer, float available)
        {
            var content = Mathf.Max(0f, contentHeight);
            var maxViewport = Mathf.Max(0f, available - header - footer);
            var viewport = Mathf.Min(content, maxViewport);
            return new PopupFitResult(header + viewport + footer, viewport, content > maxViewport + 0.5f);
        }
    }
}
