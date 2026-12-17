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
            var margin = balance != null ? balance.cameraFallMargin : 1.5f;
            var bottom = viewCamera.transform.position.y - viewCamera.orthographicSize;
            if (FallRules.IsFallen(life.transform.position.y, bottom, margin)) life.Die(DeathCause.Fall);
        }
    }
}
