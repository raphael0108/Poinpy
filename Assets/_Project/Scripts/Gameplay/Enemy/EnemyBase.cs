using System.Collections;
using System.Linq;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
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
        [Tooltip("Loại quái (tên prefab, vd \"Slime\") – dùng cho cảnh báo \"!\" và dòng lần đầu gặp.")]
        [SerializeField] private string kindId;

        protected Rigidbody2D rb;

        public bool IsDead { get; private set; }

        public string KindId => kindId;

        public virtual EnemyBehavior Behavior => EnemyBehavior.Patrol;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        protected virtual void OnEnable() => EnemyRegistry.Register(this);

        protected virtual void OnDisable() => EnemyRegistry.Unregister(this);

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
