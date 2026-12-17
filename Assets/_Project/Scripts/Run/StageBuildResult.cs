using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Run
{
    public class StageBuildResult
    {
        public Vector3 PlayerStart;
        public Vector3 PortalPosition;
        public readonly List<Vector3> Checkpoints = new List<Vector3>();
        public float WorldMinY;
        public float WorldMaxY;
        public int WallLeftX;
        public int WallRightX;
        public int SpawnCount;
    }
}
