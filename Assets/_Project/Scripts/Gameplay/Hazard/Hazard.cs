using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Bẫy (tĩnh hoặc gắn trên <see cref="MovingHazard"/>): trigger, chạm cạnh/trên/dưới đều chết (DeathCause.Hazard).
    /// Dùng OnTriggerStay để player hồi sinh bất tử vẫn chết khi hết bất tử mà còn đứng trong bẫy.
    /// </summary>
    public class Hazard : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other) => Kill(other);

        private void OnTriggerStay2D(Collider2D other) => Kill(other);

        private static void Kill(Collider2D other)
        {
            var life = other.GetComponentInParent<PlayerLife>();
            if (life != null && !life.IsDead) life.Die(DeathCause.Hazard);
        }
    }
}
