using System;
using System.Collections.Generic;

namespace Poinpy.Core
{
    /// <summary>
    /// Bộ sinh số giả ngẫu nhiên PCG32 tự viết: cùng seed → cùng chuỗi trên mọi nền tảng/phiên bản Unity
    /// (không dùng <c>UnityEngine.Random</c> / <c>System.Random</c>). Dùng cho sinh màn, chọn buff, chọn biome;
    /// Chế độ Co-op đồng bộ chỉ cần seed.
    /// </summary>
    public sealed class SeededRandom : IRandom
    {
        private const ulong Multiplier = 6364136223846793005UL;
        private const ulong Stream = 1442695040888963407UL;

        private ulong state;

        public SeededRandom(int seed)
        {
            state = 0UL;
            Next();
            state += unchecked((ulong)(uint)seed) * 0x9E3779B97F4A7C15UL;
            Next();
        }

        /// <summary>Seed con ổn định từ seed cha + muối (vd. seed run + chỉ số ải).</summary>
        public static int SubSeed(int seed, int salt)
        {
            unchecked
            {
                var h = (uint)seed * 0x9E3779B1u ^ (uint)(salt + 0x7F4A7C15) * 0x85EBCA6Bu;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return (int)h;
            }
        }

        /// <summary>Random mới độc lập, dẫn xuất từ seed gốc (không làm xê dịch chuỗi hiện tại).</summary>
        public SeededRandom Fork(int salt) => new SeededRandom(SubSeed((int)(state >> 32), salt));

        public uint Next()
        {
            unchecked
            {
                var old = state;
                state = old * Multiplier + Stream;
                var xorShifted = (uint)(((old >> 18) ^ old) >> 27);
                var rot = (int)(old >> 59);
                return (xorShifted >> rot) | (xorShifted << ((32 - rot) & 31));
            }
        }

        /// <summary>Số thực trong [0, 1).</summary>
        public float Value => (Next() >> 8) * (1f / (1 << 24));

        /// <summary>Số nguyên trong [min, maxExclusive).</summary>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min) return min;
            var span = (uint)(maxExclusive - min);
            var threshold = (uint)(-(int)span) % span; // bỏ vùng lệch (rejection sampling)
            uint r;
            do { r = Next(); } while (r < threshold);
            return min + (int)(r % span);
        }

        public float Range(float min, float max) => min + (max - min) * Value;

        public bool Chance(float probability) => Value < probability;

        /// <summary>Chỉ số theo trọng số (trọng số ≤ 0 bị bỏ qua); -1 nếu tổng trọng số = 0.</summary>
        public int PickWeighted(IReadOnlyList<float> weights)
        {
            var total = 0f;
            for (var i = 0; i < weights.Count; i++) total += Math.Max(0f, weights[i]);
            if (total <= 0f) return -1;

            var roll = Value * total;
            var last = -1;
            for (var i = 0; i < weights.Count; i++)
            {
                var w = Math.Max(0f, weights[i]);
                if (w <= 0f) continue;
                last = i;
                if (roll < w) return i;
                roll -= w;
            }
            return last;
        }

        public T Pick<T>(IReadOnlyList<T> items) => items.Count == 0 ? default : items[Range(0, items.Count)];
    }
}
