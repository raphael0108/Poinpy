#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    public partial class RunSmokeTests
    {
        private static FlyingEnemy SpawnGhostInView(float viewportY)
        {
            var cam = Camera.main;
            var y = cam.transform.position.y - cam.orthographicSize + viewportY * 2f * cam.orthographicSize;
            var ghost = Object.Instantiate(LoadEnemyPrefab("Ghost"), new Vector3(cam.transform.position.x, y, 0f), Quaternion.identity);
            var flyer = ghost.GetComponent<FlyingEnemy>();
            SetHover(flyer, y);
            return flyer;
        }

        [UnityTest]
        public IEnumerator EnemyFirstLine_StageStart_HidesLineAndDropsQueue_UnshownKindStaysUnseen()
        {
            yield return EnterGameReady();
            var save = SaveSystem.Instance;
            var showGoal = save.Data.settings.showStageGoal;
            var seenBefore = new System.Collections.Generic.List<string>(save.Data.seenEnemyKinds);
            save.SetShowStageGoal(true);
            save.Data.seenEnemyKinds.Remove("Ghost");
            var started = 0;
            var lineActiveAtStart = true;
            var pendingAtStart = -1;
            EnemyFirstLineView line = null;
            void OnStarted(int index, int total, StageType type, int biome)
            {
                started++;
                lineActiveAtStart = line.gameObject.activeSelf;
                pendingAtStart = line.PendingCount;
            }
            GameEvents.StageStarted += OnStarted;
            try
            {
                var popup = Object.FindObjectOfType<AchievementPopupLayer>();
                var banner = Object.FindObjectOfType<StageGoalBanner>(true);
                var director = Object.FindObjectOfType<EnemyAlertDirector>();
                line = Object.FindObjectOfType<EnemyFirstLineView>(true);
                Assert.IsNotNull(popup);
                Assert.IsNotNull(banner);
                Assert.IsNotNull(director);
                Assert.IsNotNull(line);
                yield return WaitUntil(() => !popup.IsShowing && popup.QueueCount == 0, "popup thành tựu của test trước không hết.");
                foreach (var other in EnemyRegistry.Items.ToArray()) Object.Destroy(other.gameObject);
                yield return null;

                banner.Show(Director.Run.CurrentStageType);
                var flyer = SpawnGhostInView(0.5f);
                yield return WaitUntil(() => director.HasAlerted(flyer), "quái vào khung mà không bật \"!\".");
                Assert.IsTrue(line.IsWaiting, "bảng mục tiêu còn hiện: dòng Ghost xếp hàng chờ");
                CollectionAssert.DoesNotContain(save.Data.seenEnemyKinds, "Ghost", "chưa hiện dòng thì chưa đánh dấu đã gặp");
                Object.Destroy(flyer.gameObject);

                GameEvents.RaisePortalReached();
                yield return PickBuff();
                yield return WaitUntil(() => { banner.Show(Director.Run.CurrentStageType); return started == 1; }, "chưa bắt đầu ải 2.");
                Assert.IsFalse(lineActiveAtStart, "bắt đầu ải mới: ẩn dòng lần đầu gặp quái");
                Assert.AreEqual(0, pendingAtStart, "bắt đầu ải mới: xoá hàng chờ");
                CollectionAssert.DoesNotContain(save.Data.seenEnemyKinds, "Ghost", "dòng Ghost bị bỏ trước khi hiện: không đánh dấu đã gặp");

                yield return WaitUntil(() => !Director.Transitioning && !StageGoalBanner.Blocking, "ải 2 chưa sẵn sàng.");
                foreach (var other in EnemyRegistry.Items.ToArray()) Object.Destroy(other.gameObject);
                yield return null;
                flyer = SpawnGhostInView(0.5f);
                yield return WaitUntil(() => director.HasAlerted(flyer), "Ghost ở ải 2 vào khung mà không bật \"!\".");
                yield return WaitUntil(() => line.IsShowing, "lần sau gặp Ghost vẫn phải hiện dòng lần đầu.");
                Assert.AreEqual(Localization.Get("enemy.first.ghost"), line.CurrentText);
                CollectionAssert.Contains(save.Data.seenEnemyKinds, "Ghost", "dòng đã hiện: đánh dấu đã gặp");
                Object.Destroy(flyer.gameObject);
                yield return WaitUntil(() => !line.gameObject.activeSelf, "dòng lần đầu không tự tắt.");

                var dropped = 0;
                GameEvents.RaisePortalReached();
                yield return PickBuff();
                yield return WaitUntil(() => Director.Transitioning, "chưa chuyển ải.");
                Assert.AreEqual(1, started);
                line.Show(Localization.Get("enemy.first.ghost"));
                line.Show(Localization.Get("enemy.first.ghost"), null, null, () => dropped++);
                Assert.IsTrue(line.IsShowing, "dòng đang hiện trước khi sang ải");
                Assert.AreEqual(1, line.PendingCount);
                yield return WaitUntil(() => started == 2, "chưa bắt đầu ải 3.");
                Assert.IsFalse(lineActiveAtStart, "dòng đang hiện phải ẩn ngay khi bắt đầu ải mới");
                Assert.AreEqual(0, pendingAtStart, "hàng chờ phải xoá khi bắt đầu ải mới");
                Assert.AreEqual(1, dropped, "dòng trong hàng chờ bị bỏ");
                yield return WaitUntil(() => !Director.Transitioning, "ải 3 chưa sẵn sàng.");
                Assert.IsFalse(line.gameObject.activeSelf, "dòng cũ không hiện lại ở ải mới");
                AssertNoErrors();
            }
            finally
            {
                GameEvents.StageStarted -= OnStarted;
                save.SetShowStageGoal(showGoal);
                save.Transact(d => { d.seenEnemyKinds = new System.Collections.Generic.List<string>(seenBefore); return true; });
            }
            yield return DrainAchievementPopups();
        }

        [UnityTest]
        public IEnumerator AchievementPopup_WaitsForStageGoalBanner_ShowsBeforeEnemyFirstLine_NeverTogether()
        {
            yield return EnterGameReady();
            var save = SaveSystem.Instance;
            var showGoal = save.Data.settings.showStageGoal;
            var seenBefore = new System.Collections.Generic.List<string>(save.Data.seenEnemyKinds);
            save.SetShowStageGoal(true);
            save.Data.seenEnemyKinds.Remove("Ghost");
            try
            {
                var popup = Object.FindObjectOfType<AchievementPopupLayer>();
                var banner = Object.FindObjectOfType<StageGoalBanner>(true);
                var director = Object.FindObjectOfType<EnemyAlertDirector>();
                var line = Object.FindObjectOfType<EnemyFirstLineView>(true);
                Assert.IsNotNull(popup);
                Assert.IsNotNull(banner);
                Assert.IsNotNull(director);
                Assert.IsNotNull(line);
                var def = AchievementTable.Current.Find("first_run");
                Assert.IsNotNull(def);
                yield return WaitUntil(() => !popup.IsShowing && popup.QueueCount == 0, "popup thành tựu của test trước không hết.");
                foreach (var other in EnemyRegistry.Items.ToArray()) Object.Destroy(other.gameObject);
                yield return null;

                banner.Show(Director.Run.CurrentStageType);
                Assert.IsTrue(StageGoalBanner.Blocking);
                popup.Enqueue(def);
                yield return null;
                yield return null;
                Assert.IsFalse(popup.IsShowing, "bảng mục tiêu còn hiện: popup thành tựu chờ");
                Assert.AreEqual(1, popup.QueueCount);

                var flyer = SpawnGhostInView(0.5f);
                yield return WaitUntil(() => director.HasAlerted(flyer), "quái vào khung mà không bật \"!\".");
                Assert.IsTrue(line.IsWaiting, "bảng mục tiêu còn hiện: dòng lần đầu chờ");

                var popupShown = false;
                yield return WaitUntil(() =>
                {
                    Assert.IsFalse(popup.IsShowing && banner.IsShowing, "popup hiện chồng bảng mục tiêu");
                    Assert.IsFalse(popup.IsShowing && line.IsShowing, "popup và dòng quái hiện cùng lúc");
                    if (popup.IsShowing) popupShown = true;
                    return line.IsShowing;
                }, "dòng lần đầu không hiện sau popup.");
                Assert.IsTrue(popupShown, "popup thành tựu hiện trước dòng quái");
                Assert.AreEqual(0, popup.QueueCount);
                Assert.AreEqual(Localization.Get("enemy.first.ghost"), line.CurrentText);
                CollectionAssert.Contains(save.Data.seenEnemyKinds, "Ghost");
                Object.Destroy(flyer.gameObject);
                yield return WaitUntil(() => !line.gameObject.activeSelf, "dòng lần đầu không tự tắt.");

                line.Show(Localization.Get("enemy.first.ghost"));
                Assert.IsTrue(line.IsShowing);
                popup.Enqueue(def);
                yield return null;
                Assert.IsFalse(popup.IsShowing, "dòng quái đang hiện: popup chờ");
                yield return WaitUntil(() =>
                {
                    Assert.IsFalse(popup.IsShowing && line.IsShowing, "popup và dòng quái hiện cùng lúc");
                    return popup.IsShowing;
                }, "dòng quái tắt mà popup không hiện.");
                Assert.IsFalse(line.gameObject.activeSelf);
                AssertNoErrors();
            }
            finally
            {
                save.SetShowStageGoal(showGoal);
                save.Transact(d => { d.seenEnemyKinds = new System.Collections.Generic.List<string>(seenBefore); return true; });
            }
            yield return DrainAchievementPopups();
        }
    }
}
#endif
