using System;

namespace Poinpy.Core
{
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
