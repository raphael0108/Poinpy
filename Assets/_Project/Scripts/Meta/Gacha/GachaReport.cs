using System.Collections.Generic;

namespace Poinpy.Meta
{
    /// <summary>Kết quả cả lần quay (x1 hoặc x10) – UI chỉ việc phát lại, save đã ghi xong.</summary>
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
