using System.Linq;

namespace Poinpy.Core
{
    /// <summary>
    /// Đưa <see cref="SaveData"/> đọc từ file về phiên bản hiện tại và vá dữ liệu thiếu/sai.
    /// Thêm bước mới = thêm <c>if (data.version &lt; N)</c> theo thứ tự tăng dần.
    /// </summary>
    public static class SaveMigrator
    {
        /// <returns>true nếu dữ liệu bị đổi (cần ghi lại file).</returns>
        public static bool Migrate(SaveData data, string defaultSkinId = SaveData.DefaultSkinId)
        {
            var changed = false;

            // v0 → v1: file chưa có version; các trường thiếu đã nhận giá trị mặc định từ JsonUtility.
            if (data.version < 1)
            {
                data.version = 1;
                changed = true;
            }

            // v1 → v2: trước đây graphicsQuality mặc định 2 và chưa có UI chọn → mọi save cũ đưa về Vừa (mặc định mới).
            if (data.version < 2)
            {
                data.settings ??= new SaveSettings();
                data.settings.graphicsQuality = GraphicsQuality.Default;
                data.version = 2;
                changed = true;
            }

            // v2 → v3: thêm stats / leaderboard / thành tựu – trường thiếu đã nhận giá trị rỗng từ JsonUtility, chỉ cần nâng version.
            if (data.version < 3)
            {
                data.version = 3;
                changed = true;
            }

            // Tương lai: if (data.version < 4) { ...; data.version = 4; changed = true; }

            changed |= Repair(data, defaultSkinId);
            return changed;
        }

        /// <summary>Bất biến: coin/huy hiệu ≥ 0, sở hữu skin mặc định, skin đang mặc phải được sở hữu, biome ≥ 1.</summary>
        private static bool Repair(SaveData data, string defaultSkinId)
        {
            var changed = false;

            if (data.ownedSkins == null) { data.ownedSkins = new System.Collections.Generic.List<string>(); changed = true; }
            if (data.settings == null) { data.settings = new SaveSettings(); changed = true; }

            var distinct = data.ownedSkins.Where(s => !string.IsNullOrEmpty(s)).Distinct().ToList();
            if (distinct.Count != data.ownedSkins.Count) { data.ownedSkins = distinct; changed = true; }

            if (!data.ownedSkins.Contains(defaultSkinId)) { data.ownedSkins.Insert(0, defaultSkinId); changed = true; }
            if (string.IsNullOrEmpty(data.equippedSkin) || !data.ownedSkins.Contains(data.equippedSkin))
            {
                data.equippedSkin = defaultSkinId;
                changed = true;
            }

            if (data.coins < 0) { data.coins = 0; changed = true; }
            if (data.badges < 0) { data.badges = 0; changed = true; }
            if (data.gachaPity < 0) { data.gachaPity = 0; changed = true; }
            if (data.unlockedBiomeCount < 1) { data.unlockedBiomeCount = 1; changed = true; }
            if (data.lastBiomeIndex < -1) { data.lastBiomeIndex = -1; changed = true; }

            var quality = GraphicsQuality.Normalize(data.settings.graphicsQuality);
            if (quality != data.settings.graphicsQuality) { data.settings.graphicsQuality = quality; changed = true; }

            if (string.IsNullOrEmpty(data.settings.language)) { data.settings.language = SaveSettings.LanguageVi; changed = true; }

            if (data.stats == null) { data.stats = new PlayerStats(); changed = true; }
            changed |= data.stats.Repair();
            if (data.achievementsUnlocked == null) { data.achievementsUnlocked = new System.Collections.Generic.List<string>(); changed = true; }
            if (data.achievementsClaimed == null) { data.achievementsClaimed = new System.Collections.Generic.List<string>(); changed = true; }
            changed |= Poinpy.Meta.LocalLeaderboard.Repair(data);
            if (data.lastRunTicks < 0) { data.lastRunTicks = 0; changed = true; }
            return changed;
        }
    }
}
