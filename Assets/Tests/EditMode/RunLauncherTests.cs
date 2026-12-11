using NUnit.Framework;
using Poinpy.Run;

namespace Poinpy.Tests
{
    /// <summary>RunLauncher.Prepare: chọn biome run sau + seed truyền nguyên vẹn; handoff chỉ dùng được một lần.</summary>
    public class RunLauncherTests
    {
        [TearDown]
        public void TearDown() => RunLauncher.Clear();

        [Test]
        public void Prepare_FirstRun_IsGardenWithGivenSeed()
        {
            var request = RunLauncher.Prepare(1, -1, 2, 777);
            Assert.AreEqual(0, request.BiomeIndex);
            Assert.AreEqual(777, request.Seed);
        }

        [Test]
        public void Prepare_NeverRepeatsLastBiome_WhenTwoUnlocked()
        {
            for (var seed = 0; seed < 100; seed++)
                Assert.AreNotEqual(0, RunLauncher.Prepare(2, 0, 2, seed).BiomeIndex, $"seed {seed}");
        }

        [Test]
        public void TryConsume_IsOneShot()
        {
            Assert.IsFalse(RunLauncher.TryConsume(out _));
            RunLauncher.Begin(null, debugSeed: 5);
            Assert.IsTrue(RunLauncher.HasPending);
            Assert.IsTrue(RunLauncher.TryConsume(out var request));
            Assert.AreEqual(5, request.Seed);
            Assert.IsFalse(RunLauncher.TryConsume(out _));
        }
    }
}
