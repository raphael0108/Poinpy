using UnityEngine;

namespace Poinpy.Gameplay
{
    public sealed class WallBounceLanding
    {
        private bool armed;

        public void OnBounced() => armed = true;

        public void Reset() => armed = false;

        public bool TryStop(bool grounded, Vector2 velocity, out Vector2 result)
        {
            result = velocity;
            if (!armed || !grounded) return false;
            armed = false;
            result = new Vector2(0f, velocity.y);
            return true;
        }
    }
}
