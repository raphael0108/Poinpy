using UnityEngine;

namespace Poinpy.UI
{
    public enum PanelSlot { Bottom, Top }

    public static class TutorialPanelPlacement
    {
        public static readonly Rect BottomSlot = new Rect(0.04f, 0.05f, 0.92f, 0.16f);
        public static readonly Rect TopSlot = new Rect(0.04f, 0.57f, 0.92f, 0.16f);
        public const float ReferenceHeight = 1920f;
        public static readonly Vector2 PanelSize = new Vector2(960f, 300f);
        public const float PanelXMin = 0.04f;
        public const float PanelXMax = 0.96f;
        public const float SwitchMargin = 0.004f;
        private const float PlayerWeight = 3f;
        private const float HighlightWeight = 2f;

        public static Rect SlotRect(PanelSlot slot) => slot == PanelSlot.Bottom ? BottomSlot : TopSlot;

        public static float OverlapArea(Rect a, Rect b)
        {
            var w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            var h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        public static float Cost(PanelSlot slot, Rect? player, Rect? highlight)
        {
            var rect = SlotRect(slot);
            var cost = 0f;
            if (player.HasValue) cost += PlayerWeight * OverlapArea(rect, player.Value);
            if (highlight.HasValue) cost += HighlightWeight * OverlapArea(rect, highlight.Value);
            return cost;
        }

        public static PanelSlot Choose(PanelSlot current, Rect? player, Rect? highlight)
        {
            var other = current == PanelSlot.Bottom ? PanelSlot.Top : PanelSlot.Bottom;
            return Cost(other, player, highlight) + SwitchMargin < Cost(current, player, highlight) ? other : current;
        }

        public static Rect Around(Vector2 viewportPoint, Vector2 halfSize) =>
            new Rect(viewportPoint - halfSize, halfSize * 2f);
    }
}
