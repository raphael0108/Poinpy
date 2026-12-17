using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    public class StationaryEnemy : EnemyBase
    {
        private static readonly int Idle = Animator.StringToHash("Idle");

        private float bobPhase;
        private bool restedAfterDeath;

        public override EnemyBehavior Behavior => EnemyBehavior.Stationary;

        protected override void Awake()
        {
            base.Awake();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.freezeRotation = true;
        }

        private void Start()
        {
            bobPhase = Random.value;
            if (animator != null) animator.Play(Idle, 0, bobPhase);
        }

        private void Update()
        {
            if (spriteRenderer == null) return;
            if (IsDead)
            {
                if (!restedAfterDeath)
                {
                    spriteRenderer.transform.localScale = Vector3.one;
                    restedAfterDeath = true;
                }
                return;
            }
            var feel = FeelConfig.Current;
            bobPhase += Time.deltaTime / Mathf.Max(0.05f, feel.stationaryBobSeconds);
            spriteRenderer.transform.localScale = BobScale(bobPhase, feel.stationaryBobAmount);
        }

        public static Vector3 BobScale(float phase, float amount)
        {
            var s = Mathf.Sin(phase * Mathf.PI * 2f) * amount;
            return new Vector3(1f - s * 0.5f, 1f + s, 1f);
        }
    }
}
