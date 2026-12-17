using System;
using System.Collections.Generic;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Meta
{
    public static class AchievementTracker
    {
        public static int Value(AchievementStat stat, SaveData data, PlayerStats pending, Func<string, bool> isLegendary)
        {
            var s = data.stats ?? new PlayerStats();
            var p = pending ?? new PlayerStats();
            switch (stat)
            {
                case AchievementStat.RunsPlayed: return Add(s.runsPlayed, p.runsPlayed);
                case AchievementStat.RunsWon: return Add(s.runsWon, p.runsWon);
                case AchievementStat.Fruits: return Add(s.fruits, p.fruits);
                case AchievementStat.Stomps: return Add(s.stomps, p.stomps);
                case AchievementStat.GachaPulls: return Add(s.gachaPulls, p.gachaPulls);
                case AchievementStat.BestCombo: return Math.Max(s.bestCombo, p.bestCombo);
                case AchievementStat.BestHeight: return Mathf.FloorToInt(Math.Max(s.bestHeight, p.bestHeight) + 1e-3f);
                case AchievementStat.BiomesUnlocked: return Math.Max(1, data.unlockedBiomeCount);
                case AchievementStat.BossBiomesCleared:
                    return new PlayerStats { bossBiomeMask = s.bossBiomeMask | p.bossBiomeMask }.BossBiomesCleared;
                case AchievementStat.SkinsOwned: return data.ownedSkins != null ? new HashSet<string>(data.ownedSkins).Count : 0;
                case AchievementStat.LegendaryOwned:
                    if (data.ownedSkins == null || isLegendary == null) return 0;
                    var count = 0;
                    foreach (var id in new HashSet<string>(data.ownedSkins))
                        if (isLegendary(id)) count++;
                    return count;
                default: return 0;
            }
        }

        public static int Progress(AchievementDef def, SaveData data, PlayerStats pending, Func<string, bool> isLegendary) =>
            Math.Min(def.Threshold, Value(def.Stat, data, pending, isLegendary));

        public static bool IsUnlocked(SaveData data, string id) => data.achievementsUnlocked != null && data.achievementsUnlocked.Contains(id);

        public static bool IsClaimed(SaveData data, string id) => data.achievementsClaimed != null && data.achievementsClaimed.Contains(id);

        public static bool CanClaim(SaveData data, string id) => IsUnlocked(data, id) && !IsClaimed(data, id);

        public static List<AchievementDef> Reached(SaveData data, PlayerStats pending, AchievementTable table, Func<string, bool> isLegendary)
        {
            var result = new List<AchievementDef>();
            foreach (var def in table.All)
                if (!IsUnlocked(data, def.Id) && Value(def.Stat, data, pending, isLegendary) >= def.Threshold) result.Add(def);
            return result;
        }

        public static List<AchievementDef> Unlock(SaveData data, PlayerStats pending, AchievementTable table, Func<string, bool> isLegendary)
        {
            var reached = Reached(data, pending, table, isLegendary);
            if (data.achievementsUnlocked == null) data.achievementsUnlocked = new List<string>();
            foreach (var def in reached) data.achievementsUnlocked.Add(def.Id);
            return reached;
        }

        public static bool TryClaim(SaveData data, AchievementTable table, string id, out int reward)
        {
            reward = 0;
            var def = table.Find(id);
            if (def == null || !CanClaim(data, id)) return false;
            reward = def.Reward;
            data.coins = (int)Math.Min((long)data.coins + def.Reward, int.MaxValue);
            if (data.achievementsClaimed == null) data.achievementsClaimed = new List<string>();
            data.achievementsClaimed.Add(id);
            return true;
        }

        public static int ClaimableCount(SaveData data, AchievementTable table)
        {
            var count = 0;
            foreach (var def in table.All)
                if (CanClaim(data, def.Id)) count++;
            return count;
        }

        private static int Add(int a, int b) => (int)Math.Min((long)a + Math.Max(0, b), int.MaxValue);
    }
}
