using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class WallBounce
    {
        private const float MinIntoWallSpeed = 0.01f;

        public static bool TryReflect(Vector2 preVelocity, float wallNormalX, float currentVelocityY, float factor, out Vector2 result)
        {
            result = new Vector2(preVelocity.x, currentVelocityY);
            if (preVelocity.x * wallNormalX > -MinIntoWallSpeed) return false;
            result = new Vector2(-preVelocity.x * factor, currentVelocityY);
            return true;
        }
    }
}
