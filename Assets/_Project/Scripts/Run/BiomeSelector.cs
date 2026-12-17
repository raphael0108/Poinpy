using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Run
{
    public static class BiomeSelector
    {
        public static int Pick(int unlockedCount, int lastBiomeIndex, int noRepeatMinUnlocked, SeededRandom rng)
        {
            if (unlockedCount <= 1 || lastBiomeIndex < 0) return 0;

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
