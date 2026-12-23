#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Meta;
using Poinpy.Run;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    public partial class RunSmokeTests
    {
        [UnityTest]
        public IEnumerator AchievementPopup_WaitsWhileGateShopOrReviveIsOpen_ShowsAfterClosing()
        {
            yield return EnterGameReady();
            var popup = Object.FindObjectOfType<AchievementPopupLayer>();
            Assert.IsNotNull(popup, "Bootstrap phải tạo AchievementPopupLayer.");
            yield return WaitUntil(() => !popup.IsShowing && popup.QueueCount == 0, "popup thành tựu của test trước không hết.");
            var def = AchievementTable.Current.Find("first_run");
            Assert.IsNotNull(def);
            var director = Director;
            var shop = Object.FindObjectOfType<BuffChoicePanel>(true);
            var revive = Object.FindObjectOfType<RevivePanel>(true);
            var flow = Object.FindObjectOfType<GameFlowController>();
            var life = Object.FindObjectOfType<PlayerLife>();

            GameEvents.RaisePortalReached();
            yield return WaitUntil(() => shop.gameObject.activeSelf, "cửa hàng ở Cổng không mở.");
            popup.Enqueue(def);
            yield return null;
            yield return null;
            Assert.IsFalse(popup.IsShowing, "Cửa hàng đang mở: popup không được che thẻ.");
            Assert.AreEqual(1, popup.QueueCount);
            yield return PickBuff();
            yield return WaitUntil(() => !shop.gameObject.activeSelf, "cửa hàng không đóng.");
            yield return WaitUntil(() => popup.IsShowing, "đóng cửa hàng mà popup không hiện.");
            yield return WaitUntil(() => !popup.IsShowing && popup.QueueCount == 0, "popup không tự tắt.");
            yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == 1, "chưa sang ải 2.");

            Assert.IsTrue(life.Die(DeathCause.Hazard));
            yield return WaitUntil(() => flow.State == GameFlowState.Reviving, "bảng hồi sinh không mở.");
            Assert.IsTrue(revive.gameObject.activeSelf);
            popup.Enqueue(def);
            yield return null;
            yield return null;
            Assert.IsFalse(popup.IsShowing, "Bảng hồi sinh đang mở: popup xếp hàng chờ.");
            Assert.AreEqual(1, popup.QueueCount);
            revive.Hide();
            yield return WaitUntil(() => popup.IsShowing, "đóng bảng hồi sinh mà popup không hiện.");
            Assert.IsFalse(AchievementPopupLayer.IsHeld);
            AssertNoErrors();
            yield return DrainAchievementPopups();
        }
    }
}
#endif
