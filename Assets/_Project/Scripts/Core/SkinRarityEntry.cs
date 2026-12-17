using System;

namespace Poinpy.Core
{
    [Serializable]
    public class SkinRarityEntry
    {
        public string skinId;
        public Rarity rarity;

        public SkinRarityEntry(string skinId, Rarity rarity)
        {
            this.skinId = skinId;
            this.rarity = rarity;
        }
    }
}
