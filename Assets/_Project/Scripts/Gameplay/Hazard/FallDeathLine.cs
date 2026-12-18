using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Gameplay
{
    public class FallDeathLine : MonoBehaviour
    {
        [SerializeField] private PlayerLife life;
        [SerializeField] private RunDirector director;
        [SerializeField] private Camera viewCamera;

        private const int GraceFrames = 3;

        private int ignoreUntilFrame;
        private Collider2D bodyCollider;

        private void Awake() => bodyCollider = life.GetComponent<Collider2D>();

        private void OnEnable()
        {
            life.Respawned += OnTeleported;
            GameEvents.StageStarted += OnStageStarted;
        }

        private void OnDisable()
        {
            life.Respawned -= OnTeleported;
            GameEvents.StageStarted -= OnStageStarted;
        }

        private void OnStageStarted(int index, int total, StageType type, int biome) => OnTeleported();

        private void OnTeleported() => ignoreUntilFrame = Time.frameCount + GraceFrames;

        private void LateUpdate()
        {
            if (Time.frameCount < ignoreUntilFrame || life.IsDead || viewCamera == null || (director != null && director.Transitioning)) return;
            var balance = GameContext.Balance;
            var margin = balance != null ? balance.cameraFallMargin : 0f;
            var bottom = viewCamera.transform.position.y - viewCamera.orthographicSize;
            if (FallRules.IsFeetBelowFrame(FeetY(), bottom, margin)) life.Die(DeathCause.Fall);
        }

        private float FeetY()
        {
            // Collider của rigidbody đã tắt mô phỏng có bounds rỗng (về gốc toạ độ) nên chỉ tin bounds khi đang mô phỏng.
            var usable = bodyCollider != null && bodyCollider.enabled && bodyCollider.attachedRigidbody != null && bodyCollider.attachedRigidbody.simulated;
            return usable ? bodyCollider.bounds.min.y : life.transform.position.y;
        }
    }
}
