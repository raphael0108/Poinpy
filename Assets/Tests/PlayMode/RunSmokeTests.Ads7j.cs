using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>5 chế độ quảng cáo giả ở bảng Hồi sinh: lượt quảng cáo chỉ mất khi xem đủ; chưa sẵn sàng → nút mờ, đếm ngược vẫn chạy.</summary>
    public partial class RunSmokeTests
    {
        private MockAdMode adModeBefore;
        private bool adModeSaved;

        [TearDown]
        public void RestoreAdMode()
        {
            if (adModeSaved) MockAdService.Mode = adModeBefore;
            adModeSaved = false;
        }

        private void SetAdMode(MockAdMode mode)
        {
            if (!adModeSaved) adModeBefore = MockAdService.Mode;
            adModeSaved = true;
            MockAdService.Mode = mode;
        }

        private static Button ReviveButtonOf(RevivePanel revive) => (Button)typeof(RevivePanel)
            .GetField("reviveButton", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(revive);

        private IEnumerator OpenRevivePanel(PlayerLife life, GameFlowController flow)
        {
            Assert.IsTrue(life.Die(DeathCause.Hazard));
            yield return WaitUntil(() => flow.State == GameFlowState.Reviving, "bảng hồi sinh không mở.");
        }

        [UnityTest]
        public IEnumerator Ads_NotReady_ReviveButtonDimmed_CountdownRuns_NoReviveOnClick()
        {
            SetAdMode(MockAdMode.NotReady);
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var flow = Object.FindObjectOfType<GameFlowController>();
            var revive = Object.FindObjectOfType<RevivePanel>(true);
            yield return OpenRevivePanel(life, flow);

            var button = ReviveButtonOf(revive);
            Assert.IsTrue(button.gameObject.activeSelf, "Nút vẫn hiện (mờ) khi quảng cáo chưa sẵn sàng.");
            Assert.IsFalse(button.interactable);
            Assert.IsTrue(revive.ShowsNoAd);
            StringAssert.Contains(Localization.Get("revive.noad"), button.GetComponentInChildren<TMPro.TMP_Text>().text);

            var fillBefore = revive.RingFill;
            button.onClick.Invoke(); // bị chặn ở GameFlowController
            var t = 0f;
            while (t < 0.4f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(GameFlowState.Reviving, flow.State, "Bấm khi chưa sẵn sàng không được hồi sinh / thoát bảng.");
            Assert.Less(revive.RingFill, fillBefore, "Đếm ngược (vòng) vẫn phải chạy.");

            SetAdMode(MockAdMode.AlwaysSucceed); // quảng cáo tải xong giữa chừng → nút sáng lại
            yield return WaitUntil(() => button.interactable && !revive.ShowsNoAd, "nút không sáng lại khi quảng cáo sẵn sàng.");
            button.onClick.Invoke();
            yield return WaitUntil(() => !life.IsDead, "hồi sinh không chạy sau khi quảng cáo sẵn sàng.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Ads_FailOrCloseEarly_NoReward_NoLostTurn_ThenSuccessRevives()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var flow = Object.FindObjectOfType<GameFlowController>();
            var revive = Object.FindObjectOfType<RevivePanel>(true);
            var button = ReviveButtonOf(revive);
            yield return OpenRevivePanel(life, flow);

            foreach (var mode in new[] { MockAdMode.AlwaysFail, MockAdMode.CloseEarly })
            {
                SetAdMode(mode);
                button.onClick.Invoke();
                yield return WaitUntil(() => button.interactable, $"{mode}: bảng không mở khoá lại sau khi quảng cáo kết thúc.");
                Assert.AreEqual(GameFlowState.Reviving, flow.State, $"{mode}: phải quay lại bảng hồi sinh.");
                Assert.IsTrue(life.IsDead, $"{mode}: không được thưởng hồi sinh.");
                Assert.IsTrue(button.gameObject.activeSelf, $"{mode}: không được mất lượt quảng cáo của run.");
            }

            SetAdMode(MockAdMode.AlwaysSucceed);
            button.onClick.Invoke();
            yield return WaitUntil(() => !life.IsDead, "lượt quảng cáo bị mất sau lỗi/đóng giữa chừng.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Ads_Delay3s_PanelStaysDuringAd_ThenRevives()
        {
            SetAdMode(MockAdMode.Delay3s);
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var flow = Object.FindObjectOfType<GameFlowController>();
            var revive = Object.FindObjectOfType<RevivePanel>(true);
            var ad = Object.FindObjectOfType<MockAdService>();
            var button = ReviveButtonOf(revive);
            yield return OpenRevivePanel(life, flow);

            button.onClick.Invoke();
            Assert.IsTrue(ad.IsShowing);
            Assert.IsFalse(button.interactable, "Đang xem quảng cáo: nút bị khoá.");
            var t = 0f;
            while (t < 1f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(life.IsDead, "Chưa hết 3s thì chưa được hồi sinh.");
            Assert.AreEqual(GameFlowState.Reviving, flow.State);
            yield return WaitUntil(() => !life.IsDead, "hồi sinh không chạy sau khi quảng cáo 3s kết thúc.");
            Assert.IsFalse(ad.IsShowing);
            AssertNoErrors();
        }
    }
}
