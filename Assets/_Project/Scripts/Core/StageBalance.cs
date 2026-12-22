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
        [UnityEngine.Tooltip("% ô Slot thành Fruit Coin (rút trước, phần còn lại chia quả/quái/bẫy theo 3 tỷ lệ trên). Coin nằm trên không nên không chiếm chỗ đáp.")]
        [UnityEngine.Range(0f, 100f)] public float coinRate;

        public StageBalance(StageType type, float heightToPortal, float fruitRate, float enemyRate, float hazardRate, float coinRate = 0f)
        {
            this.type = type;
            this.heightToPortal = heightToPortal;
            this.fruitRate = fruitRate;
            this.enemyRate = enemyRate;
            this.hazardRate = hazardRate;
            this.coinRate = coinRate;
        }

        public float RateSum => fruitRate + enemyRate + hazardRate;
    }
}
