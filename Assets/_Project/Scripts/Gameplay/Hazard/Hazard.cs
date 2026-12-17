using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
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
