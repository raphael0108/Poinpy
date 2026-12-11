using System;

namespace Poinpy.Core
{
    /// <summary>Một giá trị số cho mỗi độ hiếm (tỷ lệ gacha, giá shop...).</summary>
    [Serializable]
    public class RarityValues
    {
        public float common;
        public float rare;
        public float epic;
        public float legendary;

        public RarityValues(float common, float rare, float epic, float legendary)
        {
            this.common = common;
            this.rare = rare;
            this.epic = epic;
            this.legendary = legendary;
        }

        public float this[Rarity rarity]
        {
            get
            {
                switch (rarity)
                {
                    case Rarity.Common: return common;
                    case Rarity.Rare: return rare;
                    case Rarity.Epic: return epic;
                    case Rarity.Legendary: return legendary;
                    default: throw new ArgumentOutOfRangeException(nameof(rarity), rarity, null);
                }
            }
        }

        public float Sum => common + rare + epic + legendary;
    }
}
