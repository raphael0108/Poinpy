using System;

namespace Poinpy.Core
{
    /// <summary>Gán độ hiếm mặc định cho 1 skin.</summary>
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
