using NUnit.Framework;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Tests
{
    public class TimeScaleHoldTests
    {
        [TearDown]
        public void TearDown()
        {
            TimeScaleService.SetHold(false);
            TimeScaleService.SetPaused(false);
            TimeScaleService.ClearSlowMo();
            Time.timeScale = 1f;
        }

        [Test]
        public void Rules_HoldStopsTime_AndBeatsHitStopPromptAndSlowMo()
        {
            Assert.AreEqual(0f, TimeScaleRules.Resolve(false, true, false, 0.1f, false, 0.05f, 0.4f), 0.0001f, "Giữ = đứng hình hẳn.");
            Assert.AreEqual(0f, TimeScaleRules.Resolve(false, true, true, 0.1f, true, 0.05f, 0.4f), 0.0001f, "Giữ thắng hit-stop và khung dừng.");
            Assert.AreEqual(0f, TimeScaleRules.Resolve(true, true, false, 0.1f, false, 0.05f, 0.4f), 0.0001f, "Tạm dừng + giữ vẫn 0.");
            Assert.AreEqual(0.4f, TimeScaleRules.Resolve(false, false, false, 0.1f, false, 0.05f, 0.4f), 0.0001f, "Thả giữ: về slow-mo.");
            Assert.AreEqual(0.05f, TimeScaleRules.Resolve(false, false, false, 0.1f, true, 0.05f, 0.4f), 0.0001f, "Thả giữ: khung dừng cũ vẫn chạy.");
        }

        [Test]
        public void Rules_OldSignatures_MeanNotHeld()
        {
            Assert.AreEqual(0.4f, TimeScaleRules.Resolve(false, false, 0.1f, false, 0.05f, 0.4f), 0.0001f);
            Assert.AreEqual(0.4f, TimeScaleRules.Resolve(false, false, 0.1f, 0.4f), 0.0001f);
        }

        [Test]
        public void Service_HoldIsNotPause_SoAimingStillWorks()
        {
            TimeScaleService.SetHold(true);
            Assert.IsTrue(TimeScaleService.Held);
            Assert.IsFalse(TimeScaleService.Paused, "Giữ KHÔNG bật Paused (PlayerLauncher huỷ ngắm khi Paused).");
            Assert.AreEqual(0f, Time.timeScale, 0.0001f);

            TimeScaleService.SetSlowMo(0.2f);
            Assert.AreEqual(0f, Time.timeScale, 0.0001f, "Ngắm trong lúc giữ không được làm thời gian chạy lại.");

            TimeScaleService.SetHold(false);
            Assert.IsFalse(TimeScaleService.Held);
            Assert.AreEqual(0.2f, Time.timeScale, 0.0001f, "Thả giữ khi còn đang ngắm: về slow-mo ngắm.");
            TimeScaleService.ClearSlowMo();
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
        }

        [Test]
        public void Service_PauseOverHold_ThenUnpause_StaysHeldUntilReleased()
        {
            TimeScaleService.SetHold(true);
            TimeScaleService.SetPaused(true);
            Assert.AreEqual(0f, Time.timeScale, 0.0001f);
            TimeScaleService.SetPaused(false);
            Assert.AreEqual(0f, Time.timeScale, 0.0001f, "Đóng bảng Bỏ qua: vẫn đứng hình chờ kéo.");
            TimeScaleService.SetHold(false);
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
        }
    }
}
