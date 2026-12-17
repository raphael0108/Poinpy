using System;
using System.Collections;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerLife : MonoBehaviour
    {
        private const float BlinkInterval = 0.1f;
        private const float BlinkAlpha = 0.35f;

        [SerializeField] private SpriteRenderer spriteRenderer;

        private Rigidbody2D rb;
        private Coroutine invulnerableRoutine;

        public bool IsDead { get; private set; }
        public bool IsInvulnerable { get; private set; }
        public bool IsPortalProtected { get; private set; }
        public DeathCause LastCause { get; private set; }

        public IDeathGuard DeathGuard { get; set; }

        public event Action<DeathCause> Died;
        public event Action Respawned;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }

        public bool Die(DeathCause cause)
        {
            if (IsDead || IsPortalProtected) return false;
            if (IsInvulnerable && cause != DeathCause.Fall && cause != DeathCause.TimeUp) return false;
            if (DeathGuard != null && DeathGuard.TryBlock(cause)) return false;

            IsDead = true;
            LastCause = cause;
            rb.velocity = Vector2.zero;
            rb.simulated = false;
            Died?.Invoke(cause);
            GameEvents.RaisePlayerDied(cause);
            return true;
        }

        public void RespawnAt(Vector3 position, float invulnerableSeconds)
        {
            transform.position = position;
            rb.position = position;
            rb.velocity = Vector2.zero;
            rb.simulated = true;
            IsDead = false;
            Respawned?.Invoke();
            GameEvents.RaisePlayerRespawned();
            SetInvulnerable(invulnerableSeconds);
        }

        public void ResetForStage(Vector3 position)
        {
            if (invulnerableRoutine != null) StopCoroutine(invulnerableRoutine);
            invulnerableRoutine = null;
            EndInvulnerable();
            transform.position = position;
            rb.position = position;
            rb.velocity = Vector2.zero;
            rb.simulated = true;
            IsDead = false;
        }

        public void Freeze()
        {
            IsPortalProtected = true;
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }

        public void EndPortalProtection() => IsPortalProtected = false;

        public void SetInvulnerable(float seconds)
        {
            if (invulnerableRoutine != null) StopCoroutine(invulnerableRoutine);
            invulnerableRoutine = seconds > 0f ? StartCoroutine(InvulnerableRoutine(seconds)) : null;
            if (seconds <= 0f) EndInvulnerable();
        }

        private IEnumerator InvulnerableRoutine(float seconds)
        {
            IsInvulnerable = true;
            var end = Time.time + seconds;
            var visible = true;
            while (Time.time < end)
            {
                visible = !visible;
                SetAlpha(visible ? 1f : BlinkAlpha);
                yield return new WaitForSeconds(BlinkInterval);
            }
            EndInvulnerable();
            invulnerableRoutine = null;
        }

        private void EndInvulnerable()
        {
            IsInvulnerable = false;
            SetAlpha(1f);
        }

        private void SetAlpha(float a)
        {
            if (spriteRenderer == null) return;
            var c = spriteRenderer.color;
            c.a = a;
            spriteRenderer.color = c;
        }
    }
}
