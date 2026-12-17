using System;

namespace Poinpy.Run
{
    public class RunRewards
    {
        private const double Epsilon = 1e-6;

        public bool Settled { get; private set; }
        public int CoinsAwarded { get; private set; }
        public int BadgesAwarded { get; private set; }
        public bool Won { get; private set; }

        public static int LossCoins(int coinsPicked, double score, float skinCoinBonus, int pointsPerFruitCoin)
        {
            var pointCoins = pointsPerFruitCoin > 0 ? score / pointsPerFruitCoin : 0d;
            return Floor((coinsPicked + pointCoins) * (1d + skinCoinBonus));
        }

        public static int WinCoins(int coinsPicked, double score, float skinCoinBonus, float roguelikeCoinBonus,
            int pointsPerFruitCoin, float fullRunMultiplier)
        {
            var pointCoins = pointsPerFruitCoin > 0 ? score / pointsPerFruitCoin : 0d;
            return Floor((coinsPicked + pointCoins) * (1d + skinCoinBonus + roguelikeCoinBonus) * fullRunMultiplier);
        }

        public bool TrySettleLoss(int coinsPicked, double score, float skinCoinBonus, int pointsPerFruitCoin, out int coins)
        {
            if (Settled)
            {
                coins = 0;
                return false;
            }

            Settled = true;
            coins = LossCoins(coinsPicked, score, skinCoinBonus, pointsPerFruitCoin);
            CoinsAwarded = coins;
            return true;
        }

        public bool TrySettleWin(int coinsPicked, double score, float skinCoinBonus, float roguelikeCoinBonus,
            int pointsPerFruitCoin, float fullRunMultiplier, int badgesPerWin, out int coins, out int badges)
        {
            if (Settled)
            {
                coins = 0;
                badges = 0;
                return false;
            }

            Settled = true;
            Won = true;
            coins = WinCoins(coinsPicked, score, skinCoinBonus, roguelikeCoinBonus, pointsPerFruitCoin, fullRunMultiplier);
            badges = Math.Max(0, badgesPerWin);
            CoinsAwarded = coins;
            BadgesAwarded = badges;
            return true;
        }

        private static int Floor(double value) => (int)Math.Max(0d, Math.Floor(value + Epsilon));
    }
}
