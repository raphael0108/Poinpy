using Poinpy.Core;

namespace Poinpy.Meta
{
    public readonly struct GachaPull
    {
        public readonly string SkinId;
        public readonly Rarity Rarity;
        public readonly bool IsNew;
        public readonly int Refund;
        public readonly bool ByPity;

        public GachaPull(string skinId, Rarity rarity, bool isNew, int refund, bool byPity)
        {
            SkinId = skinId;
            Rarity = rarity;
            IsNew = isNew;
            Refund = refund;
            ByPity = byPity;
        }
    }
}
