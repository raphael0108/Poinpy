using NUnit.Framework;
using Poinpy.Core;

namespace Poinpy.Tests
{
    /// <summary>Ánh xạ đường dẫn scene → SceneId (dùng cho Play From Boot).</summary>
    public class SceneLoaderPathTests
    {
        [TestCase("Assets/_Project/Scenes/Boot.unity", SceneId.Boot)]
        [TestCase("Assets/_Project/Scenes/Hub.unity", SceneId.Hub)]
        [TestCase("Assets/_Project/Scenes/Game.unity", SceneId.Game)]
        [TestCase("Assets/_Project/Scenes/Tutorial.unity", SceneId.Tutorial)]
        [TestCase("Assets\\_Project\\Scenes\\Game.unity", SceneId.Game)]
        public void KnownScenes_Map(string path, SceneId expected)
        {
            Assert.IsTrue(SceneLoader.TryGetSceneId(path, out var id));
            Assert.AreEqual(expected, id);
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("Assets/_Project/Scenes/AnimTest.unity")]
        [TestCase("Assets/Scenes/Game.unity")]
        public void OtherScenes_DoNotMap(string path)
        {
            Assert.IsFalse(SceneLoader.TryGetSceneId(path, out _));
        }
    }
}
