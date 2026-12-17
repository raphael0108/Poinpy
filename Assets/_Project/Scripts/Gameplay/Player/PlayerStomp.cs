using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerLife), typeof(PlayerLauncher))]
    public class PlayerStomp : MonoBehaviour
    {
        private Rigidbody2D rb;
        private PlayerLife life;
        private PlayerLauncher launcher;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            life = GetComponent<PlayerLife>();
            launcher = GetComponent<PlayerLauncher>();
        }

        private void OnCollisionEnter2D(Collision2D collision) => Resolve(collision);

        private void OnCollisionStay2D(Collision2D collision) => Resolve(collision);

        private void Resolve(Collision2D collision)
        {
            if (life.IsDead) return;
            var boss = collision.collider.GetComponentInParent<BossController>();
            if (boss != null)
            {
                ResolveBoss(boss);
                return;
            }
            var enemy = collision.collider.GetComponentInParent<EnemyBase>();
            if (enemy == null || enemy.IsDead) return;

            var balance = GameContext.Balance;
            var threshold = balance != null ? balance.stompNormalThreshold : 0.5f;

            if (IsFromAbove(collision, threshold))
            {
                var enemyPos = enemy.transform.position;
                enemy.Kill();
                BounceOff();
                launcher.ApplyRefill(RefillSource.Stomp);
                GameEvents.RaiseEnemyKilled(enemyPos);
            }
            else
            {
                life.Die(DeathCause.Enemy);
            }
        }

        private void ResolveBoss(BossController boss)
        {
            life.Die(DeathCause.Enemy);
        }

        private void BounceOff()
        {
            var balance = GameContext.Balance;
            var dive = GetComponent<PlayerDive>();
            if (dive != null) dive.EndDive();
            var v = rb.velocity;
            v.y = balance != null ? balance.stompBounceVelocity : 6f;
            rb.velocity = v;
        }

        private bool IsFromAbove(Collision2D collision, float threshold)
        {
            var center = (Vector2)rb.worldCenterOfMass;
            for (var i = 0; i < collision.contactCount; i++)
            {
                var c = collision.GetContact(i);
                var n = c.normal;
                if (Vector2.Dot(n, center - c.point) < 0f) n = -n;
                if (n.y > threshold) return true;
            }
            return false;
        }
    }
}
