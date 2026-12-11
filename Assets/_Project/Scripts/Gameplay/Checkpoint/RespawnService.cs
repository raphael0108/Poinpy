using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Điểm hồi sinh = checkpoint kích hoạt gần nhất; chưa có → điểm bắt đầu ải.</summary>
    public class RespawnService : MonoBehaviour
    {
        [SerializeField] private Transform startPoint;

        private Vector3? checkpoint;

        public Vector3 Point => checkpoint ?? (startPoint != null ? startPoint.position : Vector3.zero);

        /// <summary>Ải mới: đặt lại điểm bắt đầu và xoá checkpoint của ải trước.</summary>
        public void ResetForStage(Vector3 start)
        {
            checkpoint = null;
            if (startPoint != null) startPoint.position = start;
        }

        private void OnEnable() => GameEvents.CheckpointActivated += OnCheckpoint;

        private void OnDisable() => GameEvents.CheckpointActivated -= OnCheckpoint;

        private void OnCheckpoint(Vector3 point) => checkpoint = point;
    }
}
