using System.Collections.Generic;

namespace Poinpy.Core
{
    /// <summary>Chống dồn tiếng: khoảng nghỉ tối thiểu giữa hai lần phát cùng một âm + giới hạn số tiếng cùng id phát đồng thời.</summary>
    public class SfxThrottle
    {
        private readonly Dictionary<int, float> lastPlayed = new Dictionary<int, float>();

        /// <summary>true = được phát (và ghi nhận thời điểm). <paramref name="maxVoices"/> ≤ 0 = không giới hạn.</summary>
        public bool TryPlay(int id, float now, float cooldown, int maxVoices, int activeVoices)
        {
            if (maxVoices > 0 && activeVoices >= maxVoices) return false;
            if (cooldown > 0f && lastPlayed.TryGetValue(id, out var last) && now - last < cooldown) return false;
            lastPlayed[id] = now;
            return true;
        }

        public void Clear() => lastPlayed.Clear();
    }
}
