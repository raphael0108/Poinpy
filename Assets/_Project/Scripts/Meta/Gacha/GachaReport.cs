using System.Collections.Generic;

namespace Poinpy.Meta
{
    public sealed class GachaReport
    {
        public GachaKind Kind;
        public int Cost;
        public List<GachaPull> Pulls = new List<GachaPull>();
        public int TotalRefund;
        public int PityBefore;
        public int PityAfter;
        public int CoinsBefore;
        public int CoinsAfter;
    }
}
