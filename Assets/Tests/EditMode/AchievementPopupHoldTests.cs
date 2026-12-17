using NUnit.Framework;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Popup "Đạt thành tựu!" nằm chờ trong hàng đợi khi có bảng toàn màn (vd. Hoàn thành!) đang mở.</summary>
    public class AchievementPopupHoldTests
    {
        private GameObject host;

        [SetUp]
        public void SetUp()
        {
            while (AchievementPopupLayer.IsHeld) AchievementPopupLayer.Release();
            host = new GameObject("PopupHost");
        }

        [TearDown]
        public void TearDown()
        {
            while (AchievementPopupLayer.IsHeld) AchievementPopupLayer.Release();
            Object.DestroyImmediate(host);
        }

        private static AchievementDef Def(string id) => new AchievementDef(id, AchievementStat.RunsPlayed, 1, 10);

        [Test]
        public void Enqueue_WhileHeld_StaysQueued_UntilReleased()
        {
            var layer = AchievementPopupLayer.Create(host);
            AchievementPopupLayer.Hold();
            layer.Enqueue(Def("first_run"));
            Assert.IsFalse(layer.IsShowing, "Bảng đang mở → popup không hiện.");
            Assert.AreEqual(1, layer.QueueCount);

            layer.Enqueue(Def("first_win"));
            Assert.AreEqual(2, layer.QueueCount, "Nhiều thành tựu cùng chờ, không mất cái nào.");

            AchievementPopupLayer.Release();
            Assert.IsFalse(AchievementPopupLayer.IsHeld, "Đóng bảng → hết giữ; Update của layer sẽ phát hàng đợi.");
        }

        [Test]
        public void Hold_IsCounted_SoNestedPanelsKeepItHeld()
        {
            AchievementPopupLayer.Hold();
            AchievementPopupLayer.Hold();
            AchievementPopupLayer.Release();
            Assert.IsTrue(AchievementPopupLayer.IsHeld);
            AchievementPopupLayer.Release();
            Assert.IsFalse(AchievementPopupLayer.IsHeld);
            AchievementPopupLayer.Release();
            Assert.IsFalse(AchievementPopupLayer.IsHeld, "Release thừa không làm đếm âm.");
        }
    }
}
