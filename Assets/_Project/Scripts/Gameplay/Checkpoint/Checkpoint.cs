using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Checkpoint: chạm lần đầu thì kích hoạt, đổi sprite, báo điểm hồi sinh mới.</summary>
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite inactiveSprite;
        [SerializeField] private Sprite activeSprite;
        [Tooltip("Điểm hồi sinh so với vị trí checkpoint.")]
        [SerializeField] private Vector3 respawnOffset = new Vector3(0f, 0.1f, 0f);

        public bool IsActive { get; private set; }
        public Vector3 RespawnPoint => transform.position + respawnOffset;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null && inactiveSprite != null) spriteRenderer.sprite = inactiveSprite;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsActive) return;
            var life = other.GetComponentInParent<PlayerLife>();
            if (life == null || life.IsDead) return;

            IsActive = true;
            if (spriteRenderer != null && activeSprite != null) spriteRenderer.sprite = activeSprite;
            GameEvents.RaiseCheckpointActivated(RespawnPoint);
        }
    }
}
