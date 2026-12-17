using System;
using Poinpy.Core;

namespace Poinpy.Meta
{
    public sealed class GachaConfig
    {
        public readonly int SingleCost;
        public readonly int TenCost;
        public readonly int TenCount;
        public readonly float[] Rates;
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

        public int PricePerPull(GachaKind kind) => Cost(kind) / PullCount(kind);

        public int RefundPerDuplicate(GachaKind kind) => (int)Math.Floor(PricePerPull(kind) * (double)RefundRatio);
    }
}
