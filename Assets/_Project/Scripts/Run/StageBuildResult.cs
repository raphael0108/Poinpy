using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>Kết quả <see cref="StageBuilder.Build"/>: toạ độ thế giới (đã dịch để chân player xuất phát ở y = 0).</summary>
    public class StageBuildResult
    {
        public Vector3 PlayerStart;
        public Vector3 PortalPosition;
        public readonly List<Vector3> Checkpoints = new List<Vector3>();
        /// <summary>Đáy / đỉnh vùng chơi (y thế giới) – dùng cho camera bounds / KillZone.</summary>
        public float WorldMinY;
        public float WorldMaxY;
        public int WallLeftX;
        public int WallRightX;
        public int SpawnCount;
    }
}
