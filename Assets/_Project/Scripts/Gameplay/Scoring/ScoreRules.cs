using System;
using Poinpy.Core;

namespace Poinpy.Gameplay
{
    /// <summary>Số điểm (lấy từ <see cref="GameBalance"/>).</summary>
    [Serializable]
    public readonly struct ScoreRules
    {
        public readonly int FruitPoints;
        public readonly int EnemyKillPoints;
        public readonly int FruitCoinPoints;
        public readonly float HeightPointsPerUnit;

        public ScoreRules(int fruitPoints, int enemyKillPoints,
            int fruitCoinPoints, float heightPointsPerUnit)
        {
            FruitPoints = fruitPoints;
            EnemyKillPoints = enemyKillPoints;
            FruitCoinPoints = fruitCoinPoints;
            HeightPointsPerUnit = heightPointsPerUnit;
        }

        public static ScoreRules FromBalance(GameBalance b) =>
            new ScoreRules(b.fruitPoints, b.enemyKillPoints,
                b.fruitCoinPoints, b.heightPointsPerUnit);
    }
}
