using System;
using System.Collections;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Sống/chết của player: không có máu, mọi đòn là chết ngay. Hồi sinh có N giây bất tử
    /// nhấp nháy. Bất tử không chặn rơi vực và hết giờ. Khiên (<see cref="IDeathGuard"/>) chặn chết do trúng đòn.
    /// </summary>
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
        /// <summary>
        /// Từ lúc chạm Cổng (<see cref="Freeze"/>) tới khi ải mới hiện xong (<see cref="EndPortalProtection"/>): mọi đòn đều vô hiệu,
        /// kể cả rơi vực/hết giờ, và không tốn khiên hay mạng dự phòng. Khác bất tử hồi sinh (không nhấp nháy).
        /// </summary>
        public bool IsPortalProtected { get; private set; }
        public DeathCause LastCause { get; private set; }

        /// <summary>Khiên (nếu có) được hỏi sau bất tử, trước khi chết thật.</summary>
        public IDeathGuard DeathGuard { get; set; }

        public event Action<DeathCause> Died;
        public event Action Respawned;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }

        /// <returns>true nếu thật sự chết (không bị bất tử chặn).</returns>
        public bool Die(DeathCause cause)
        {
            if (IsDead || IsPortalProtected) return false; // bảo vệ Cổng chặn trước cả khiên: khiên không bị tiêu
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

        /// <summary>Sang ải mới: đặt player ở <paramref name="position"/>, sống lại, không bất tử, không phát event hồi sinh.</summary>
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

        /// <summary>
        /// Qua Portal: đứng yên, tắt vật lý tới khi <see cref="ResetForStage"/> (không chết, không phát event) và bật
        /// <see cref="IsPortalProtected"/> tới khi gọi <see cref="EndPortalProtection"/> (RunDirector gọi khi ải mới hiện xong).
        /// </summary>
        public void Freeze()
        {
            IsPortalProtected = true;
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }

        /// <summary>Ải mới đã hiện xong: tắt bảo vệ Cổng. <see cref="ResetForStage"/> không tắt nó (ải còn đang dựng dưới màn đen).</summary>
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
