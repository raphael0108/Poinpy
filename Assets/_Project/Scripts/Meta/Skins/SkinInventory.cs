using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;

namespace Poinpy.Meta
{
    public static class SkinInventory
    {
        public static bool Owns(SaveData data, string skinId) =>
            !string.IsNullOrEmpty(skinId) && data.ownedSkins != null && data.ownedSkins.Contains(skinId);

        public static bool Grant(SaveData data, string skinId)
        {
            if (string.IsNullOrEmpty(skinId)) return false;
            if (data.ownedSkins == null) data.ownedSkins = new List<string>();
            if (data.ownedSkins.Contains(skinId)) return false;
            data.ownedSkins.Add(skinId);
            return true;
        }

        public static bool TryEquip(SaveData data, SkinCatalog catalog, string skinId)
        {
            if (!Owns(data, skinId) || catalog == null || !catalog.Contains(skinId)) return false;
            data.equippedSkin = skinId;
            return true;
        }

        public static bool Sanitize(SaveData data, SkinCatalog catalog, string defaultSkinId)
        {
            var changed = false;
            var cleaned = new List<string>();
            foreach (var id in data.ownedSkins ?? new List<string>())
            {
                if (string.IsNullOrEmpty(id) || cleaned.Contains(id)) continue;
                if (catalog != null && id != defaultSkinId && !catalog.Contains(id)) continue;
                cleaned.Add(id);
            }
            if (!cleaned.Contains(defaultSkinId)) cleaned.Insert(0, defaultSkinId);
            if (data.ownedSkins == null || !cleaned.SequenceEqual(data.ownedSkins)) changed = true;
            data.ownedSkins = cleaned;

            var equipValid = !string.IsNullOrEmpty(data.equippedSkin) && cleaned.Contains(data.equippedSkin);
            if (!equipValid)
            {
                data.equippedSkin = defaultSkinId;
                changed = true;
            }
            return changed;
        }
    }
}
