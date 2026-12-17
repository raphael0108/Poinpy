using System.Collections.Generic;

namespace Poinpy.Core
{
    public class SfxThrottle
    {
        private readonly Dictionary<int, float> lastPlayed = new Dictionary<int, float>();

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
