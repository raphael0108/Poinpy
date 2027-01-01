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
        [UnityEngine.Tooltip("% quả sinh từ ô Slot bị bỏ (để trống), rải đều theo chiều cao, sau khi đã chia quả/quái/bẫy/coin nên không đổi vị trí quái, bẫy, coin. Không áp cho quả đặt sẵn, quả thay quái/bẫy ở vùng an toàn và Tutorial.")]
        [UnityEngine.Range(0f, 50f)] public float fruitSkipPercent;
        [UnityEngine.Tooltip("Bật: nếu tổng quả chưa đủ năng lượng dự kiến cho cả ải thì thêm quả vào ô trống, rải đều theo chiều cao. Không đổi vị trí quái, bẫy, coin.")]
        public bool fruitFillsEnergy;

        public StageBalance(StageType type, float heightToPortal, float fruitRate, float enemyRate, float hazardRate, float coinRate = 0f,
            float fruitSkipPercent = 0f, bool fruitFillsEnergy = false)
        {
            this.type = type;
            this.heightToPortal = heightToPortal;
            this.fruitRate = fruitRate;
            this.enemyRate = enemyRate;
            this.hazardRate = hazardRate;
            this.coinRate = coinRate;
            this.fruitSkipPercent = fruitSkipPercent;
            this.fruitFillsEnergy = fruitFillsEnergy;
        }

        public float RateSum => fruitRate + enemyRate + hazardRate;
    }
}
