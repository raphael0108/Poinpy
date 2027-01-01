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
        [UnityEngine.Tooltip("Thêm quả vào ô trống cho tới khi năng lượng dự kiến đạt % này của mức cần cho cả ải (0 = không thêm, 100 = đủ). Rải đều theo chiều cao, không đổi vị trí quái, bẫy, coin.")]
        [UnityEngine.Range(0f, 100f)] public float fruitFillPercent;

        public StageBalance(StageType type, float heightToPortal, float fruitRate, float enemyRate, float hazardRate, float coinRate = 0f,
            float fruitSkipPercent = 0f, float fruitFillPercent = 0f)
        {
            this.type = type;
            this.heightToPortal = heightToPortal;
            this.fruitRate = fruitRate;
            this.enemyRate = enemyRate;
            this.hazardRate = hazardRate;
            this.coinRate = coinRate;
            this.fruitSkipPercent = fruitSkipPercent;
            this.fruitFillPercent = fruitFillPercent;
        }

        public float RateSum => fruitRate + enemyRate + hazardRate;
    }
}
