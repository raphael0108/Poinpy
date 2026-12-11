namespace Poinpy.Run
{
    /// <summary>
    /// Chốt thưởng cuối run trên TỔNG cả run: thắng (qua Portal ải cuối) → coin ×2 + Huy hiệu;
    /// mọi lối thoát khác → công thức thua/thoát trên điểm/coin các ải đã qua + ải đang chơi. Đúng một lần nhờ <see cref="RunRewards.Settled"/>.
    /// </summary>
    public static class RunSettlement
    {
        /// <param name="stageCoins">Coin nhặt trong ải đang chơi (chưa cộng vào <paramref name="run"/>).</param>
        /// <param name="stageScore">Điểm ải đang chơi (chưa cộng vào <paramref name="run"/>).</param>
        /// <returns>false nếu đã chốt trước đó.</returns>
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
