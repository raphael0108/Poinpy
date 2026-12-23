using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Tests
{
    public class RunHeightAchievementTests
    {
        private const string HeightId = "height_500";
        private const float Stage1 = 150f;
        private const float Stage2 = 250f;
        private const float Stage3 = 250f;

        private string dir;
        private GameObject host;
        private SaveSystem system;
        private AchievementService service;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "poinpy_runheight_" + Path.GetRandomFileName());
            host = new GameObject("RunHeightAchievementTests");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        private void Init(string legacyJson = null)
        {
            var store = new SaveStore(dir, null);
            if (legacyJson != null)
            {
                Directory.CreateDirectory(dir);
                File.WriteAllText(store.FilePath, legacyJson);
            }
            system = host.AddComponent<SaveSystem>();
            system.Init(store);
            service = host.AddComponent<AchievementService>();
            service.InRun = true;
        }

        private void Stage(int index, float target)
        {
            service.OnStageStarted(index, 4, (StageType)index, 0);
            service.OnHeight(0f, target);
        }

        private void ClearStage(int index, float target)
        {
            Stage(index, target);
            service.OnHeight(target, target);
            service.OnPortal();
        }

        private bool HeightUnlocked => AchievementTracker.IsUnlocked(system.Data, HeightId);

        [Test]
        public void Table_HasHeight500_ForBestHeight_Not300()
        {
            var table = AchievementTable.Current;
            var def = table.Find(HeightId);
            Assert.IsNotNull(def);
            Assert.AreEqual(AchievementStat.BestHeight, def.Stat);
            Assert.AreEqual(500, def.Threshold);
            Assert.AreEqual(300, def.Reward);
            Assert.IsNull(table.Find("height_300"));
        }

        [Test]
        public void Stages1And2_Then99_IsLocked_Then100_Unlocks()
        {
            Init();
            ClearStage(0, Stage1);
            ClearStage(1, Stage2);
            Assert.AreEqual(400f, service.RunHeight, 1e-3f);
            Stage(2, Stage3);
            service.OnHeight(99f, Stage3);
            Assert.AreEqual(499f, service.RunHeight, 1e-3f);
            Assert.IsFalse(HeightUnlocked, "400 + 99 = 499 < 500");
            service.OnHeight(100f, Stage3);
            Assert.IsTrue(HeightUnlocked, "400 + 100 = 500");
            Assert.AreEqual(500f, system.Data.stats.bestHeight, 1e-3f);
        }

        [Test]
        public void OtherUnlockAndFlush_MidRun_KeepBankedHeight()
        {
            Init();
            ClearStage(0, Stage1);
            Assert.IsTrue(system.Transact(d => { d.stats.fruits = 100; return true; }));
            service.Evaluate();
            Assert.IsTrue(AchievementTracker.IsUnlocked(system.Data, "fruit_100"), "fruit_100 mở giữa run");
            Assert.IsTrue(service.Pending.IsEmpty, "mở thành tựu xoá pending");
            Assert.AreEqual(Stage1, service.RunHeight, 1e-3f, "độ cao cộng dồn không nằm trong pending");

            ClearStage(1, Stage2);
            service.Flush();
            Assert.IsTrue(service.Pending.IsEmpty);
            Assert.AreEqual(400f, service.RunHeight, 1e-3f, "Flush giữa run không làm mất phần đã cộng");

            Stage(2, Stage3);
            service.OnHeight(100f, Stage3);
            Assert.IsTrue(HeightUnlocked);
        }

        [Test]
        public void FallDieAndRevive_InStage_DoNotDoubleCount()
        {
            Init();
            Stage(0, Stage1);
            service.OnHeight(80f, Stage1);
            service.OnHeight(40f, Stage1);
            service.OnHeight(80f, Stage1);
            Assert.AreEqual(80f, service.RunHeight, 1e-3f, "rơi xuống / hồi sinh rồi leo lại không cộng thêm");
            service.OnHeight(Stage1, Stage1);
            service.OnPortal();
            service.OnPortal();
            service.OnHeight(Stage1, Stage1);
            Assert.AreEqual(Stage1, service.RunHeight, 1e-3f, "qua Cổng chỉ cộng 1 lần");

            Stage(1, Stage2);
            service.OnHeight(200f, Stage2);
            service.OnHeight(10f, Stage2);
            service.OnHeight(200f, Stage2);
            Assert.AreEqual(350f, service.RunHeight, 1e-3f);
            Assert.IsFalse(HeightUnlocked);
        }

        [Test]
        public void NewRun_StartsFromZero_ButBestHeightKeepsTheRecord()
        {
            Init();
            ClearStage(0, Stage1);
            ClearStage(1, Stage2);
            Stage(2, Stage3);
            service.OnHeight(50f, Stage3);
            service.Flush();
            Assert.AreEqual(450f, system.Data.stats.bestHeight, 1e-3f);

            service.ResetRunHeight();
            Assert.AreEqual(0f, service.RunHeight);
            ClearStage(0, Stage1);
            Stage(1, Stage2);
            service.OnHeight(200f, Stage2);
            service.Flush();
            Assert.AreEqual(350f, service.RunHeight, 1e-3f, "run mới không cộng dồn từ run cũ");
            Assert.IsFalse(HeightUnlocked, "450 cũ + 350 mới không được cộng lại");
            Assert.AreEqual(450f, system.Data.stats.bestHeight, 1e-3f, "bestHeight giữ kỷ lục lớn nhất");
        }

        [Test]
        public void StageIndexZero_ResetsRunTotal_EvenWithoutSceneChange()
        {
            Init();
            ClearStage(0, Stage1);
            ClearStage(1, Stage2);
            Stage(0, Stage1);
            Assert.AreEqual(0f, service.RunHeight);
        }

        [Test]
        public void OutsideTheRunScene_NothingIsCounted()
        {
            Init();
            service.InRun = false;
            ClearStage(0, Stage1);
            Assert.AreEqual(0f, service.RunHeight);
            Assert.IsTrue(service.Pending.IsEmpty);
        }

        [Test]
        public void LegacySave_WithHeight300_LoadsAndKeepsCoinsAndBestHeight()
        {
            var json = "{\"version\":" + SaveData.CurrentVersion + ",\"coins\":1234,\"badges\":1," +
                "\"ownedSkins\":[\"Classic_Cat\"],\"equippedSkin\":\"Classic_Cat\",\"unlockedBiomeCount\":1," +
                "\"stats\":{\"runsPlayed\":5,\"bestHeight\":320.0}," +
                "\"achievementsUnlocked\":[\"first_run\",\"height_300\"],\"achievementsClaimed\":[\"height_300\"]}";
            Init(json);
            var data = system.Data;
            var table = AchievementTable.Current;
            Assert.AreEqual(1234, data.coins);
            Assert.AreEqual(320f, data.stats.bestHeight, 1e-3f, "bestHeight cũ là kỷ lục khởi đầu");
            Assert.AreEqual(1, AchievementTracker.ClaimableCount(data, table), "chỉ first_run chờ nhận, mã cũ bị bỏ qua");
            Assert.IsFalse(AchievementTracker.IsUnlocked(data, HeightId));
            Assert.AreEqual(320, AchievementTracker.Progress(table.Find(HeightId), data, null, null));

            Assert.AreEqual(0, AchievementService.Claim("height_300"), "mã cũ không trả thưởng lần nữa");
            Assert.AreEqual(1234, system.Data.coins);
            service.Evaluate();
            service.Flush();
            Assert.AreEqual(1234, system.Data.coins, "tải và đánh giá không làm mất xu");
            CollectionAssert.IsSubsetOf(new List<string> { "first_run", "height_300" }, system.Data.achievementsUnlocked);
        }
    }
}
