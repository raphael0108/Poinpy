using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Vùng chết vô hình (vực): player chạm vào = chết ngay.</summary>
    public class KillZone : MonoBehaviour
    {
        [SerializeField] private DeathCause cause = DeathCause.Fall;

        private void OnTriggerEnter2D(Collider2D other) => Kill(other);

        private void OnTriggerStay2D(Collider2D other) => Kill(other);

        private void Kill(Collider2D other)
        {
            var life = other.GetComponentInParent<PlayerLife>();
            if (life != null) life.Die(cause);
        }
    }
}
