using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Một bước hút: vật trong bán kính bay thẳng về phía target với tốc độ cố định, không vượt qua target. Thuần để test.</summary>
    public static class MagnetMath
    {
        public static Vector2 Step(Vector2 position, Vector2 target, float radius, float speed, float deltaTime)
        {
            if (radius <= 0f || speed <= 0f) return position;
            var offset = target - position;
            if (offset.sqrMagnitude > radius * radius) return position;
            return Vector2.MoveTowards(position, target, speed * deltaTime);
        }
    }
}
