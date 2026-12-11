using System;
using Poinpy.Core;

namespace Poinpy.Meta
{
    /// <summary>Số liệu Gacha chép từ <see cref="GameBalance"/> – bất biến, test dựng thẳng được.</summary>
    public sealed class GachaConfig
    {
        public readonly int SingleCost;
        public readonly int TenCost;
        public readonly int TenCount;
        /// <summary>Tỷ lệ gốc theo độ hiếm (index = (int)Rarity); tổng không cần = 100, roll chuẩn hoá theo tổng.</summary>
        public readonly float[] Rates;
        /// <summary>Chắc chắn Legendary ở lượt thứ N kể từ Legendary gần nhất; ≤ 0 = tắt pity.</summary>
        public readonly int PityPulls;
        public readonly float RefundRatio;

        public GachaConfig(int singleCost, int tenCost, int tenCount, float[] rates, int pityPulls, float refundRatio)
        {
            SingleCost = Math.Max(0, singleCost);
            TenCost = Math.Max(0, tenCost);
            TenCount = Math.Max(1, tenCount);
            Rates = (float[])rates.Clone();
            PityPulls = pityPulls;
            RefundRatio = Math.Max(0f, refundRatio);
        }

        public static GachaConfig FromBalance(GameBalance b) => new GachaConfig(
            b.singlePullCost, b.tenPullCost, b.tenPullCount,
            new[] { b.gachaRates.common, b.gachaRates.rare, b.gachaRates.epic, b.gachaRates.legendary },
            b.pityPulls, b.duplicateRefundRatio);

        public int PullCount(GachaKind kind) => kind == GachaKind.Ten ? TenCount : 1;

        public int Cost(GachaKind kind) => kind == GachaKind.Ten ? TenCost : SingleCost;

        /// <summary>Giá thực mỗi lượt (x10: 4500 / 10 = 450).</summary>
        public int PricePerPull(GachaKind kind) => Cost(kind) / PullCount(kind);

        /// <summary>Hoàn khi trùng, tính trên giá thực mỗi lượt, làm tròn xuống (250 / 225).</summary>
        public int RefundPerDuplicate(GachaKind kind) => (int)Math.Floor(PricePerPull(kind) * (double)RefundRatio);
    }
}
