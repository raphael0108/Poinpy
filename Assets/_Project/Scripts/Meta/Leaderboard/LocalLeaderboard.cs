using System;
using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;

namespace Poinpy.Meta
{
    /// <summary>
    /// Bảng xếp hạng cục bộ: top <see cref="MaxEntries"/> run theo TỔNG điểm run. Thuần, không Commit – chạy trong
    /// <c>SaveSystem.Transact</c>. Hoà điểm: run mới đứng SAU run cũ cùng điểm (và rớt khỏi bảng nếu bảng đã đầy toàn điểm ≥ nó).
    /// Điểm ≤ 0 không ghi (thoát ngay khi vừa vào run). Tutorial/Lesson không bao giờ gọi (chỉ <c>GameFlowController</c> ở scene Game).
    /// </summary>
    public static class LocalLeaderboard
    {
        public const int MaxEntries = 10;

        /// <summary>Chèn <paramref name="entry"/>; trả vị trí (0 = hạng nhất) hoặc −1 nếu không vào top.</summary>
        /// <param name="newRecord">Điểm cao hơn mọi run đã lưu (bảng trống: điểm &gt; 0 là kỷ lục).</param>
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

        /// <summary>Id chưa trùng trong bảng (ticks tăng dần nếu trùng) – dùng làm khoá highlight.</summary>
        public static long UniqueTicks(IReadOnlyList<LeaderboardEntry> board, long ticks)
        {
            while (board.Any(e => e.dateTicks == ticks)) ticks++;
            return ticks;
        }

        /// <summary>Vá save: bỏ dòng hỏng, sắp giảm dần (ổn định), cắt 10. Trả true nếu có đổi.</summary>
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
