using Poinpy.Core;
using Poinpy.Run;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Rơi vực: player thấp hơn mép dưới khung camera + <c>cameraFallMargin</c> = chết (<see cref="DeathCause.Fall"/>).
    /// Camera chỉ đi lên (<see cref="GameCameraRig"/>) nên đây là "vạch chết" bám theo độ cao cao nhất; rơi xuống tầng dưới còn trong khung thì sống.
    /// </summary>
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

        /// <summary>Vừa dịch chuyển player (hồi sinh/sang ải): camera cần vài frame để nhảy theo, chưa xét rơi.</summary>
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
