using System;

namespace Poinpy.Core
{
    /// <summary>Phần bẫy là chướng ngại di động (0–1) của một loại ải.</summary>
    [Serializable]
    public class StageHazardSplit
    {
        public StageType type;
        public float movingShare;

        public StageHazardSplit(StageType type, float movingShare)
        {
            this.type = type;
            this.movingShare = movingShare;
        }
    }
}
