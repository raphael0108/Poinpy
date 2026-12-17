using UnityEngine;

namespace Poinpy.UI
{
    public enum PanelSlot { Bottom, Top }

    /// <summary>
    /// Chọn chỗ đặt khung hướng dẫn (thuần, test được): hai khe cố định NẰM NGOÀI vùng HUD (xu/điểm/nhãn ải/combo ở trên, lượt phóng ở dưới),
    /// chọn khe ít chồng lên player + vùng highlight nhất. Mặc định khe dưới (nửa dưới màn); chỉ đổi khi khe kia tốt hơn rõ rệt (chống nhấp nháy).
    /// Mọi Rect ở toạ độ viewport (0..1, gốc dưới-trái).
    /// </summary>
    public static class TutorialPanelPlacement
    {
        // HUD trên cùng kết thúc ≈ 0.75 (hàng xu/điểm + nhãn ải + combo); HUD dưới (lượt phóng + buff) kết thúc ≈ 0.13.
        public static readonly Rect BottomSlot = new Rect(0.04f, 0.15f, 0.92f, 0.16f);
        public static readonly Rect TopSlot = new Rect(0.04f, 0.57f, 0.92f, 0.16f);
        /// <summary>Canvas tham chiếu (UiFactory): 1080×1920; kích thước khung tính theo đơn vị này.</summary>
        public const float ReferenceHeight = 1920f;
        public static readonly Vector2 PanelSize = new Vector2(960f, 300f);
        /// <summary>Khung giãn ngang theo anchor (cùng bề ngang với khe) thay vì rộng cố định; <see cref="PanelSize"/>.y là chiều cao.</summary>
        public const float PanelXMin = 0.04f;
        public const float PanelXMax = 0.96f;
        /// <summary>Phải tốt hơn khe hiện tại ít nhất chừng này (diện tích chồng, viewport²) mới đổi.</summary>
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

        /// <summary>Player (viewport) + nửa kích thước đệm quanh nó; player bay nên chừa rộng hơn thân thật.</summary>
        public static Rect Around(Vector2 viewportPoint, Vector2 halfSize) =>
            new Rect(viewportPoint - halfSize, halfSize * 2f);
    }
}
