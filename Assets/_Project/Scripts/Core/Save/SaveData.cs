using System;
using System.Collections.Generic;

namespace Poinpy.Core
{
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 4;
        public const string DefaultSkinId = "Classic_Cat";

        public int version;
        public int coins;
        public int badges;
        public List<string> ownedSkins = new List<string>();
        public string equippedSkin;
        public int unlockedBiomeCount = 1;
        public int lastBiomeIndex = -1;
        public int gachaPity;
        public bool ftueCompleted;
        public SaveSettings settings = new SaveSettings();

        public PlayerStats stats = new PlayerStats();
        public List<LeaderboardEntry> leaderboard = new List<LeaderboardEntry>();
        public long lastRunTicks;
        public List<string> achievementsUnlocked = new List<string>();
        public List<string> achievementsClaimed = new List<string>();
        public List<string> seenEnemyKinds = new List<string>();

        public static SaveData CreateDefault(string defaultSkinId = DefaultSkinId)
        {
            var data = new SaveData { version = CurrentVersion };
            data.ownedSkins.Add(defaultSkinId);
            data.equippedSkin = defaultSkinId;
            return data;
        }
    }
}
