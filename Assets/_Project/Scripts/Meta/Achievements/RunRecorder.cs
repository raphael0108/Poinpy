using System;
using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Meta
{
    public readonly struct RunSummary
    {
        public readonly int Score;
        public readonly int BiomeIndex;
        public readonly bool Won;
        public readonly string SkinId;

        public RunSummary(int score, int biomeIndex, bool won, string skinId)
        {
            Score = score;
            BiomeIndex = biomeIndex;
            Won = won;
            SkinId = skinId;
        }
    }

    public sealed class RunRecordResult
    {
        public int Rank = -1;
        public bool NewRecord;
        public readonly List<AchievementDef> Unlocked = new List<AchievementDef>();
    }

    public static class RunRecorder
    {
        public static RunRecordResult Apply(SaveData data, PlayerStats pending, RunSummary run, long nowTicks,
            AchievementTable table, Func<string, bool> isLegendary)
        {
            var result = new RunRecordResult();
            data.stats ??= new PlayerStats();
            if (pending != null) data.stats.Add(pending);
            data.stats.Add(new PlayerStats
            {
                runsPlayed = 1,
                runsWon = run.Won ? 1 : 0,
                bossBiomeMask = run.Won && run.BiomeIndex >= 0 && run.BiomeIndex < 30 ? 1 << run.BiomeIndex : 0,
            });

            data.leaderboard ??= new List<LeaderboardEntry>();
            var entry = new LeaderboardEntry
            {
                score = run.Score,
                biomeIndex = run.BiomeIndex,
                won = run.Won,
                skinId = run.SkinId,
                dateTicks = LocalLeaderboard.UniqueTicks(data.leaderboard, nowTicks),
            };
            result.Rank = LocalLeaderboard.Submit(data.leaderboard, entry, out result.NewRecord);
            data.lastRunTicks = result.Rank >= 0 ? entry.dateTicks : 0L;

            result.Unlocked.AddRange(AchievementTracker.Unlock(data, null, table ?? AchievementTable.Current, isLegendary));
            return result;
        }
    }
}
