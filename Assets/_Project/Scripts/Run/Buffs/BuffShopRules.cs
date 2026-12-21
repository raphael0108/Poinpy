using System;
using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Run
{
    public readonly struct BuffShopRules
    {
        private readonly int[] basePrices;
        public readonly int IncreasePerOwned;

        public BuffShopRules(int[] basePrices, int increasePerOwned)
        {
            this.basePrices = basePrices ?? Array.Empty<int>();
            IncreasePerOwned = Math.Max(0, increasePerOwned);
        }

        public static BuffShopRules FromBalance(GameBalance b) => new BuffShopRules(b.buffPrices, b.buffPriceIncreasePerOwned);

        public int BasePrice(BuffEffect effect)
        {
            var index = (int)effect;
            return basePrices != null && index >= 0 && index < basePrices.Length ? Math.Max(0, basePrices[index]) : 0;
        }

        public int PriceFor(BuffEffect effect, int owned) => BasePrice(effect) + Math.Max(0, owned) * IncreasePerOwned;

        public static bool CanAfford(int coins, int price) => price <= 0 || coins >= price;

        public List<BuffPrice> Quote(IReadOnlyList<RoguelikeBuff> choices, RunBuffs owned, int coins)
        {
            var prices = new List<BuffPrice>(choices.Count);
            foreach (var buff in choices)
            {
                var amount = PriceFor(buff.effect, owned != null ? owned.Count(buff.effect) : 0);
                prices.Add(new BuffPrice(amount, false, CanAfford(coins, amount)));
            }
            return prices;
        }

        public static List<BuffPrice> QuoteFlat(int count, int price, int coins, bool guaranteeFree)
        {
            var prices = new List<BuffPrice>(count);
            var affordable = CanAfford(coins, price);
            for (var i = 0; i < count; i++)
                prices.Add(new BuffPrice(price, guaranteeFree && !affordable && i == 0, affordable));
            return prices;
        }

        public static bool AnyAffordable(IReadOnlyList<BuffPrice> prices)
        {
            foreach (var price in prices) if (price.Affordable) return true;
            return false;
        }
    }
}
