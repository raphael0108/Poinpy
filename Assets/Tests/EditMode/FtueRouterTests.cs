using NUnit.Framework;
using Poinpy.Core;

namespace Poinpy.Tests
{
    /// <summary>Save mới → Tutorial; có tiến trình hoặc đã xong → Hub.</summary>
    public class FtueRouterTests
    {
        private const string Default = "Classic_Cat";

        private static SaveData Fresh() => SaveData.CreateDefault(Default);

        [SetUp]
        public void SetUp()
        {
            FtueRouter.TestOverride = null;
            FtueRouter.ForceFtue = false;
        }

        [TearDown]
        public void TearDown() => SetUp();

        [Test]
        public void FreshSave_GoesToTutorial()
        {
            Assert.AreEqual(SceneId.Tutorial, FtueRouter.FirstScene(Fresh(), Default));
            Assert.IsFalse(FtueRouter.ShouldAutoComplete(Fresh(), Default));
        }

        [Test]
        public void CompletedSave_GoesToHub()
        {
            var d = Fresh();
            d.ftueCompleted = true;
            Assert.AreEqual(SceneId.Hub, FtueRouter.FirstScene(d, Default));
        }

        [TestCase("coins")]
        [TestCase("badges")]
        [TestCase("lastBiome")]
        [TestCase("skin")]
        public void ExistingProgress_AutoCompletesAndGoesToHub(string kind)
        {
            var d = Fresh();
            switch (kind)
            {
                case "coins": d.coins = 1; break;
                case "badges": d.badges = 1; break;
                case "lastBiome": d.lastBiomeIndex = 0; break;
                case "skin": d.ownedSkins.Add("Panda"); break;
            }
            Assert.IsTrue(FtueRouter.HasProgress(d, Default));
            Assert.IsTrue(FtueRouter.ShouldAutoComplete(d, Default));
            Assert.AreEqual(SceneId.Hub, FtueRouter.FirstScene(d, Default));
        }

        [Test]
        public void OnlyDefaultSkin_IsNotProgress()
        {
            Assert.IsFalse(FtueRouter.HasProgress(Fresh(), Default));
        }

        [Test]
        public void ForceFtue_RoutesToTutorialAndSkipsAutoComplete()
        {
            var d = Fresh();
            d.coins = 500;
            FtueRouter.ForceFtue = true;
            Assert.IsFalse(FtueRouter.ShouldAutoComplete(d, Default));
            Assert.AreEqual(SceneId.Tutorial, FtueRouter.FirstScene(d, Default));
        }

        [Test]
        public void TestOverride_Wins()
        {
            FtueRouter.TestOverride = SceneId.Hub;
            Assert.AreEqual(SceneId.Hub, FtueRouter.FirstScene(Fresh(), Default));
        }

        [Test]
        public void NullSave_GoesToHub()
        {
            Assert.AreEqual(SceneId.Hub, FtueRouter.FirstScene(null, Default));
        }
    }
}
