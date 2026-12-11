namespace Poinpy.Meta
{
    /// <summary>Chỉ số mà một thành tựu theo dõi (cột <c>stat</c> trong Achievements.csv, tên enum không phân biệt hoa thường).</summary>
    public enum AchievementStat
    {
        /// <summary>Số run đã chơi xong (thắng hoặc thua).</summary>
        RunsPlayed,
        RunsWon,
        Fruits,
        /// <summary>Số quái đã dẫm.</summary>
        Stomps,
        /// <summary>Số lần phóng combo cao nhất.</summary>
        BestCombo,
        /// <summary>Độ cao cao nhất trong một ải (units).</summary>
        BestHeight,
        /// <summary>Số biome đã mở (Khu Vườn = 1).</summary>
        BiomesUnlocked,
        /// <summary>Số biome đã vượt ải Boss (thắng run ở biome đó).</summary>
        BossBiomesCleared,
        GachaPulls,
        /// <summary>Số skin Legendary đang sở hữu.</summary>
        LegendaryOwned,
        SkinsOwned,
    }
}
