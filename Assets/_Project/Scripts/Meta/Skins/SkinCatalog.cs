using System;
using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Meta
{
    /// <summary>Danh sách đủ 8 skin, sắp theo <see cref="SkinDefinition.order"/>.</summary>
    [CreateAssetMenu(menuName = "Poinpy/Skin Catalog", fileName = "SkinCatalog")]
    public class SkinCatalog : ScriptableObject
    {
        public const string AssetPath = "Assets/_Project/Data/Skins/SkinCatalog.asset";

        [SerializeField] private SkinDefinition[] skins = Array.Empty<SkinDefinition>();

        public IReadOnlyList<SkinDefinition> Skins => skins;
        public int Count => skins.Length;

        public SkinDefinition Find(string skinId)
        {
            if (string.IsNullOrEmpty(skinId)) return null;
            foreach (var s in skins)
                if (s != null && s.skinId == skinId) return s;
            return null;
        }

        public bool Contains(string skinId) => Find(skinId) != null;

        public IEnumerable<SkinDefinition> ByRarity(Rarity rarity) => skins.Where(s => s != null && s.rarity == rarity);

        public SkinDefinition Default(GameBalance balance) =>
            Find(balance.defaultSkinId) ?? (skins.Length > 0 ? skins[0] : null);

        /// <summary>Id theo từng độ hiếm (index = (int)Rarity) – đầu vào của Gacha.</summary>
        public string[][] IdsByRarity()
        {
            var result = new string[Enum.GetValues(typeof(Rarity)).Length][];
            for (var r = 0; r < result.Length; r++)
                result[r] = ByRarity((Rarity)r).Select(s => s.skinId).ToArray();
            return result;
        }

        /// <summary>Dùng cho builder/test.</summary>
        public void SetSkins(SkinDefinition[] value) => skins = value ?? Array.Empty<SkinDefinition>();
    }
}
