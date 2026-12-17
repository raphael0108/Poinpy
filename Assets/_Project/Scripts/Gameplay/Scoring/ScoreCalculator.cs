using System;

namespace Poinpy.Gameplay
{
    public class ScoreCalculator
    {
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

        public double AddFruit(float comboMultiplier) => AddAction(rules.FruitPoints, comboMultiplier);

        public double AddEnemyKill(float comboMultiplier) => AddAction(rules.EnemyKillPoints, comboMultiplier);

        public double AddFruitCoin() => AddAction(rules.FruitCoinPoints, 1f);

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
