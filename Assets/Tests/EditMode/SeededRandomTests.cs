using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;

namespace Poinpy.Tests
{
    /// <summary>PCG32 tự viết: tái lập theo seed (cần cho sinh màn và Co-op).</summary>
    public class SeededRandomTests
    {
        private static List<uint> Sequence(int seed, int count)
        {
            var rng = new SeededRandom(seed);
            var list = new List<uint>();
            for (var i = 0; i < count; i++) list.Add(rng.Next());
            return list;
        }

        [Test]
        public void SameSeed_SameSequence()
        {
            CollectionAssert.AreEqual(Sequence(12345, 64), Sequence(12345, 64));
        }

        [Test]
        public void DifferentSeed_DifferentSequence()
        {
            CollectionAssert.AreNotEqual(Sequence(1, 16), Sequence(2, 16));
        }

        [Test]
        public void Range_Int_StaysInBounds_AndCoversAllValues()
        {
            var rng = new SeededRandom(7);
            var seen = new HashSet<int>();
            for (var i = 0; i < 2000; i++)
            {
                var v = rng.Range(3, 8);
                Assert.That(v, Is.InRange(3, 7));
                seen.Add(v);
            }
            Assert.AreEqual(5, seen.Count);
        }

        [Test]
        public void Range_EmptyInterval_ReturnsMin()
        {
            Assert.AreEqual(4, new SeededRandom(1).Range(4, 4));
        }

        [Test]
        public void Value_InUnitInterval_RoughlyUniform()
        {
            var rng = new SeededRandom(99);
            double sum = 0;
            const int n = 20000;
            for (var i = 0; i < n; i++)
            {
                var v = rng.Value;
                Assert.That(v, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
                sum += v;
            }
            Assert.AreEqual(0.5, sum / n, 0.02);
        }

        [Test]
        public void PickWeighted_RespectsWeights_AndSkipsZero()
        {
            var rng = new SeededRandom(5);
            var counts = new int[3];
            var weights = new[] { 1f, 0f, 3f };
            for (var i = 0; i < 8000; i++) counts[rng.PickWeighted(weights)]++;
            Assert.AreEqual(0, counts[1]);
            Assert.AreEqual(3.0, (double)counts[2] / counts[0], 0.3);
        }

        [Test]
        public void PickWeighted_AllZero_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, new SeededRandom(1).PickWeighted(new[] { 0f, 0f }));
        }

        [Test]
        public void SubSeed_StableAndSpread()
        {
            Assert.AreEqual(SeededRandom.SubSeed(10, 2), SeededRandom.SubSeed(10, 2));
            var set = new HashSet<int>();
            for (var stage = 0; stage < 4; stage++) set.Add(SeededRandom.SubSeed(10, stage));
            Assert.AreEqual(4, set.Count, "mỗi ải một seed con khác nhau");
        }

        [Test]
        public void Fork_DoesNotAdvanceParent()
        {
            var a = new SeededRandom(3);
            var b = new SeededRandom(3);
            a.Fork(1).Next();
            Assert.AreEqual(b.Next(), a.Next());
        }
    }
}
