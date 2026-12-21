#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    public partial class RunSmokeTests
    {
        private static void SetHover(FlyingEnemy flyer, float y) =>
            typeof(FlyingEnemy).GetField("baseY", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(flyer, y);

        [UnityTest]
        public IEnumerator EnemyAlert_ExclamationOnEnter_ArrowForFlyerAbove_FirstLineOncePerKind()
        {
            yield return EnterGameReady();
            var save = SaveSystem.Instance;
            var showGoal = save.Data.settings.showStageGoal;
            var seenBefore = new System.Collections.Generic.List<string>(save.Data.seenEnemyKinds);
            save.SetShowStageGoal(false);
            save.Data.seenEnemyKinds.Remove("Ghost");
            try
            {
                var director = Object.FindObjectOfType<EnemyAlertDirector>();
                Assert.IsNotNull(director, "Game chưa có EnemyAlertDirector – chạy Poinpy/Build/Game UI.");
                Assert.IsTrue(director.AnnounceFirstKinds);
                var line = Object.FindObjectOfType<EnemyFirstLineView>(true);
                Assert.IsNotNull(line, "Game chưa có dòng lần đầu gặp quái.");
                var arrows = Object.FindObjectOfType<EnemyEdgeArrows>(true);
                Assert.IsNotNull(arrows);
                var sightings = new System.Collections.Generic.List<string>();
                director.FirstSighting += sightings.Add;

                foreach (var other in EnemyRegistry.Items.ToArray()) Object.Destroy(other.gameObject);
                yield return null;
                yield return null;
                Assert.AreEqual(0, director.ActiveArrowCount);

                var feel = FeelConfig.Current;
                var cam = Camera.main;
                var life = Object.FindObjectOfType<PlayerLife>();
                var top = cam.transform.position.y + cam.orthographicSize;
                var x = cam.transform.position.x + (life.transform.position.x > cam.transform.position.x ? -2.5f : 2.5f);

                var ghost = Object.Instantiate(LoadEnemyPrefab("Ghost"), new Vector3(x, top + 2f, 0f), Quaternion.identity);
                var flyer = ghost.GetComponent<FlyingEnemy>();
                Assert.AreEqual("Ghost", flyer.KindId);
                yield return new WaitForFixedUpdate();
                SetHover(flyer, top + 2f);
                yield return WaitUntil(() => director.ActiveArrowCount == 1, "quái bay ngay trên mép màn mà không có mũi tên.");
                Assert.IsFalse(director.HasAlerted(flyer), "ngoài khung chưa bật \"!\"");
                var arrowPos = arrows.ViewportOf(0);
                var safe = feel.enemyArrowSafeViewport;
                Assert.AreEqual(safe.yMax, arrowPos.y, 1e-3f, "quái ở trên: mũi tên kẹp ở mép trên vùng an toàn");
                Assert.That(arrows.AngleOf(0), Is.InRange(20f, 160f), "mũi tên chỉ lên phía quái");
                Assert.IsFalse(line.IsShowing, "chưa vào khung thì chưa hiện dòng");

                SetHover(flyer, top + feel.enemyArrowLookAhead + 4f);
                yield return WaitUntil(() => director.ActiveArrowCount == 0, "quái ngoài lookAhead mà vẫn có mũi tên.");

                SetHover(flyer, top - cam.orthographicSize * 0.6f);
                yield return WaitUntil(() => director.HasAlerted(flyer), "quái vào khung mà không bật \"!\".");
                Assert.AreEqual(1, director.ActiveMarkCount, "một dấu \"!\" trên đầu");
                Assert.AreEqual(0, director.ActiveArrowCount, "vào khung thì tắt mũi tên");
                Assert.IsTrue(line.IsShowing, "lần đầu gặp Ghost: hiện 1 dòng");
                Assert.AreEqual(Localization.Get("enemy.first.ghost"), line.CurrentText);
                Assert.AreNotEqual("enemy.first.ghost", line.CurrentText, "thiếu chữ");
                CollectionAssert.AreEqual(new[] { "Ghost" }, sightings);
                CollectionAssert.Contains(save.Data.seenEnemyKinds, "Ghost", "đã ghi vào save");
                Assert.AreEqual(1f, Time.timeScale, "không dừng game");

                var second = Object.Instantiate(LoadEnemyPrefab("Ghost"), new Vector3(x, top - cam.orthographicSize * 0.5f, 0f), Quaternion.identity);
                var secondFlyer = second.GetComponent<FlyingEnemy>();
                yield return WaitUntil(() => director.HasAlerted(secondFlyer), "con thứ hai vào khung mà không bật \"!\".");
                Assert.AreEqual(2, director.ActiveMarkCount, "mỗi con một dấu \"!\"");
                CollectionAssert.AreEqual(new[] { "Ghost" }, sightings, "dòng lần đầu chỉ một lần mỗi loại");
                Assert.AreEqual(0, line.PendingCount);

                var alerted = director.AlertedCount;
                yield return WaitUntil(() => director.ActiveMarkCount == 0, "dấu \"!\" không tự tắt.");
                Assert.AreEqual(alerted, director.AlertedCount, "không bật lại \"!\" cho con đã báo");
                yield return WaitUntil(() => !line.IsShowing, "dòng lần đầu không tự tắt.");

                director.FirstSighting -= sightings.Add;
                Object.Destroy(ghost);
                Object.Destroy(second);
                AssertNoErrors();
            }
            finally
            {
                save.SetShowStageGoal(showGoal);
                save.Transact(d => { d.seenEnemyKinds = new System.Collections.Generic.List<string>(seenBefore); return true; });
            }
        }
    }
}
#endif
