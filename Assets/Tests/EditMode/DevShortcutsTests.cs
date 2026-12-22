using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEditor;

namespace Poinpy.Tests
{
    public class DevShortcutsTests
    {
        private const string FullUrl = "https://x.itch.io/poinpy/index.html?devStage=3&devBiome=2&devCoins=15";

        [TearDown]
        public void TearDown()
        {
            DevShortcuts.TestEnabled = null;
            RunLauncher.Clear();
        }

        [Test]
        public void Parse_ReadsStageBiomeCoins()
        {
            Assert.IsTrue(DevShortcuts.TryParse(FullUrl, 4, out var launch));
            Assert.AreEqual(2, launch.StageIndex);
            Assert.AreEqual(2, launch.BiomeIndex);
            Assert.AreEqual(15, launch.Coins);
        }

        [TestCase("https://a/b?devStage=1", 0, 0, 0)]
        [TestCase("https://a/b?devCoins=7#top", 0, 0, 7)]
        [TestCase("https://a/b?x=1&DEVSTAGE=9&devBiome=-3&devCoins=-2", 3, 0, 0)]
        [TestCase("https://a/b?devStage=0&devBiome=1", 0, 1, 0)]
        public void Parse_DefaultsAndClamps(string url, int stage, int biome, int coins)
        {
            Assert.IsTrue(DevShortcuts.TryParse(url, 4, out var launch));
            Assert.AreEqual(stage, launch.StageIndex);
            Assert.AreEqual(biome, launch.BiomeIndex);
            Assert.AreEqual(coins, launch.Coins);
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("https://a/b")]
        [TestCase("https://a/b?seed=3&devStage=abc")]
        public void Parse_NoDevParams_IsNotALaunch(string url) =>
            Assert.IsFalse(DevShortcuts.TryParse(url, 4, out _));

        [Test]
        public void Release_DoesNotReadDevParams()
        {
            Assert.IsFalse(DevShortcuts.TryRead(FullUrl, developmentBuild: false, 4, out var launch));
            Assert.AreEqual(default(DevLaunch), launch);
            Assert.IsTrue(DevShortcuts.TryRead(FullUrl, developmentBuild: true, 4, out _));
        }

        [Test]
        public void OnlyDevelopmentPlayer_EnablesShortcuts()
        {
            Assert.IsFalse(DevShortcuts.IsDevelopmentBuild, "chỉ bật khi DEVELOPMENT_BUILD và không phải Editor");
            Assert.IsFalse(DevShortcuts.Enabled);
            DevShortcuts.TestEnabled = false;
            Assert.IsFalse(RunLauncher.TryQueueDev(4));
            Assert.IsFalse(RunLauncher.HasPending);
        }

        [Test]
        public void ReleaseBuildOptions_AreNotDevelopment()
        {
            Assert.IsFalse(WebGLBuild.OptionsFor(development: false).HasFlag(BuildOptions.Development),
                "bản release không có DEVELOPMENT_BUILD nên DevShortcuts.IsDevelopmentBuild = false");
            Assert.IsTrue(WebGLBuild.OptionsFor(development: true).HasFlag(BuildOptions.Development));
        }

        [Test]
        public void RunState_DevStartAt_SetsStageAndCoins()
        {
            var run = new RunState(0, 1, 4, default);
            run.DevStartAt(9, 12);
            Assert.AreEqual(3, run.StageIndex);
            Assert.AreEqual(12, run.CompletedCoins);
            Assert.IsTrue(run.TrySpend(5));
            Assert.AreEqual(7, run.CompletedCoins);
        }
    }
}
