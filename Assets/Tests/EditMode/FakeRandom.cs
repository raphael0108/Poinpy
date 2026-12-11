using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Tests
{
    /// <summary>IRandom cho test: <see cref="Value"/> lấy lần lượt từ danh sách rồi lặp <c>fallback</c>; <see cref="Range"/> luôn trả min (skin đầu tiên của độ hiếm).</summary>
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
