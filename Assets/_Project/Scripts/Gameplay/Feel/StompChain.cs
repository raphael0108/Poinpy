namespace Poinpy.Gameplay
{
    /// <summary>
    /// Chuỗi dẫm liên tiếp: chỉ lần dẫm đầu tiên kể từ lần chạm đất / hồi sinh cuối cùng được hit-stop;
    /// dẫm tiếp trên không (combo) thì không, để nhịp combo không bị khựng.
    /// </summary>
    public sealed class StompChain
    {
        private bool stomped;

        /// <returns>true nếu đây là lần dẫm đầu của chuỗi (được hit-stop).</returns>
        public bool RegisterStomp()
        {
            var first = !stomped;
            stomped = true;
            return first;
        }

        /// <summary>Chạm đất hoặc hồi sinh: chuỗi mới.</summary>
        public void Reset() => stomped = false;
    }
}
