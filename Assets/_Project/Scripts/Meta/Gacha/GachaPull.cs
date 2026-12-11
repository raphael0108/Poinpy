using Poinpy.Core;

namespace Poinpy.Meta
{
    /// <summary>Kết quả một lượt quay.</summary>
    public readonly struct GachaPull
    {
        public readonly string SkinId;
        public readonly Rarity Rarity;
        /// <summary>Lần đầu sở hữu skin này (kể cả trong cùng gói x10 – lượt sau trùng lượt trước là trùng).</summary>
        public readonly bool IsNew;
        /// <summary>Coin hoàn vì trùng (0 nếu mới).</summary>
        public readonly int Refund;
        /// <summary>Legendary do bảo đảm (pity) chứ không do roll.</summary>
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
