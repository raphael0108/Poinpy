using System;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Bảng kiểu theo độ hiếm + thời lượng animation Gacha, dùng chung Tủ đồ / Shop / Gacha / khung buff Hub.</summary>
    [CreateAssetMenu(menuName = "Poinpy/Rarity Theme", fileName = "RarityTheme")]
    public class RarityTheme : ScriptableObject
    {
        public const string AssetPath = "Assets/_Project/Data/UI/RarityTheme.asset";

        public RarityStyle[] styles = Array.Empty<RarityStyle>();

        [Header("Gacha")]
        public float machineShakeSeconds = 0.6f;
        public float machineSpinSeconds = 0.8f;
        public float gridFlipInterval = 0.12f;

        public RarityStyle Get(Rarity rarity)
        {
            foreach (var s in styles)
                if (s != null && s.rarity == rarity) return s;
            return null;
        }
    }
}
