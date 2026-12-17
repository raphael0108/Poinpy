#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>
    /// Từ lúc chạm Cổng tới khi ải mới hiện xong, player được bảo vệ (PlayerLife.IsPortalProtected): Die() luôn false với mọi nguyên nhân
    /// và không tốn khiên / mạng dự phòng. BossStrike/BossShockwave không dùng vật lý nên trước đây vẫn giết được player đang bị hút vào Cổng.
    /// </summary>
    public partial class RunSmokeTests
    {
        [UnityTest]
        public IEnumerator PortalProtection_BossStage_StrikeAndShockwaveDuringPull_RunStillWins_NoRevive_NothingSpent()
        {
            yield return EnterGameWithSkin("Golden_King");
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();
            var flow = Object.FindObjectOfType<GameFlowController>();
            var revive = Object.FindObjectOfType<Poinpy.UI.RevivePanel>(true);
            var shield = director.Shield;

            // Tới ải Boss (ải cuối).
            for (var i = 1; i < director.Run.StageCount; i++)
            {
                GameEvents.RaisePortalReached();
                yield return PickBuff();
                var expected = i;
                yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == expected, $"chưa sang ải {expected}.");
                yield return null;
            }
            Assert.AreEqual(StageType.Boss, director.Run.CurrentStageType, "ải cuối phải là ải Boss.");
            var boss = Object.FindObjectOfType<BossController>();
            Assert.IsNotNull(boss, "ải Boss chưa có boss – chạy Gameplay Prefabs + Run Data.");
            Assert.IsFalse(life.IsDead, "player đã chết trước khi chạm Cổng (test không còn ý nghĩa)." + DeathProbe.Report());

            director.Run.Buffs.Add(BuffEffect.ExtraLife);
            var livesBefore = director.Run.Buffs.ExtraLivesRemaining;
            var shieldBefore = shield.Charges.Remaining;
            Assert.AreEqual(1, livesBefore);
            Assert.Greater(shieldBefore, 0, "Golden_King phải có khiên ở ải Boss.");

            // Chạm Cổng, rồi trong lúc bị hút: chiêu boss (không dùng vật lý) trúng ngay người player.
            GameEvents.RaisePortalReached();
            Assert.IsTrue(life.IsPortalProtected);
            var here = (Vector2)life.transform.position;
            var parent = boss.transform.parent;
            var camera = Camera.main;
            BossStrike.Spawn(parent, here, Vector2.zero, new Vector2(3f, 3f), 2f, camera, life, Color.red);
            BossShockwave.Spawn(parent, here.x - 0.5f, here.x + 5f, here.y, 3f, 0.5f, life, Color.red);

            var end = Time.realtimeSinceStartup + Mathf.Max(0.6f, FeelConfig.Current.portalPullSeconds + 0.3f);
            while (Time.realtimeSinceStartup < end)
            {
                Assert.IsFalse(life.IsDead, "chiêu boss giết được player đang bị hút vào Cổng." + DeathProbe.Report());
                yield return null;
            }

            yield return WaitUntil(() => director.Run.Finished, "run chưa kết thúc sau Portal cuối.");
            yield return WaitUntil(() => flow.State == GameFlowState.RunComplete, "run không sang màn hoàn thành.");
            Assert.IsTrue(director.Run.Won, "Chạm Cổng ải Boss rồi bị chiêu trúng: run phải THẮNG." + DeathProbe.Report());
            Assert.IsFalse(life.IsDead);
            Assert.AreNotEqual(GameFlowState.Reviving, flow.State);
            Assert.IsFalse(revive.gameObject.activeSelf, "Không được hiện bảng hồi sinh khi đã chạm Cổng.");
            Assert.AreEqual(livesBefore, director.Run.Buffs.ExtraLivesRemaining, "Mất mạng dự phòng dù đã chạm Cổng.");
            Assert.AreEqual(shieldBefore, shield.Charges.Remaining, "Mất khiên dù đã chạm Cổng.");
            AssertNoErrors();
            yield return DrainAchievementPopups();
        }

        /// <summary>
        /// Thắng run có thể mở thành tựu (first_win): popup bị giữ trong hàng đợi bởi bảng Hoàn thành rồi hiện ở test kế tiếp, làm hỏng test
        /// đọc tiêu đề popup. Về Hub (bảng đóng → hết giữ) rồi chờ popup hiện xong.
        /// </summary>
        private static IEnumerator DrainAchievementPopups()
        {
            var popup = Object.FindObjectOfType<Poinpy.UI.AchievementPopupLayer>();
            if (popup == null) yield break;
            Assert.IsTrue(SceneLoader.Load(SceneId.Hub), "SceneLoader.Load(Hub) trả về false.");
            yield return WaitForScene(SceneId.Hub.ToString());
            yield return WaitUntil(() => !popup.IsShowing && popup.QueueCount == 0, "popup thành tựu còn sót lại sau test.");
        }

        [UnityTest]
        public IEnumerator PortalProtection_AllCauses_DieReturnsFalse_NothingSpent_EndsWhenNewStageRevealed()
        {
            yield return EnterGameWithSkin("Golden_King");
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();
            var shield = director.Shield;
            director.Run.Buffs.Add(BuffEffect.ExtraLife);
            Assert.IsFalse(life.IsPortalProtected, "chưa chạm Cổng thì chưa được bảo vệ.");

            GameEvents.RaisePortalReached();
            Assert.IsTrue(life.IsPortalProtected);
            foreach (DeathCause cause in System.Enum.GetValues(typeof(DeathCause)))
            {
                Assert.IsFalse(life.Die(cause), $"{cause}: Die() phải trả false khi đã chạm Cổng.");
                Assert.IsFalse(life.IsDead, $"{cause}: không được chết.");
            }
            Assert.AreEqual(1, shield.Charges.Remaining, "Die() sau khi chạm Cổng không được tốn khiên.");
            Assert.AreEqual(1, director.Run.Buffs.ExtraLivesRemaining, "Die() sau khi chạm Cổng không được tốn mạng dự phòng.");

            // Vẫn được bảo vệ suốt lúc chọn buff (ải mới chưa hiện).
            yield return PickBuff();
            Assert.IsTrue(life.IsPortalProtected, "mất bảo vệ trước khi ải mới hiện xong.");
            yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == 1, "chưa sang ải 2.");
            yield return null;

            // Ải mới bắt đầu: bảo vệ tắt, khiên làm việc lại bình thường rồi tới rơi vực giết thật.
            Assert.IsFalse(life.IsPortalProtected, "bảo vệ Cổng phải tắt khi ải mới hiện xong.");
            life.SetInvulnerable(0f);
            Assert.IsFalse(life.Die(DeathCause.Enemy), "khiên ải mới phải chặn quái.");
            Assert.AreEqual(0, shield.Charges.Remaining);
            Assert.IsTrue(life.Die(DeathCause.Fall), "hết bảo vệ: rơi vực phải giết được.");
            AssertNoErrors();
        }
    }
}
#endif
