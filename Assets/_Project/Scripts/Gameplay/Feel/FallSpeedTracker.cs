using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Nhớ tốc độ rơi của vài bước vật lý gần nhất. Vật lý đã triệt vận tốc khi chạm đất nên lúc nhận sự kiện "đáp" vận tốc đã ~0;
    /// lấy đỉnh trong cửa sổ để biết lúc chạm rơi nhanh cỡ nào.
    /// </summary>
    public sealed class FallSpeedTracker
    {
        private const int Window = 4;
        private readonly float[] samples = new float[Window];
        private int next;

        /// <summary>Ghi vận tốc dọc của bước này (chỉ tính phần đi xuống).</summary>
        public void Record(float velocityY)
        {
            samples[next] = Mathf.Max(0f, -velocityY);
            next = (next + 1) % Window;
        }

        public float Peak
        {
            get
            {
                var peak = 0f;
                foreach (var s in samples) peak = Mathf.Max(peak, s);
                return peak;
            }
        }

        public void Clear()
        {
            for (var i = 0; i < Window; i++) samples[i] = 0f;
            next = 0;
        }
    }
}
