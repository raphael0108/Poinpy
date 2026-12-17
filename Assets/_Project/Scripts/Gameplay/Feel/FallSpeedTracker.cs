using UnityEngine;

namespace Poinpy.Gameplay
{
    public sealed class FallSpeedTracker
    {
        private const int Window = 4;
        private readonly float[] samples = new float[Window];
        private int next;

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
