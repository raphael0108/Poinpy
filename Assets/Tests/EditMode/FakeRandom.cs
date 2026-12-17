using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Tests
{
    public sealed class FakeRandom : IRandom
    {
        private readonly Queue<float> values;
        private readonly float fallback;

        public FakeRandom(float fallback, params float[] first)
        {
            this.fallback = fallback;
            values = new Queue<float>(first);
        }

        public float Value => values.Count > 0 ? values.Dequeue() : fallback;

        public int Range(int min, int maxExclusive) => min;
    }
}
