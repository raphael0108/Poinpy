using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Portal cuối ải: chạm lần đầu thì đổi sprite sang Active và báo <see cref="GameEvents.PortalReached"/>.</summary>
    public class Portal : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite activeSprite;

        public bool Reached { get; private set; }

        /// <summary>Tâm hình Portal (thế giới) – nơi hạt xoáy và hút player.</summary>
        public Vector3 Center => spriteRenderer != null ? spriteRenderer.bounds.center : transform.position;

        public void Configure(Sprite idle, Sprite active)
        {
            idleSprite = idle;
            activeSprite = active;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null && idle != null) spriteRenderer.sprite = idle;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Reached) return;
            var life = other.GetComponentInParent<PlayerLife>();
            if (life == null || life.IsDead) return;

            Reached = true;
            if (spriteRenderer != null && activeSprite != null) spriteRenderer.sprite = activeSprite;
            GameEvents.RaisePortalReached();
        }
    }
}
