using System;

namespace Poinpy.Core
{
    /// <summary>
    /// Bộ đếm trọn đời của người chơi (trong save): nguồn tiến độ thành tựu + chỉ số cá nhân (độ cao / combo cao nhất).
    /// Trong run, <c>AchievementService</c> gom thay đổi vào một bản <see cref="PlayerStats"/> "chờ" rồi <see cref="Add"/> vào save.
    /// </summary>
    [Serializable]
    public class PlayerStats
    {
        public int runsPlayed;
        public int runsWon;
        public int fruits;
        public int coinsPicked;
        public int stomps;
        /// <summary>Số lần phóng combo cao nhất.</summary>
        public int bestCombo;
        public int gachaPulls;
        /// <summary>Bit i = đã thắng run ở biome i (thắng run = vượt ải Boss của biome đó).</summary>
        public int bossBiomeMask;
        /// <summary>Độ cao cao nhất đạt được trong MỘT ải (units).</summary>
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

        /// <summary>Cộng dồn bộ đếm; chỉ số "cao nhất" lấy max; mặt nạ biome lấy OR. Cộng tràn → kẹp int.MaxValue.</summary>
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

        /// <summary>Sửa giá trị âm/NaN (save hỏng) về 0. Trả true nếu có sửa.</summary>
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
