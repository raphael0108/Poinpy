using UnityEngine;

namespace Poinpy.UI
{
    public enum PanelSlot { Bottom, Top }

    public static class TutorialPanelPlacement
    {
        public const float ReferenceHeight = 1920f;
        public const float PanelInset = 45f;
        public const float MaxPanelHeight = 360f;
        public const float BottomEdge = 0.05f;
        public const float TopEdge = 0.74f;
        public const float MaxHeightFraction = MaxPanelHeight / ReferenceHeight;

        public static readonly Rect BottomSlot = new Rect(0.04f, BottomEdge, 0.92f, MaxHeightFraction);
        public static readonly Rect TopSlot = new Rect(0.04f, TopEdge - MaxHeightFraction, 0.92f, MaxHeightFraction);
        public const float PanelXMin = 0.04f;
        public const float PanelXMax = 0.96f;
        public const float SwitchMargin = 0.004f;
        private const float PlayerWeight = 3f;
        private const float HighlightWeight = 2f;

        public static Rect SlotRect(PanelSlot slot, float heightFraction = MaxHeightFraction)
        {
            var h = Mathf.Clamp(heightFraction, 0f, MaxHeightFraction);
            return slot == PanelSlot.Bottom
                ? new Rect(PanelXMin, BottomEdge, PanelXMax - PanelXMin, h)
                : new Rect(PanelXMin, TopEdge - h, PanelXMax - PanelXMin, h);
        }

        public static float OverlapArea(Rect a, Rect b)
        {
            var w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            var h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        public static float Cost(PanelSlot slot, Rect? player, Rect? highlight, float heightFraction = MaxHeightFraction)
        {
            var rect = SlotRect(slot, heightFraction);
            var cost = 0f;
            if (player.HasValue) cost += PlayerWeight * OverlapArea(rect, player.Value);
            if (highlight.HasValue) cost += HighlightWeight * OverlapArea(rect, highlight.Value);
            return cost;
        }

        public static PanelSlot Choose(PanelSlot current, Rect? player, Rect? highlight, float heightFraction = MaxHeightFraction)
        {
            var other = current == PanelSlot.Bottom ? PanelSlot.Top : PanelSlot.Bottom;
            return Cost(other, player, highlight, heightFraction) + SwitchMargin < Cost(current, player, highlight, heightFraction) ? other : current;
        }

        public static Rect Around(Vector2 viewportPoint, Vector2 halfSize) =>
            new Rect(viewportPoint - halfSize, halfSize * 2f);
    }
}
