using System;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Điểm ải Solo: <c>(điểm quả + điểm quái) × combo + điểm độ cao</c>.
    /// Hệ số combo nhân <b>tại thời điểm</b> ăn/diệt nên mỗi lần cộng nhận hệ số lúc đó.
    /// Điểm độ cao theo độ cao cao nhất so với điểm bắt đầu ải, không nhân combo.
    /// Điểm hành động giữ dạng số thực (vd. 25 × 1.5 = 37.5) để công thức coin cuối ải không làm tròn sớm;
    /// hiển thị dùng <see cref="DisplayScore"/> (làm tròn xuống).
    /// </summary>
    public class ScoreCalculator
    {
        /// <summary>Làm tròn mỗi lần cộng tới 2 chữ số để bỏ sai số float (10 × 1.9f = 18.9999…).</summary>
        private const int Decimals = 2;

        private readonly ScoreRules rules;

        public double ActionPoints { get; private set; }
        public float MaxHeight { get; private set; }
        public int HeightPoints => (int)Math.Floor(MaxHeight * rules.HeightPointsPerUnit + 1e-4);
        public double Total => ActionPoints + HeightPoints;
        public int DisplayScore => (int)Math.Floor(Total + 1e-6);

        public ScoreCalculator(ScoreRules rules)
        {
            this.rules = rules;
        }

        /// <returns>Điểm vừa cộng.</returns>
        public double AddFruit(float comboMultiplier) => AddAction(rules.FruitPoints, comboMultiplier);

        public double AddEnemyKill(float comboMultiplier) => AddAction(rules.EnemyKillPoints, comboMultiplier);

        /// <summary>Fruit Coin là coin trực tiếp, mặc định 0 điểm và không nhân combo.</summary>
        public double AddFruitCoin() => AddAction(rules.FruitCoinPoints, 1f);

        /// <param name="heightAboveStart">Độ cao hiện tại so với điểm bắt đầu ải (units).</param>
        /// <returns>true nếu điểm độ cao thay đổi.</returns>
        public bool UpdateHeight(float heightAboveStart)
        {
            if (heightAboveStart <= MaxHeight) return false;
            var before = HeightPoints;
            MaxHeight = heightAboveStart;
            return HeightPoints != before;
        }

        private double AddAction(int basePoints, float multiplier)
        {
            var gained = Math.Round(basePoints * (double)multiplier, Decimals);
            ActionPoints += gained;
            return gained;
        }
    }
}
