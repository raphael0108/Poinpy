using System;
using Poinpy.Core;

namespace Poinpy.Meta
{
    /// <summary>
    /// Logic Gacha thuần (không Unity, không Commit). <see cref="TryPull"/> sửa <see cref="SaveData"/> chỉ khi thành công;
    /// chạy nó trong <see cref="SaveSystem.Transact"/> để ghi đúng một lần (xem <see cref="SaveSystem.TryGachaPull"/>).
    /// </summary>
    public sealed class GachaService
    {
        private const int RarityCount = 4;

        private readonly GachaConfig config;
        private readonly string[][] idsByRarity;
        private readonly IRandom random;

        /// <param name="idsByRarity">Id skin theo độ hiếm (index = (int)Rarity), thường từ <see cref="SkinCatalog.IdsByRarity"/>.</param>
        public GachaService(GachaConfig config, string[][] idsByRarity, IRandom random)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.idsByRarity = new string[RarityCount][];
            for (var r = 0; r < RarityCount; r++)
                this.idsByRarity[r] = idsByRarity != null && r < idsByRarity.Length && idsByRarity[r] != null
                    ? idsByRarity[r] : Array.Empty<string>();
        }

        public GachaConfig Config => config;

        public bool CanAfford(SaveData data, GachaKind kind) => data.coins >= config.Cost(kind);

        /// <summary>
        /// Trừ trọn giá trước; không đủ coin → false và <paramref name="data"/> KHÔNG đổi. Thành công: cập nhật coin
        /// (trừ giá, cộng hoàn tiền), <c>ownedSkins</c>, <c>gachaPity</c>.
        /// </summary>
        public bool TryPull(SaveData data, GachaKind kind, out GachaReport report)
        {
            report = null;
            if (data == null || !HasAnySkin() || !CanAfford(data, kind)) return false;

            var cost = config.Cost(kind);
            var refundEach = config.RefundPerDuplicate(kind);
            var count = config.PullCount(kind);
            var pity = Math.Max(0, data.gachaPity);

            var r = new GachaReport { Kind = kind, Cost = cost, PityBefore = pity, CoinsBefore = data.coins };
            for (var i = 0; i < count; i++)
            {
                var byPity = config.PityPulls > 0 && pity + 1 >= config.PityPulls && HasSkins(Rarity.Legendary);
                var rarity = byPity ? Rarity.Legendary : RollRarity();
                var ids = idsByRarity[(int)rarity];
                var skinId = ids[random.Range(0, ids.Length)];

                pity = rarity == Rarity.Legendary ? 0 : pity + 1;
                var isNew = SkinInventory.Grant(data, skinId);
                var refund = isNew ? 0 : refundEach;
                r.TotalRefund += refund;
                r.Pulls.Add(new GachaPull(skinId, rarity, isNew, refund, byPity));
            }

            data.gachaPity = pity;
            data.stats ??= new PlayerStats();
            data.stats.gachaPulls = (int)Math.Min((long)data.stats.gachaPulls + count, int.MaxValue); // thành tựu "Quay Gacha N lượt"
            data.coins = (int)Math.Min((long)data.coins - cost + r.TotalRefund, int.MaxValue);
            r.PityAfter = pity;
            r.CoinsAfter = data.coins;
            report = r;
            return true;
        }

        /// <summary>Roll độ hiếm theo trọng số tỷ lệ gốc (độ hiếm không có skin hoặc tỷ lệ ≤ 0 bị bỏ qua).</summary>
        public Rarity RollRarity()
        {
            var total = 0f;
            for (var i = 0; i < RarityCount; i++) total += Weight(i);
            if (total <= 0f) return HighestAvailable();

            var roll = random.Value * total;
            var last = -1;
            for (var i = 0; i < RarityCount; i++)
            {
                var w = Weight(i);
                if (w <= 0f) continue;
                last = i;
                if (roll < w) return (Rarity)i;
                roll -= w;
            }
            return (Rarity)last;
        }

        private float Weight(int rarity) =>
            idsByRarity[rarity].Length == 0 || rarity >= config.Rates.Length ? 0f : Math.Max(0f, config.Rates[rarity]);

        private bool HasSkins(Rarity rarity) => idsByRarity[(int)rarity].Length > 0;

        private bool HasAnySkin()
        {
            for (var i = 0; i < RarityCount; i++) if (idsByRarity[i].Length > 0) return true;
            return false;
        }

        private Rarity HighestAvailable()
        {
            for (var i = RarityCount - 1; i >= 0; i--) if (idsByRarity[i].Length > 0) return (Rarity)i;
            return Rarity.Common;
        }
    }
}
