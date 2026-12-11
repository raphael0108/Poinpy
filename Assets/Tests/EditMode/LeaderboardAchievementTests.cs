using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Bảng xếp hạng cục bộ (top 10), PlayerStats, bảng thành tựu (CSV), tracker, ghi sổ cuối run, migrate save v2 → v3.</summary>
    public class LeaderboardAchievementTests
    {
        private static LeaderboardEntry Entry(int score, long ticks = 1, int biome = 0, bool won = false, string skin = "Classic_Cat") =>
            new LeaderboardEntry { score = score, dateTicks = ticks, biomeIndex = biome, won = won, skinId = skin };

        private static AchievementTable Table(string csv) => AchievementTable.Parse(csv);

        private static bool NotLegendary(string id) => false;

        // ---------- LocalLeaderboard ----------

        [Test]
        public void Submit_KeepsDescendingOrder_AndReturnsRank()
        {
            var board = new List<LeaderboardEntry>();
            Assert.AreEqual(0, LocalLeaderboard.Submit(board, Entry(500, 1), out _));
            Assert.AreEqual(0, LocalLeaderboard.Submit(board, Entry(900, 2), out _));
            Assert.AreEqual(1, LocalLeaderboard.Submit(board, Entry(700, 3), out _));
            CollectionAssert.AreEqual(new[] { 900, 700, 500 }, board.Select(e => e.score).ToArray());
        }

        [Test]
        public void Submit_CapsAtTen_DroppingTheLowest()
        {
            var board = new List<LeaderboardEntry>();
            for (var i = 1; i <= 12; i++) LocalLeaderboard.Submit(board, Entry(i * 100, i), out _);
            Assert.AreEqual(LocalLeaderboard.MaxEntries, board.Count);
            Assert.AreEqual(1200, board[0].score);
            Assert.AreEqual(300, board[9].score, "100 và 200 đã rớt khỏi bảng.");
        }

        [Test]
        public void Submit_BelowWorstOfFullBoard_IsNotRecorded()
        {
            var board = new List<LeaderboardEntry>();
            for (var i = 1; i <= 10; i++) LocalLeaderboard.Submit(board, Entry(i * 100, i), out _);
            Assert.AreEqual(-1, LocalLeaderboard.Submit(board, Entry(50, 99), out var record));
            Assert.IsFalse(record);
            Assert.AreEqual(10, board.Count);
            Assert.AreEqual(100, board[9].score);
        }

        [Test]
        public void Submit_Tie_NewerRunRanksAfterOlder()
        {
            var board = new List<LeaderboardEntry>();
            LocalLeaderboard.Submit(board, Entry(800, 1), out _);
            LocalLeaderboard.Submit(board, Entry(500, 2), out _);
            var rank = LocalLeaderboard.Submit(board, Entry(800, 3), out var record);
            Assert.AreEqual(1, rank, "Hoà điểm: run mới đứng sau run cũ.");
            Assert.AreEqual(1L, board[0].dateTicks);
            Assert.AreEqual(3L, board[1].dateTicks);
            Assert.IsFalse(record, "Bằng kỷ lục cũ không phải kỷ lục mới.");
        }

        [Test]
        public void Submit_TieWithWorstOfFullBoard_NewerRunDropsOut()
        {
            var board = new List<LeaderboardEntry>();
            for (var i = 1; i <= 10; i++) LocalLeaderboard.Submit(board, Entry(i * 100, i), out _);
            Assert.AreEqual(-1, LocalLeaderboard.Submit(board, Entry(100, 99), out _));
            Assert.AreEqual(1L, board[9].dateTicks, "Run cũ cùng điểm được giữ.");
        }

        [Test]
        public void Submit_NewRecord_OnlyWhenStrictlyAboveEveryPreviousScore()
        {
            var board = new List<LeaderboardEntry>();
            LocalLeaderboard.Submit(board, Entry(400, 1), out var first);
            Assert.IsTrue(first, "Run đầu có điểm > 0 là kỷ lục.");
            LocalLeaderboard.Submit(board, Entry(300, 2), out var lower);
            Assert.IsFalse(lower);
            LocalLeaderboard.Submit(board, Entry(401, 3), out var higher);
            Assert.IsTrue(higher);
        }

        [Test]
        public void Submit_ZeroOrNegativeScore_IsIgnored()
        {
            var board = new List<LeaderboardEntry>();
            Assert.AreEqual(-1, LocalLeaderboard.Submit(board, Entry(0, 1), out var record));
            Assert.IsFalse(record);
            Assert.AreEqual(-1, LocalLeaderboard.Submit(board, Entry(-5, 2), out _));
            Assert.IsEmpty(board);
        }

        [Test]
        public void UniqueTicks_BumpsPastExistingIds()
        {
            var board = new List<LeaderboardEntry> { Entry(1, 10), Entry(1, 11) };
            Assert.AreEqual(12L, LocalLeaderboard.UniqueTicks(board, 10));
            Assert.AreEqual(20L, LocalLeaderboard.UniqueTicks(board, 20));
        }

        [Test]
        public void Repair_SortsTrimsAndDropsBrokenRows_KeepingTieOrder()
        {
            var data = SaveData.CreateDefault();
            data.leaderboard = new List<LeaderboardEntry> { Entry(100, 1), null, Entry(0, 2), Entry(300, 3), Entry(100, 4) };
            for (var i = 0; i < 12; i++) data.leaderboard.Add(Entry(50 + i, 10 + i));
            Assert.IsTrue(LocalLeaderboard.Repair(data));
            Assert.AreEqual(10, data.leaderboard.Count);
            Assert.AreEqual(300, data.leaderboard[0].score);
            Assert.AreEqual(1L, data.leaderboard[1].dateTicks, "Hai dòng 100 điểm giữ thứ tự cũ.");
            Assert.AreEqual(4L, data.leaderboard[2].dateTicks);
            Assert.IsFalse(LocalLeaderboard.Repair(data), "Đã sạch thì không đổi nữa.");
        }

        // ---------- PlayerStats ----------

        [Test]
        public void PlayerStats_Add_SumsCounters_MaxesBests_OrsBossMask()
        {
            var a = new PlayerStats { fruits = 5, stomps = 2, bestCombo = 4, bestHeight = 100f, bossBiomeMask = 1, runsPlayed = 1 };
            a.Add(new PlayerStats { fruits = 7, stomps = 1, bestCombo = 3, bestHeight = 250f, bossBiomeMask = 4, gachaPulls = 10 });
            Assert.AreEqual(12, a.fruits);
            Assert.AreEqual(3, a.stomps);
            Assert.AreEqual(4, a.bestCombo);
            Assert.AreEqual(250f, a.bestHeight);
            Assert.AreEqual(5, a.bossBiomeMask);
            Assert.AreEqual(2, a.BossBiomesCleared);
            Assert.AreEqual(10, a.gachaPulls);
            a.Clear();
            Assert.IsTrue(a.IsEmpty);
        }

        [Test]
        public void PlayerStats_Add_SaturatesInsteadOfOverflowing()
        {
            var a = new PlayerStats { fruits = int.MaxValue - 1 };
            a.Add(new PlayerStats { fruits = 10 });
            Assert.AreEqual(int.MaxValue, a.fruits);
        }

        // ---------- AchievementTable ----------

        [Test]
        public void Table_Parse_ReadsRows_SkipsCommentsAndHeader_ReportsBadRows()
        {
            var problems = new List<string>();
            var table = AchievementTable.Parse(
                "# chú thích\nid,stat,threshold,reward\na,Fruits,100,200\nb,bestcombo,10,300\nbad,Nope,1,1\nc,Fruits,0,5\nd,Fruits,5,-1\na,Fruits,9,9\nshort,Fruits\n",
                problems);
            Assert.AreEqual(2, table.Count);
            Assert.AreEqual(AchievementStat.Fruits, table.Find("a").Stat);
            Assert.AreEqual(AchievementStat.BestCombo, table.Find("b").Stat, "Tên stat không phân biệt hoa thường.");
            Assert.AreEqual(300, table.Find("b").Reward);
            Assert.AreEqual(5, problems.Count, string.Join("\n", problems));
        }

        [Test]
        public void Table_ShippedCsv_Has14UniqueValidAchievements_WithEveryString()
        {
            var problems = new List<string>();
            var table = AchievementTable.Parse(File.ReadAllText(AchievementTable.AssetPath), problems);
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.AreEqual(14, table.Count, "Bảng nháp §5.2 có 14 thành tựu.");
            Assert.AreEqual(14, table.All.Select(d => d.Id).Distinct().Count());

            var strings = LocalizationTable.Parse(File.ReadAllText("Assets/_Project/Data/Resources/Localization/strings.csv"));
            foreach (var def in table.All)
            foreach (var language in new[] { "vi", "en" })
            {
                Assert.IsTrue(strings.TryGet(language, def.NameKey, out _), $"Thiếu {def.NameKey} ({language})");
                Assert.IsTrue(strings.TryGet(language, def.DescriptionKey, out _), $"Thiếu {def.DescriptionKey} ({language})");
            }
            foreach (var key in new[] { "ach.popup", "ach.claim", "ach.claimed", "record.new", "rank.title", "rank.tab.board", "rank.tab.ach", "rank.empty", "rank.stats" })
            foreach (var language in new[] { "vi", "en" })
                Assert.IsTrue(strings.TryGet(language, key, out _), $"Thiếu {key} ({language})");
        }

        // ---------- AchievementTracker ----------

        private static readonly AchievementTable Sample = Table(
            "id,stat,threshold,reward\n" +
            "f,Fruits,10,100\ns,Stomps,3,50\nc,BestCombo,5,70\nh,BestHeight,300,300\nb,BiomesUnlocked,2,200\nboss,BossBiomesCleared,3,1000\n" +
            "g,GachaPulls,10,200\nleg,LegendaryOwned,1,500\ncol,SkinsOwned,3,900\nrun,RunsPlayed,1,100\nwin,RunsWon,1,500\n");

        [Test]
        public void Value_ReadsEveryStat_IncludingPendingRunCounters()
        {
            var data = SaveData.CreateDefault();
            data.stats.fruits = 4;
            data.stats.bestHeight = 120.6f;
            data.stats.bossBiomeMask = 0b101;
            data.unlockedBiomeCount = 2;
            data.ownedSkins.AddRange(new[] { "Golden_King", "Golden_King", "Panda_Poinpy" }); // trùng không đếm hai lần
            var pending = new PlayerStats { fruits = 3, bestHeight = 301f, bestCombo = 6, bossBiomeMask = 0b010 };

            Assert.AreEqual(7, AchievementTracker.Value(AchievementStat.Fruits, data, pending, NotLegendary));
            Assert.AreEqual(301, AchievementTracker.Value(AchievementStat.BestHeight, data, pending, NotLegendary));
            Assert.AreEqual(120, AchievementTracker.Value(AchievementStat.BestHeight, data, null, NotLegendary));
            Assert.AreEqual(6, AchievementTracker.Value(AchievementStat.BestCombo, data, pending, NotLegendary));
            Assert.AreEqual(3, AchievementTracker.Value(AchievementStat.BossBiomesCleared, data, pending, NotLegendary));
            Assert.AreEqual(2, AchievementTracker.Value(AchievementStat.BiomesUnlocked, data, null, NotLegendary));
            Assert.AreEqual(3, AchievementTracker.Value(AchievementStat.SkinsOwned, data, null, NotLegendary));
            Assert.AreEqual(1, AchievementTracker.Value(AchievementStat.LegendaryOwned, data, null, id => id == "Golden_King"));
            Assert.AreEqual(0, AchievementTracker.Value(AchievementStat.LegendaryOwned, data, null, null));
        }

        [Test]
        public void Progress_IsClampedToThreshold()
        {
            var data = SaveData.CreateDefault();
            data.stats.fruits = 99;
            Assert.AreEqual(10, AchievementTracker.Progress(Sample.Find("f"), data, null, NotLegendary));
        }

        [Test]
        public void Unlock_MarksReachedOnce_AndStaysUnlockedForever()
        {
            var data = SaveData.CreateDefault();
            data.stats.fruits = 10;
            var first = AchievementTracker.Unlock(data, null, Sample, NotLegendary);
            Assert.IsTrue(first.Any(d => d.Id == "f"));
            Assert.IsTrue(AchievementTracker.IsUnlocked(data, "f"));
            Assert.IsEmpty(AchievementTracker.Unlock(data, null, Sample, NotLegendary), "Lần hai không mở lại.");
            data.stats.fruits = 0; // tiến độ giảm (save sửa tay) – đã đạt vẫn giữ
            Assert.IsTrue(AchievementTracker.IsUnlocked(data, "f"));
        }

        [Test]
        public void Unlock_UsesPendingRunCounters_WithoutTouchingSavedStats()
        {
            var data = SaveData.CreateDefault();
            var pending = new PlayerStats { stomps = 3 };
            var reached = AchievementTracker.Reached(data, pending, Sample, NotLegendary);
            Assert.AreEqual(new[] { "s" }, reached.Select(d => d.Id).ToArray());
            Assert.AreEqual(0, data.stats.stomps);
            Assert.IsFalse(AchievementTracker.IsUnlocked(data, "s"), "Reached không sửa save.");
        }

        [Test]
        public void Collector_AndLegendary_UnlockFromOwnedSkins()
        {
            var data = SaveData.CreateDefault();
            data.ownedSkins.AddRange(new[] { "A", "B", "Golden_King" });
            var ids = AchievementTracker.Unlock(data, null, Sample, id => id == "Golden_King").Select(d => d.Id).ToList();
            CollectionAssert.Contains(ids, "leg");
            CollectionAssert.Contains(ids, "col");
        }

        [Test]
        public void TryClaim_RequiresUnlocked_PaysOnce_RefusesSecondClaim()
        {
            var data = SaveData.CreateDefault();
            Assert.IsFalse(AchievementTracker.TryClaim(data, Sample, "f", out var none), "Chưa đạt thì không nhận được.");
            Assert.AreEqual(0, none);
            data.stats.fruits = 10;
            AchievementTracker.Unlock(data, null, Sample, NotLegendary);
            var coins = data.coins;
            Assert.IsTrue(AchievementTracker.TryClaim(data, Sample, "f", out var reward));
            Assert.AreEqual(100, reward);
            Assert.AreEqual(coins + 100, data.coins);
            Assert.IsTrue(AchievementTracker.IsClaimed(data, "f"));
            Assert.IsFalse(AchievementTracker.TryClaim(data, Sample, "f", out var again), "Nhận lần hai bị từ chối.");
            Assert.AreEqual(0, again);
            Assert.AreEqual(coins + 100, data.coins, "Xu không đổi lần hai.");
            Assert.IsFalse(AchievementTracker.TryClaim(data, Sample, "unknown", out _));
        }

        [Test]
        public void ClaimableCount_CountsUnlockedButUnclaimed()
        {
            var data = SaveData.CreateDefault();
            data.stats.fruits = 10;
            data.stats.runsPlayed = 1;
            AchievementTracker.Unlock(data, null, Sample, NotLegendary);
            var before = AchievementTracker.ClaimableCount(data, Sample);
            Assert.GreaterOrEqual(before, 2);
            AchievementTracker.TryClaim(data, Sample, "f", out _);
            Assert.AreEqual(before - 1, AchievementTracker.ClaimableCount(data, Sample));
        }

        // ---------- RunRecorder ----------

        [Test]
        public void RunRecorder_Apply_RecordsRun_LeaderboardAndFirstRunAchievement()
        {
            var data = SaveData.CreateDefault();
            var pending = new PlayerStats { fruits = 12, stomps = 3, bestCombo = 5, bestHeight = 150f };
            var result = RunRecorder.Apply(data, pending, new RunSummary(1234, 1, false, "Classic_Cat"), 5000, Sample, NotLegendary);

            Assert.AreEqual(1, data.stats.runsPlayed);
            Assert.AreEqual(0, data.stats.runsWon);
            Assert.AreEqual(12, data.stats.fruits, "Bộ đếm của run được cộng vào save.");
            Assert.AreEqual(150f, data.stats.bestHeight);
            Assert.AreEqual(0, result.Rank);
            Assert.IsTrue(result.NewRecord);
            Assert.AreEqual(1, data.leaderboard.Count);
            Assert.AreEqual(1234, data.leaderboard[0].score);
            Assert.AreEqual(1, data.leaderboard[0].biomeIndex);
            Assert.AreEqual("Classic_Cat", data.leaderboard[0].skinId);
            Assert.AreEqual(5000L, data.lastRunTicks, "Dòng run vừa chơi được đánh dấu để highlight.");
            CollectionAssert.IsSupersetOf(result.Unlocked.Select(d => d.Id).ToList(), new[] { "f", "s", "c", "run" });
        }

        [Test]
        public void RunRecorder_Apply_Win_SetsBossBitAndRunsWon()
        {
            var data = SaveData.CreateDefault();
            RunRecorder.Apply(data, null, new RunSummary(900, 2, true, "Classic_Cat"), 10, Sample, NotLegendary);
            Assert.AreEqual(1, data.stats.runsWon);
            Assert.AreEqual(0b100, data.stats.bossBiomeMask);
            Assert.IsTrue(AchievementTracker.IsUnlocked(data, "win"));
            Assert.IsTrue(data.leaderboard[0].won);
        }

        [Test]
        public void RunRecorder_Apply_ZeroScore_CountsRunButNotLeaderboard()
        {
            var data = SaveData.CreateDefault();
            var result = RunRecorder.Apply(data, null, new RunSummary(0, 0, false, "Classic_Cat"), 10, Sample, NotLegendary);
            Assert.AreEqual(1, data.stats.runsPlayed);
            Assert.IsEmpty(data.leaderboard);
            Assert.AreEqual(-1, result.Rank);
            Assert.IsFalse(result.NewRecord);
            Assert.AreEqual(0L, data.lastRunTicks);
        }

        [Test]
        public void RunRecorder_Apply_SameTicksTwice_StillGivesDistinctIds()
        {
            var data = SaveData.CreateDefault();
            RunRecorder.Apply(data, null, new RunSummary(500, 0, false, "A"), 77, Sample, NotLegendary);
            RunRecorder.Apply(data, null, new RunSummary(500, 0, false, "A"), 77, Sample, NotLegendary);
            Assert.AreEqual(2, data.leaderboard.Select(e => e.dateTicks).Distinct().Count());
            Assert.AreEqual(data.leaderboard[1].dateTicks, data.lastRunTicks, "Run mới (hoà điểm) đứng sau và là run vừa chơi.");
        }

        [Test]
        public void RunRecorder_Apply_LowScoreThatMissesTop10_ClearsLatestMarker()
        {
            var data = SaveData.CreateDefault();
            for (var i = 1; i <= 10; i++) LocalLeaderboard.Submit(data.leaderboard, Entry(i * 100, i), out _);
            data.lastRunTicks = 5;
            var result = RunRecorder.Apply(data, null, new RunSummary(10, 0, false, "A"), 99, Sample, NotLegendary);
            Assert.AreEqual(-1, result.Rank);
            Assert.AreEqual(0L, data.lastRunTicks);
        }

        // ---------- Save ----------

        [Test]
        public void SaveVersion2_Migrates_ToV3_WithEmptyNewFields()
        {
            var data = JsonUtility.FromJson<SaveData>("{\"version\":2,\"coins\":42,\"settings\":{\"language\":\"vi\",\"graphicsQuality\":1}}");
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.AreEqual(SaveData.CurrentVersion, data.version);
            Assert.AreEqual(3, SaveData.CurrentVersion);
            Assert.AreEqual(42, data.coins, "Dữ liệu cũ giữ nguyên.");
            Assert.IsNotNull(data.stats);
            Assert.IsTrue(data.stats.IsEmpty);
            Assert.IsEmpty(data.leaderboard);
            Assert.IsEmpty(data.achievementsUnlocked);
            Assert.IsEmpty(data.achievementsClaimed);
        }

        [Test]
        public void Migrate_RepairsCorruptStatsAndBoard()
        {
            var data = SaveData.CreateDefault();
            data.stats = null;
            data.leaderboard = null;
            data.achievementsUnlocked = null;
            data.achievementsClaimed = null;
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.IsNotNull(data.stats);
            Assert.IsNotNull(data.leaderboard);
            Assert.IsNotNull(data.achievementsUnlocked);
            Assert.IsNotNull(data.achievementsClaimed);

            data.stats.fruits = -5;
            data.stats.bestHeight = float.NaN;
            data.lastRunTicks = -1;
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.AreEqual(0, data.stats.fruits);
            Assert.AreEqual(0f, data.stats.bestHeight);
            Assert.AreEqual(0L, data.lastRunTicks);
        }

        [Test]
        public void SaveData_RoundTripsThroughJson_WithLeaderboardStatsAndAchievements()
        {
            var data = SaveData.CreateDefault();
            RunRecorder.Apply(data, new PlayerStats { fruits = 3 }, new RunSummary(777, 2, true, "Classic_Cat"), 123456789L, Sample, NotLegendary);
            AchievementTracker.TryClaim(data, Sample, "run", out _);
            var copy = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual(777, copy.leaderboard[0].score);
            Assert.AreEqual(123456789L, copy.lastRunTicks);
            Assert.AreEqual(3, copy.stats.fruits);
            Assert.IsTrue(AchievementTracker.IsClaimed(copy, "run"));
            Assert.AreEqual(data.coins, copy.coins);
        }
    }
}
