using System.Linq;

namespace Poinpy.Core
{
    public static class SaveMigrator
    {
        public static bool Migrate(SaveData data, string defaultSkinId = SaveData.DefaultSkinId)
        {
            var changed = false;

            if (data.version < 1)
            {
                data.version = 1;
                changed = true;
            }

            if (data.version < 2)
            {
                data.settings ??= new SaveSettings();
                data.settings.graphicsQuality = GraphicsQuality.Default;
                data.version = 2;
                changed = true;
            }

            if (data.version < 3)
            {
                data.version = 3;
                changed = true;
            }

            if (data.version < 4)
            {
                data.version = 4;
                changed = true;
            }

            changed |= Repair(data, defaultSkinId);
            return changed;
        }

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
            if (data.seenEnemyKinds == null) { data.seenEnemyKinds = new System.Collections.Generic.List<string>(); changed = true; }
            var seen = data.seenEnemyKinds.Where(s => !string.IsNullOrEmpty(s)).Distinct().ToList();
            if (seen.Count != data.seenEnemyKinds.Count) { data.seenEnemyKinds = seen; changed = true; }
            changed |= Poinpy.Meta.LocalLeaderboard.Repair(data);
            if (data.lastRunTicks < 0) { data.lastRunTicks = 0; changed = true; }
            return changed;
        }
    }
}
