using System;

namespace Poinpy.Core
{
    [Serializable]
    public class StageBalance
    {
        public StageType type;
        public float heightToPortal;
        public float fruitRate;
        public float enemyRate;
        public float hazardRate;

        public StageBalance(StageType type, float heightToPortal, float fruitRate, float enemyRate, float hazardRate)
        {
            this.type = type;
            this.heightToPortal = heightToPortal;
            this.fruitRate = fruitRate;
            this.enemyRate = enemyRate;
            this.hazardRate = hazardRate;
        }

        public float RateSum => fruitRate + enemyRate + hazardRate;
    }
}
