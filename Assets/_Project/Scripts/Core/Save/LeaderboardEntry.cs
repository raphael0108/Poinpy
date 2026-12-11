using System;

namespace Poinpy.Core
{
    /// <summary>Một dòng bảng xếp hạng cục bộ: tổng điểm cả run, biome, thắng/thua, skin đang mặc, ngày chơi.</summary>
    [Serializable]
    public class LeaderboardEntry
    {
        public int score;
        public int biomeIndex;
        public bool won;
        public string skinId;
        /// <summary>UTC ticks lúc chốt run – cũng là định danh để highlight "run vừa chơi" (<see cref="SaveData.lastRunTicks"/>).</summary>
        public long dateTicks;

        public DateTime DateLocal => new DateTime(Math.Max(0L, Math.Min(dateTicks, DateTime.MaxValue.Ticks)), DateTimeKind.Utc).ToLocalTime();
    }
}
