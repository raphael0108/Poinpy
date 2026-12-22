using System.Collections;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    public partial class RunSmokeTests
    {
        private IEnumerator EnterGameWithRequest(RunRequest request)
        {
            if (Bootstrap.Instance == null)
                SceneManager.LoadScene(SceneId.Boot.ToString());
            else
                Assert.IsTrue(SceneLoader.Load(SceneId.Hub), "SceneLoader.Load(Hub) trả về false.");
            yield return WaitForScene(SceneId.Hub.ToString());
            RunLauncher.Queue(request);
            Assert.IsTrue(SceneLoader.Load(SceneId.Game), "SceneLoader.Load(Game) trả về false.");
            yield return WaitForScene(SceneId.Game.ToString());
            Director = Object.FindObjectOfType<RunDirector>();
            Object.FindObjectOfType<Poinpy.Gameplay.GameCameraRig>()?.SetAspectOverride(PortraitAspect);
            var director = Director;
            yield return WaitUntil(() => director.Stage != null && !director.Transitioning, "ải chưa sẵn sàng.");
        }

        [UnityTest]
        public IEnumerator DevLaunch_StartsAtStageAndBiome_WithCoins_SkipButtonOpensGate()
        {
            DevShortcuts.TestEnabled = true;
            yield return EnterGameWithRequest(new RunRequest(1, 12345, null, new DevLaunch(2, 1, 9)));
            Assert.AreEqual(2, Director.Run.StageIndex, "devStage=3 → ải 3");
            Assert.AreEqual(1, Director.Run.BiomeIndex);
            var session = Object.FindObjectOfType<StageSession>();
            Assert.AreEqual(9, session.RunCoins, "devCoins=9 → 9 coin trong run");

            var button = Object.FindObjectOfType<DevSkipButton>();
            Assert.IsNotNull(button, "bản dev phải có nút DEV: qua ải");
            button.Button.onClick.Invoke();
            var panel = Object.FindObjectOfType<BuffChoicePanel>(true);
            yield return WaitUntil(() => panel.gameObject.activeSelf, "DEV: qua ải phải mở Cổng (cửa hàng buff).");
            Assert.AreEqual(9, Director.Run.CompletedCoins, "coin dev mang sang Cổng");
            yield return PickBuff();
            yield return WaitUntil(() => !Director.Transitioning && Director.Run.StageIndex == 3, "chưa sang ải 4.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Release_IgnoresDevRequest_AndHasNoSkipButton()
        {
            DevShortcuts.TestEnabled = false;
            yield return EnterGameWithRequest(new RunRequest(0, 12345, null, new DevLaunch(2, 1, 9)));
            Assert.AreEqual(0, Director.Run.StageIndex, "bản release không nhảy ải");
            Assert.AreEqual(0, Object.FindObjectOfType<StageSession>().RunCoins, "bản release không cho coin dev");
            Assert.IsNull(Object.FindObjectOfType<DevSkipButton>(true), "bản release không có nút DEV");
            Assert.IsFalse(Director.DevSkipStage());
            AssertNoErrors();
        }
    }
}
