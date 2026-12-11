using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Nảy tường: đảo vận tốc ngang × hệ số, giữ vận tốc dọc.</summary>
    public static class WallBounce
    {
        private const float MinIntoWallSpeed = 0.01f;

        /// <param name="preVelocity">Vận tốc trước va chạm (solver đã triệt tiêu thành phần ngang sau va chạm).</param>
        /// <param name="wallNormalX">Thành phần x của pháp tuyến, hướng từ tường về phía player.</param>
        /// <param name="currentVelocityY">Vận tốc dọc hiện tại, giữ nguyên.</param>
        /// <returns>false nếu player không đang lao vào tường (không nảy).</returns>
        public static bool TryReflect(Vector2 preVelocity, float wallNormalX, float currentVelocityY, float factor, out Vector2 result)
        {
            result = new Vector2(preVelocity.x, currentVelocityY);
            if (preVelocity.x * wallNormalX > -MinIntoWallSpeed) return false;
            result = new Vector2(-preVelocity.x * factor, currentVelocityY);
            return true;
        }
    }
}
