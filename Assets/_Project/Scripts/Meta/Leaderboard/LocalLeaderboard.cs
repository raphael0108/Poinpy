using System;
using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;

namespace Poinpy.Meta
{
    public static class LocalLeaderboard
    {
        public const int MaxEntries = 10;

        public static int Submit(List<LeaderboardEntry> board, LeaderboardEntry entry, out bool newRecord)
        {
            newRecord = false;
            if (board == null || entry == null || entry.score <= 0) return -1;

            var best = 0;
            foreach (var e in board) best = Math.Max(best, e.score);
            newRecord = entry.score > best;

            var index = 0;
            while (index < board.Count && board[index].score >= entry.score) index++;
            if (index >= MaxEntries) return -1;

            board.Insert(index, entry);
            if (board.Count > MaxEntries) board.RemoveRange(MaxEntries, board.Count - MaxEntries);
            return index;
        }

        public static long UniqueTicks(IReadOnlyList<LeaderboardEntry> board, long ticks)
        {
            while (board.Any(e => e.dateTicks == ticks)) ticks++;
            return ticks;
        }

        public static bool Repair(SaveData data)
        {
            if (data.leaderboard == null)
            {
                data.leaderboard = new List<LeaderboardEntry>();
                return true;
            }
            var cleaned = data.leaderboard.Where(e => e != null && e.score > 0).ToList();
            var sorted = cleaned.Select((e, i) => (e, i)).OrderByDescending(p => p.e.score).ThenBy(p => p.i).Select(p => p.e)
                .Take(MaxEntries).ToList();
            var changed = sorted.Count != data.leaderboard.Count || !sorted.SequenceEqual(data.leaderboard);
            if (changed) data.leaderboard = sorted;
            return changed;
        }
    }
}
