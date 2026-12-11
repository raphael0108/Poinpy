using System;
using System.Collections.Generic;

namespace Poinpy.Core
{
    /// <summary>
    /// Dữ liệu lưu của người chơi. <c>version</c> mặc định 0 để file thiếu trường
    /// được nhận ra là bản cũ; <see cref="CreateDefault"/> mới đặt <see cref="CurrentVersion"/>.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 3;
        public const string DefaultSkinId = "Classic_Cat";

        public int version;
        public int coins;
        public int badges;
        public List<string> ownedSkins = new List<string>();
        public string equippedSkin;
        /// <summary>Số biome đã mở theo thứ tự (Khu Vườn = 1) – mở tuần tự.</summary>
        public int unlockedBiomeCount = 1;
        /// <summary>Biome của run liền trước, -1 = chưa có.</summary>
        public int lastBiomeIndex = -1;
        /// <summary>Số lượt Gacha kể từ Legendary gần nhất.</summary>
        public int gachaPity;
        public bool ftueCompleted;
        public SaveSettings settings = new SaveSettings();

        /// <summary>Bộ đếm trọn đời (thành tựu + chỉ số cá nhân).</summary>
        public PlayerStats stats = new PlayerStats();
        /// <summary>Top 10 run theo tổng điểm, giảm dần (hoà điểm: run cũ đứng trước).</summary>
        public List<LeaderboardEntry> leaderboard = new List<LeaderboardEntry>();
        /// <summary><see cref="LeaderboardEntry.dateTicks"/> của run vừa chốt gần nhất (highlight ở màn Xếp hạng), 0 = chưa có.</summary>
        public long lastRunTicks;
        /// <summary>Id thành tựu đã đạt (đạt rồi thì giữ, kể cả sau này bộ đếm đổi).</summary>
        public List<string> achievementsUnlocked = new List<string>();
        /// <summary>Id thành tựu đã nhận thưởng xu (mỗi thành tựu một lần).</summary>
        public List<string> achievementsClaimed = new List<string>();

        public static SaveData CreateDefault(string defaultSkinId = DefaultSkinId)
        {
            var data = new SaveData { version = CurrentVersion };
            data.ownedSkins.Add(defaultSkinId);
            data.equippedSkin = defaultSkinId;
            return data;
        }
    }
}
