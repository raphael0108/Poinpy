namespace Poinpy.Run
{
    /// <summary>Mở khoá biome tuần tự: thắng biome mới nhất → mở biome kế.</summary>
    public static class BiomeProgress
    {
        /// <returns>Số biome đã mở sau khi thắng run ở <paramref name="biomeIndex"/>.</returns>
        public static int OnRunWon(int biomeIndex, int unlockedCount, int totalBiomes)
        {
            var newest = unlockedCount - 1;
            if (biomeIndex == newest && unlockedCount < totalBiomes) return unlockedCount + 1;
            return unlockedCount;
        }
    }
}
