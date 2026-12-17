using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Meta;
using Poinpy.Run;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>Chơi run → dòng xếp hạng, "Kỷ lục mới!", thành tựu first_run/first_win mở + popup không chặn, nhận thưởng đúng một lần.</summary>
    public partial class RunSmokeTests
    {
        private string recordSnapshot;

        [TearDown]
        public void RestoreRecordSave()
        {
            if (recordSnapshot == null || SaveSystem.Instance == null) return;
            var snapshot = recordSnapshot;
            SaveSystem.Instance.Transact(d => { JsonUtility.FromJsonOverwrite(snapshot, d); return true; });
            recordSnapshot = null;
        }

        /// <summary>Chụp save (khôi phục ở TearDown) rồi xoá phần xếp hạng/thống kê/thành tựu để run bắt đầu từ trạng thái sạch.</summary>
        private SaveSystem CleanRecordSave()
        {
            var save = SaveSystem.Instance;
            Assert.IsNotNull(save, "Chưa có SaveSystem (Bootstrap).");
            recordSnapshot = JsonUtility.ToJson(save.Data);
            Assert.IsTrue(save.Transact(d =>
            {
                d.stats = new PlayerStats();
                d.leaderboard = new List<LeaderboardEntry>();
                d.lastRunTicks = 0;
                d.achievementsUnlocked = new List<string>();
                d.achievementsClaimed = new List<string>();
                d.unlockedBiomeCount = 1;
                return true;
            }));
            return save;
        }

        private static void EatFruits(int count)
        {
            for (var i = 0; i < count; i++) GameEvents.RaiseFruitCollected(FruitType.Grape, Vector3.zero);
        }

        [UnityTest]
        public IEnumerator Run_Lost_WritesLeaderboardRow_NewRecord_UnlocksFirstRun_PopupDoesNotBlock_ClaimOnce()
        {
            var save = CleanRecordSave();
            yield return EnterGameReady();
            // Popup thành tựu của test trước (singleton qua scene) có thể còn trong hàng đợi và sẽ chiếm tiêu đề popup: chờ hiện xong rồi mới đo.
            var leftover = Object.FindObjectOfType<AchievementPopupLayer>();
            if (leftover != null)
                yield return WaitUntil(() => !leftover.IsShowing && leftover.QueueCount == 0, "popup thành tựu của test trước không hết.");
            var life = Object.FindObjectOfType<PlayerLife>();
            var flow = Object.FindObjectOfType<GameFlowController>();
            var gameOver = Object.FindObjectOfType<GameOverPanel>(true);
            var service = AchievementService.Instance;
            Assert.IsNotNull(gameOver, "Scene Game thiếu GameOverPanel.");
            Assert.IsNotNull(service);
            var table = AchievementTable.Current;

            EatFruits(3);
            Assert.AreEqual(3, service.Pending.fruits, "Quả trong run vào bộ đếm chờ.");
            Assert.AreEqual(0, save.Data.stats.fruits, "Chưa ghi đĩa mỗi quả.");
            Assert.AreEqual(0, save.Data.leaderboard.Count);

            Assert.IsTrue(life.Die(DeathCause.Hazard));
            yield return WaitUntil(() => flow.State == GameFlowState.Reviving, "bảng hồi sinh không mở.");
            yield return WaitUntil(() => flow.State == GameFlowState.GameOver, "hết đếm ngược mà không sang Game Over.");

            Assert.AreEqual(1, save.Data.leaderboard.Count, "Run thua có điểm phải vào bảng xếp hạng.");
            var row = save.Data.leaderboard[0];
            Assert.Greater(row.score, 0);
            Assert.IsFalse(row.won);
            Assert.AreEqual(Director.Run.BiomeIndex, row.biomeIndex);
            Assert.AreEqual(save.Data.equippedSkin, row.skinId);
            Assert.AreEqual(row.dateTicks, save.Data.lastRunTicks, "Dòng run vừa chơi được đánh dấu.");
            Assert.IsTrue(gameOver.NewRecordVisible, "Run đầu tiên có điểm → 'Kỷ lục mới!'.");
            Assert.AreEqual(1, save.Data.stats.runsPlayed);
            Assert.AreEqual(3, save.Data.stats.fruits, "Quả của run được cộng vào save khi chốt.");
            Assert.IsTrue(service.Pending.IsEmpty);
            Assert.IsTrue(AchievementTracker.IsUnlocked(save.Data, "first_run"), "Chơi xong 1 run → first_run.");
            Assert.IsFalse(AchievementTracker.IsUnlocked(save.Data, "first_win"));

            // Popup "Đạt thành tựu!": hiện, không chặn chạm, không đè HUD (chỉ kiểm vị trí trên màn dọc).
            var popup = Object.FindObjectOfType<AchievementPopupLayer>();
            Assert.IsNotNull(popup, "Bootstrap phải tạo AchievementPopupLayer.");
            Assert.IsTrue(popup.IsShowing, "Thành tựu vừa mở phải hiện popup.");
            Assert.IsNull(popup.GetComponentInChildren<GraphicRaycaster>(true), "Popup không có raycaster.");
            foreach (var g in popup.GetComponentsInChildren<Graphic>(true)) Assert.IsFalse(g.raycastTarget, $"{g.name} chặn chạm.");
            var group = popup.Panel.GetComponent<CanvasGroup>();
            Assert.IsFalse(group.blocksRaycasts);
            Assert.IsFalse(group.interactable);
            StringAssert.Contains(Localization.Get(table.Find("first_run").NameKey), popup.CurrentTitle);
            yield return WaitUntil(() => popup.Panel.GetComponent<CanvasGroup>().alpha >= 0.99f, "popup không hiện rõ.");
            if (Screen.height > Screen.width * 1.6f)
            {
                var hud = Object.FindObjectOfType<HudView>(true);
                var popupRect = ScreenRect(popup.Panel);
                foreach (var name in new[] { "TopRow", "StagePlate", "StageLabel", "TimerPlate", "ComboPlate", "LaunchBox", "BuffRow" })
                {
                    var rt = hud.transform.Find("SafeArea/" + name) as RectTransform;
                    if (rt == null || !rt.gameObject.activeInHierarchy) continue;
                    Assert.IsFalse(popupRect.Overlaps(ScreenRect(rt)), $"Popup thành tựu đè HUD ({name}).");
                }
            }

            // Nhận thưởng: đúng một lần.
            var coins = save.Data.coins;
            Assert.AreEqual(table.Find("first_run").Reward, AchievementService.Claim("first_run"));
            Assert.AreEqual(coins + table.Find("first_run").Reward, save.Data.coins);
            Assert.AreEqual(0, AchievementService.Claim("first_run"), "Nhận lần hai bị từ chối.");
            Assert.AreEqual(coins + table.Find("first_run").Reward, save.Data.coins);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Run_Won_RecordsWin_BossBiomeBit_FirstWinUnlocked_NewRecordOnPanel()
        {
            var save = CleanRecordSave();
            yield return EnterGameReady();
            var director = Director;
            var panel = Object.FindObjectOfType<RunCompletePanel>(true);
            Assert.IsNotNull(panel);
            EatFruits(2);

            var stages = director.Run.StageCount;
            for (var i = 1; i <= stages; i++)
            {
                GameEvents.RaisePortalReached();
                if (i < stages)
                {
                    yield return PickBuff();
                    var expected = i;
                    yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == expected, $"chưa sang ải {expected}.");
                    yield return null;
                }
                else yield return WaitUntil(() => director.Run.Finished, "run chưa kết thúc sau Portal cuối.");
            }
            yield return WaitUntil(() => panel.gameObject.activeSelf, "bảng Hoàn thành không hiện.");

            Assert.AreEqual(1, save.Data.stats.runsWon);
            Assert.AreEqual(1, save.Data.stats.runsPlayed);
            Assert.AreNotEqual(0, save.Data.stats.bossBiomeMask & (1 << director.Run.BiomeIndex), "Thắng run = vượt ải Boss của biome.");
            Assert.AreEqual(1, save.Data.leaderboard.Count);
            Assert.IsTrue(save.Data.leaderboard[0].won);
            Assert.IsTrue(AchievementTracker.IsUnlocked(save.Data, "first_win"));
            Assert.IsTrue(AchievementTracker.IsUnlocked(save.Data, "first_run"));
            Assert.IsTrue(panel.NewRecordVisible, "Thắng run đầu tiên → 'Kỷ lục mới!'.");
            Assert.GreaterOrEqual(save.Data.stats.bestHeight, 1f, "Độ cao đã đạt được ghi nhận (chạm Portal = leo hết ải).");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Run_LeftEarlyViaHome_StillRecordedExactlyOnce()
        {
            var save = CleanRecordSave();
            yield return EnterGameReady();
            EatFruits(1);
            var flow = Object.FindObjectOfType<GameFlowController>();
            var life = Object.FindObjectOfType<PlayerLife>();
            Assert.IsTrue(life.Die(DeathCause.Hazard));
            yield return WaitUntil(() => flow.State == GameFlowState.Reviving, "bảng hồi sinh không mở.");
            var revive = Object.FindObjectOfType<RevivePanel>(true);
            var home = revive.GetComponentsInChildren<Button>(true).First(b => b.name == "HomeButton");
            home.onClick.Invoke();
            yield return WaitForScene("Hub");
            Assert.AreEqual(1, save.Data.stats.runsPlayed, "Thoát giữa chừng vẫn chốt run đúng một lần.");
            Assert.AreEqual(1, save.Data.leaderboard.Count);
            AssertNoErrors();
        }
    }
}
