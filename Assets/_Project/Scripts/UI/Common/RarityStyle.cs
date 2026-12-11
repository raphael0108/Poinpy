using System;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Kiểu hiển thị của một độ hiếm (khung, glow, tên). Không phải số gameplay.</summary>
    [Serializable]
    public class RarityStyle
    {
        public Rarity rarity;
        public Color frameColor = Color.white;
        public Color glowColor = Color.white;
        [Range(0f, 1f)] public float glowAlpha;
        public float glowScale = 1f;
        public float glowPulseSpeed = 1f;
        [Tooltip("Key localization tên độ hiếm (strings.csv): rarity.common…")]
        public string nameKey;
        [Tooltip("Thời gian glow dâng lên trước khi lật thẻ Gacha (giây).")]
        public float glowBuildSeconds = 0.5f;
    }
}
