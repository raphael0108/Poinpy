#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    public partial class RunSmokeTests
    {
        [UnityTest]
        public IEnumerator AchievementPopup_WaitsForStageGoalBanner_NeverTogether()
        {
            yield return EnterGameReady();
            var save = SaveSystem.Instance;
            var showGoal = save.Data.settings.showStageGoal;
            save.SetShowStageGoal(true);
            try
            {
                var popup = Object.FindObjectOfType<AchievementPopupLayer>();
                var banner = Object.FindObjectOfType<StageGoalBanner>(true);
                Assert.IsNotNull(popup);
                Assert.IsNotNull(banner);
                var def = AchievementTable.Current.Find("first_run");
                Assert.IsNotNull(def);
                yield return WaitUntil(() => !popup.IsShowing && popup.QueueCount == 0, "popup thành tựu của test trước không hết.");

                banner.Show(Director.Run.CurrentStageType);
                Assert.IsTrue(StageGoalBanner.Blocking);
                popup.Enqueue(def);
                yield return null;
                yield return null;
                Assert.IsFalse(popup.IsShowing, "bảng mục tiêu còn hiện: popup thành tựu chờ");
                Assert.AreEqual(1, popup.QueueCount);

                yield return WaitUntil(() =>
                {
                    Assert.IsFalse(popup.IsShowing && StageGoalBanner.Blocking, "popup hiện chồng bảng mục tiêu");
                    return popup.IsShowing;
                }, "bảng mục tiêu tắt mà popup thành tựu không hiện.");
                Assert.IsFalse(StageGoalBanner.Blocking);
                Assert.AreEqual(0, popup.QueueCount);
                AssertNoErrors();
            }
            finally
            {
                save.SetShowStageGoal(showGoal);
            }
            yield return DrainAchievementPopups();
        }
    }
}
#endif
