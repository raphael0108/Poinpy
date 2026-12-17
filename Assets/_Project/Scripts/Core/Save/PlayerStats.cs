using System;

namespace Poinpy.Core
{
    [Serializable]
    public class PlayerStats
    {
        public int runsPlayed;
        public int runsWon;
        public int fruits;
        public int coinsPicked;
        public int stomps;
        public int bestCombo;
        public int gachaPulls;
        public int bossBiomeMask;
        public float bestHeight;

        public int BossBiomesCleared
        {
            get
            {
                var count = 0;
                for (var m = bossBiomeMask; m != 0; m &= m - 1) count++;
                return count;
            }
        }

        public bool IsEmpty =>
            runsPlayed == 0 && runsWon == 0 && fruits == 0 && coinsPicked == 0 && stomps == 0 && bestCombo == 0
            && gachaPulls == 0 && bossBiomeMask == 0 && bestHeight <= 0f;

        public void Add(PlayerStats other)
        {
            if (other == null) return;
            runsPlayed = Sum(runsPlayed, other.runsPlayed);
            runsWon = Sum(runsWon, other.runsWon);
            fruits = Sum(fruits, other.fruits);
            coinsPicked = Sum(coinsPicked, other.coinsPicked);
            stomps = Sum(stomps, other.stomps);
            gachaPulls = Sum(gachaPulls, other.gachaPulls);
            bestCombo = Math.Max(bestCombo, other.bestCombo);
            bestHeight = Math.Max(bestHeight, other.bestHeight);
            bossBiomeMask |= other.bossBiomeMask;
        }

        public void Clear()
        {
            runsPlayed = runsWon = fruits = coinsPicked = stomps = bestCombo = gachaPulls = bossBiomeMask = 0;
            bestHeight = 0f;
        }

        public bool Repair()
        {
            var changed = false;
            changed |= Fix(ref runsPlayed);
            changed |= Fix(ref runsWon);
            changed |= Fix(ref fruits);
            changed |= Fix(ref coinsPicked);
            changed |= Fix(ref stomps);
            changed |= Fix(ref bestCombo);
            changed |= Fix(ref gachaPulls);
            changed |= Fix(ref bossBiomeMask);
            if (float.IsNaN(bestHeight) || bestHeight < 0f) { bestHeight = 0f; changed = true; }
            return changed;
        }

        private static bool Fix(ref int value)
        {
            if (value >= 0) return false;
            value = 0;
            return true;
        }

        private static int Sum(int a, int b) => (int)Math.Min((long)a + Math.Max(0, b), int.MaxValue);
    }
}
