using System;
using Poinpy.Core;

namespace Poinpy.Meta
{
    public sealed class ShopService
    {
        private readonly RarityValues prices;

        public ShopService(RarityValues prices) => this.prices = prices ?? throw new ArgumentNullException(nameof(prices));

        public static ShopService FromBalance(GameBalance balance) => new ShopService(balance.shopPrices);

        public int Price(Rarity rarity) => (int)prices[rarity];

        public ShopResult TryBuy(SaveData data, SkinDefinition skin) =>
            skin == null ? ShopResult.Unknown : TryBuy(data, skin.skinId, skin.rarity);

        public ShopResult TryBuy(SaveData data, string skinId, Rarity rarity)
        {
            if (data == null || string.IsNullOrEmpty(skinId)) return ShopResult.Unknown;
            if (SkinInventory.Owns(data, skinId)) return ShopResult.AlreadyOwned;
            var price = Price(rarity);
            if (data.coins < price) return ShopResult.NotEnoughCoins;
            data.coins -= price;
            SkinInventory.Grant(data, skinId);
            return ShopResult.Ok;
        }
    }
}
