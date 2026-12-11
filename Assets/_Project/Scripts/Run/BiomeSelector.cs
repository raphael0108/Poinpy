using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Run
{
    /// <summary>Chọn biome cho run kế. Thuần logic.</summary>
    public static class BiomeSelector
    {
        /// <param name="unlockedCount">Số biome đã mở (Khu Vườn = 1).</param>
        /// <param name="lastBiomeIndex">Biome của run liền trước, -1 = chưa chơi run nào.</param>
        /// <param name="noRepeatMinUnlocked">Chỉ tránh trùng khi đã mở ≥ số này (GameBalance.noRepeatBiomeMinUnlocked).</param>
        public static int Pick(int unlockedCount, int lastBiomeIndex, int noRepeatMinUnlocked, SeededRandom rng)
        {
            if (unlockedCount <= 1 || lastBiomeIndex < 0) return 0; // run đầu tiên luôn Khu Vườn

            var candidates = new List<int>();
            for (var i = 0; i < unlockedCount; i++)
            {
                if (i == lastBiomeIndex && unlockedCount >= noRepeatMinUnlocked) continue;
                candidates.Add(i);
            }
            return candidates.Count == 0 ? 0 : rng.Pick(candidates);
        }
    }
}
