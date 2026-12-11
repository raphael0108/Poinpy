using System.Collections;
using System.Linq;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Phần chung của quái thường: bị đáp từ trên thì <see cref="Kill"/> (tắt va chạm, Hurt → Die rồi huỷ).
    /// <see cref="PlayerStomp"/> chỉ biết lớp này.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EnemyBase : MonoBehaviour
    {
        private const float DefaultClipSeconds = 0.3f;

        private static readonly int Hurt = Animator.StringToHash("Hurt");
        private static readonly int Die = Animator.StringToHash("Die");

        [SerializeField] protected Collider2D bodyCollider;
        [SerializeField] protected Animator animator;
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected bool spriteFacesRight = true;

        protected Rigidbody2D rb;

        public bool IsDead { get; private set; }

        /// <summary>Hành vi để sinh map biết (xem <see cref="EnemyBehavior"/>).</summary>
        public virtual EnemyBehavior Behavior => EnemyBehavior.Patrol;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        protected void Face(int direction)
        {
            if (spriteRenderer == null) return;
            spriteRenderer.flipX = spriteFacesRight ? direction < 0 : direction > 0;
        }

        public void Kill()
        {
            if (IsDead) return;
            IsDead = true;
            if (bodyCollider != null) bodyCollider.enabled = false;
            rb.velocity = Vector2.zero;
            rb.simulated = false;
            StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            if (animator == null)
            {
                Destroy(gameObject);
                yield break;
            }

            animator.Play(Hurt, 0, 0f);
            yield return new WaitForSeconds(ClipLength("_Hurt"));
            animator.Play(Die, 0, 0f);
            yield return new WaitForSeconds(ClipLength("_Die"));
            Destroy(gameObject);
        }

        private float ClipLength(string nameFragment)
        {
            var controller = animator.runtimeAnimatorController;
            if (controller == null) return DefaultClipSeconds;
            var clip = controller.animationClips.FirstOrDefault(c => c != null && c.name.Contains(nameFragment));
            return clip != null ? clip.length : DefaultClipSeconds;
        }
    }
}
