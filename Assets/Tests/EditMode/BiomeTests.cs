using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;

namespace Poinpy.Tests
{
    /// <summary>Chọn biome run sau và mở khoá tuần tự.</summary>
    public class BiomeTests
    {
        [Test]
        public void Pick_FirstRun_IsGarden()
        {
            Assert.AreEqual(0, BiomeSelector.Pick(1, -1, 2, new SeededRandom(1)));
            Assert.AreEqual(0, BiomeSelector.Pick(3, -1, 2, new SeededRandom(1)), "chưa có run trước → Khu Vườn");
        }

        [Test]
        public void Pick_OnlyOneUnlocked_RepeatsGarden()
        {
            for (var seed = 0; seed < 20; seed++)
                Assert.AreEqual(0, BiomeSelector.Pick(1, 0, 2, new SeededRandom(seed)));
        }

        [Test]
        public void Pick_TwoUnlocked_NeverRepeatsLast()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                Assert.AreEqual(1, BiomeSelector.Pick(2, 0, 2, new SeededRandom(seed)));
                Assert.AreEqual(0, BiomeSelector.Pick(2, 1, 2, new SeededRandom(seed)));
            }
        }

        [Test]
        public void Pick_ThreeUnlocked_ExcludesLast_AndCoversOthers()
        {
            var seen = new HashSet<int>();
            for (var seed = 0; seed < 200; seed++)
            {
                var picked = BiomeSelector.Pick(3, 1, 2, new SeededRandom(seed));
                Assert.AreNotEqual(1, picked);
                Assert.That(picked, Is.InRange(0, 2));
                seen.Add(picked);
            }
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, seen);
        }

        [Test]
        public void Pick_RespectsNoRepeatThreshold()
        {
            // Ngưỡng 3: mới mở 2 biome thì được trùng.
            var seen = new HashSet<int>();
            for (var seed = 0; seed < 200; seed++) seen.Add(BiomeSelector.Pick(2, 0, 3, new SeededRandom(seed)));
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, seen);
        }

        [Test]
        public void Pick_SameSeed_SameBiome()
        {
            Assert.AreEqual(BiomeSelector.Pick(3, 0, 2, new SeededRandom(9)), BiomeSelector.Pick(3, 0, 2, new SeededRandom(9)));
        }

        [TestCase(0, 1, 3, 2)] // thắng biome mới nhất → mở kế
        [TestCase(1, 2, 3, 3)]
        [TestCase(0, 2, 3, 2)] // thắng biome cũ → không mở thêm
        [TestCase(2, 3, 3, 3)] // đã mở hết
        [TestCase(1, 1, 3, 1)] // (không thể xảy ra) biome chưa mở
        public void OnRunWon_UnlocksNextOnlyFromNewest(int biome, int unlocked, int total, int expected)
        {
            Assert.AreEqual(expected, BiomeProgress.OnRunWon(biome, unlocked, total));
        }
    }
}
