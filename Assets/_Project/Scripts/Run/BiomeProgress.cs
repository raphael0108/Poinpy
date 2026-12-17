namespace Poinpy.Run
{
    public static class BiomeProgress
    {
        public static int OnRunWon(int biomeIndex, int unlockedCount, int totalBiomes)
        {
            var newest = unlockedCount - 1;
            if (biomeIndex == newest && unlockedCount < totalBiomes) return unlockedCount + 1;
            return unlockedCount;
        }
    }
}
