using UnityEngine;

namespace Poinpy.UI
{
    public static class TutorialPanelPlacement
    {
        public const float ReferenceHeight = 1920f;
        public const float PanelInset = 16f;
        public const float MaxPanelHeight = 130f;
        public const float BottomMargin = 30f;
        public const float TopPixels = BottomMargin + MaxPanelHeight;
        public const float BottomEdge = BottomMargin / ReferenceHeight;
        public const float MaxHeightFraction = MaxPanelHeight / ReferenceHeight;
        public const float PanelXMin = 0.04f;
        public const float PanelXMax = 0.96f;
        public const float FadedAlpha = 0.3f;
        public const float FadeMargin = 0.004f;

        public static readonly Rect Strip = new Rect(PanelXMin, BottomEdge, PanelXMax - PanelXMin, MaxHeightFraction);

        public static Rect StripRect(float heightFraction = MaxHeightFraction)
        {
            var h = Mathf.Clamp(heightFraction, 0f, MaxHeightFraction);
            return new Rect(PanelXMin, BottomEdge, PanelXMax - PanelXMin, h);
        }

        public static float OverlapArea(Rect a, Rect b)
        {
            var w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            var h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        public static bool CoversPlayer(Rect strip, Rect? player) =>
            player.HasValue && OverlapArea(strip, player.Value) > FadeMargin * FadeMargin;

        public static bool CoversPlayer(Rect? player, float heightFraction = MaxHeightFraction) =>
            CoversPlayer(StripRect(heightFraction), player);

        public static float TargetAlpha(Rect? player, float heightFraction = MaxHeightFraction) =>
            CoversPlayer(player, heightFraction) ? FadedAlpha : 1f;

        public static Rect Around(Vector2 viewportPoint, Vector2 halfSize) =>
            new Rect(viewportPoint - halfSize, halfSize * 2f);
    }
}
