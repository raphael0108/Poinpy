namespace Poinpy.Run
{
    public static class RunSettlement
    {
        public static bool TrySettle(RunRewards rewards, RunState run, int stageCoins, double stageScore,
            float skinCoinBonus, int pointsPerFruitCoin, float fullRunMultiplier, int badgesPerWin,
            out int coins, out int badges)
        {
            if (run.Won)
                return rewards.TrySettleWin(run.CompletedCoins, run.CompletedScore, skinCoinBonus, run.Buffs.CoinBonus,
                    pointsPerFruitCoin, fullRunMultiplier, badgesPerWin, out coins, out badges);

            badges = 0;
            return rewards.TrySettleLoss(run.TotalCoins(stageCoins), run.TotalScore(stageScore), skinCoinBonus,
                pointsPerFruitCoin, out coins);
        }
    }
}
