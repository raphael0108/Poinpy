using System;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Hình học thuần của boss bất tử: kích thước theo bề ngang màn, neo dưới hàng HUD, đung đưa ngang,
    /// khoảng trống phía trên Portal và độ dày skill theo tiến độ độ cao. Không phụ thuộc Unity.
    /// </summary>
    public static class BossLayout
    {
        /// <summary>Bề rộng boss = tỷ lệ × bề ngang giữa hai tường.</summary>
        public static float Width(float levelWidth, float widthRatio) => levelWidth * widthRatio;

        /// <summary>Hệ số phóng prefab (rộng <paramref name="prefabWidth"/>) tới bề rộng đích.</summary>
        public static float Scale(float prefabWidth, float targetWidth) => prefabWidth <= 0f ? 1f : targetWidth / prefabWidth;

        /// <summary>Phần trên cùng của khung nhìn dành cho hàng HUD (u).</summary>
        public static float HudReserve(float viewHeight, float hudRatio) => viewHeight * hudRatio;

        /// <summary>Tâm Y của boss: đỉnh boss nằm ngay dưới hàng HUD.</summary>
        public static float AnchorY(float cameraY, float viewHeight, float hudRatio, float bossHeight) =>
            cameraY + viewHeight * 0.5f - HudReserve(viewHeight, hudRatio) - bossHeight * 0.5f;

        /// <summary>Khoảng từ Portal tới mép trên camera ở ải Boss: HUD + boss + khoảng trống Portal–đáy boss.</summary>
        public static float TopAbovePortal(float viewHeight, float hudRatio, float bossHeight, float portalClearance) =>
            HudReserve(viewHeight, hudRatio) + bossHeight + portalClearance;

        /// <summary>
        /// Độ lệch ngang nhẹ qua lại; mép boss luôn cách mép trong tường ≥ <paramref name="wallMargin"/>.
        /// <paramref name="innerWidth"/> = bề ngang lòng màn giữa hai tường (không tính bề dày tường).
        /// </summary>
        public static float SwayX(float centerX, float innerWidth, float bossWidth, float wallMargin, float range, float speed, float time) =>
            centerX + SwayHalfRange(innerWidth, bossWidth, wallMargin, range) * (float)Math.Sin(time * speed);

        /// <summary>Biên độ đung đưa tối đa quanh tâm (u).</summary>
        public static float SwayHalfRange(float innerWidth, float bossWidth, float wallMargin, float range) =>
            Math.Max(0f, (innerWidth - bossWidth) * 0.5f - Math.Max(0f, wallMargin)) * Math.Min(1f, Math.Max(0f, range));

        /// <summary>
        /// Y camera thấp nhất để đáy boss (neo dưới HUD) cao hơn đỉnh đầu player ≥ <paramref name="minGap"/>.
        /// Camera đang thấp hơn mức này thì phải đẩy camera (và boss theo) lên ngay.
        /// </summary>
        public static float MinCameraYForGap(float playerTopY, float minGap, float viewHeight, float hudRatio, float bossHeight) =>
            playerTopY + Math.Max(0f, minGap) + bossHeight + HudReserve(viewHeight, hudRatio) - viewHeight * 0.5f;

        /// <summary>Đáy boss khi camera ở <paramref name="cameraY"/>.</summary>
        public static float BottomY(float cameraY, float viewHeight, float hudRatio, float bossHeight) =>
            AnchorY(cameraY, viewHeight, hudRatio, bossHeight) - bossHeight * 0.5f;

        /// <summary>Số lượng skill tại tiến độ 0..1: tăng tối đa <paramref name="bonus"/> (0.5 = +50%) ở đỉnh ải, tối thiểu 1, chặn <paramref name="cap"/>.</summary>
        public static int Scale(int baseCount, float progress, float bonus, int cap)
        {
            var p = Math.Min(1f, Math.Max(0f, progress));
            var n = (int)(baseCount * (1f + Math.Max(0f, bonus) * p) + 0.5f);
            return Math.Max(1, Math.Min(cap, n));
        }
    }
}
