using System;

namespace Poinpy.Core
{
    [Serializable]
    public class LeaderboardEntry
    {
        public int score;
        public int biomeIndex;
        public bool won;
        public string skinId;
        public long dateTicks;

        public DateTime DateLocal => new DateTime(Math.Max(0L, Math.Min(dateTicks, DateTime.MaxValue.Ticks)), DateTimeKind.Utc).ToLocalTime();
    }
}
