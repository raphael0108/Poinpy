using System;

namespace Poinpy.Gameplay
{
    public static class BossLayout
    {
        public static float Width(float levelWidth, float widthRatio) => levelWidth * widthRatio;

        public static float Scale(float prefabWidth, float targetWidth) => prefabWidth <= 0f ? 1f : targetWidth / prefabWidth;

        public static float HudReserve(float viewHeight, float hudRatio) => viewHeight * hudRatio;

        public static float AnchorY(float cameraY, float viewHeight, float hudRatio, float bossHeight) =>
            cameraY + viewHeight * 0.5f - HudReserve(viewHeight, hudRatio) - bossHeight * 0.5f;

        public static float TopAbovePortal(float viewHeight, float hudRatio, float bossHeight, float portalClearance) =>
            HudReserve(viewHeight, hudRatio) + bossHeight + portalClearance;

        public static float SwayX(float centerX, float innerWidth, float bossWidth, float wallMargin, float range, float speed, float time) =>
            centerX + SwayHalfRange(innerWidth, bossWidth, wallMargin, range) * (float)Math.Sin(time * speed);

        public static float SwayHalfRange(float innerWidth, float bossWidth, float wallMargin, float range) =>
            Math.Max(0f, (innerWidth - bossWidth) * 0.5f - Math.Max(0f, wallMargin)) * Math.Min(1f, Math.Max(0f, range));

        public static float MinCameraYForGap(float playerTopY, float minGap, float viewHeight, float hudRatio, float bossHeight) =>
            playerTopY + Math.Max(0f, minGap) + bossHeight + HudReserve(viewHeight, hudRatio) - viewHeight * 0.5f;

        public static float BottomY(float cameraY, float viewHeight, float hudRatio, float bossHeight) =>
            AnchorY(cameraY, viewHeight, hudRatio, bossHeight) - bossHeight * 0.5f;

        public static int Scale(int baseCount, float progress, float bonus, int cap)
        {
            var p = Math.Min(1f, Math.Max(0f, progress));
            var n = (int)(baseCount * (1f + Math.Max(0f, bonus) * p) + 0.5f);
            return Math.Max(1, Math.Min(cap, n));
        }
    }
}
