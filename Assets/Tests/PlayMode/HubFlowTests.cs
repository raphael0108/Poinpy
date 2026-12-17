using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>Router Hub: mở/đóng các màn, Back theo lớp, Toast "Sắp ra mắt", skin đang mặc đổi bệ + khung buff. Fail nếu có Error/Exception.</summary>
    public class HubFlowTests
    {
        private const int MaxWaitFrames = 1800;

        private readonly List<string> errors = new List<string>();
        private HubController hub;
        private string saveSnapshot; // save (thư mục test) trước khi test đổi skin – khôi phục để test khác không dính Golden_King/khiên

        [SetUp]
        public void SetUp()
        {
            errors.Clear();
            FtueRouter.TestOverride = SceneId.Hub; // save test mới có ftueCompleted = false → Boot sẽ vào Tutorial
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseString(Bootstrap.EditorReturnSceneKey);
#endif
        }

        [TearDown]
        public void TearDown()
        {
            if (saveSnapshot != null && SaveSystem.Instance != null)
            {
                var snapshot = saveSnapshot;
                SaveSystem.Instance.Transact(d => { JsonUtility.FromJsonOverwrite(snapshot, d); return true; });
            }
            saveSnapshot = null;
            Application.logMessageReceived -= OnLog;
            FtueRouter.TestOverride = null;
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}\n{stackTrace}");
        }

        private void AssertNoErrors() => Assert.IsEmpty(errors, "Log lỗi trong lúc chạy:\n" + string.Join("\n---\n", errors));

        private IEnumerator EnterHub()
        {
            for (var i = 0; SceneLoader.IsLoading; i++) // load còn dở từ test trước / từ Boot
            {
                Assert.Less(i, MaxWaitFrames, "SceneLoader kẹt ở trạng thái đang load.");
                yield return null;
            }
            if (Bootstrap.Instance == null) SceneManager.LoadScene(SceneId.Boot.ToString());
            else Assert.IsTrue(SceneLoader.Load(SceneId.Hub), "SceneLoader.Load(Hub) trả về false.");
            for (var i = 0; SceneManager.GetActiveScene().name != SceneId.Hub.ToString() || SceneLoader.IsLoading; i++)
            {
                Assert.Less(i, MaxWaitFrames, "Không vào được scene Hub.");
                yield return null;
            }
            yield return null;
            hub = HubController.Current;
            Assert.IsNotNull(hub, "Hub không có HubController.");
        }

        private static Button ButtonNamed(string name)
        {
            foreach (var b in Object.FindObjectsOfType<Button>(true))
                if (b.name == name) return b;
            Assert.Fail($"Không thấy nút {name} trong Hub.");
            return null;
        }

        [UnityTest]
        public IEnumerator Tabs_OpenAndBack_ThreeScreens_NoErrors()
        {
            yield return EnterHub();
            Assert.AreEqual(HubScreen.Home, hub.CurrentScreen);
            Assert.IsTrue(ButtonNamed("PlayButton").gameObject.activeInHierarchy, "Bottom bar phải hiện ở Home.");

            var tabs = new[] { ("GachaButton", HubScreen.Gacha), ("ShopButton", HubScreen.Shop), ("WardrobeButton", HubScreen.Wardrobe) };
            foreach (var (button, screen) in tabs)
            {
                ButtonNamed(button).onClick.Invoke();
                yield return null;
                Assert.AreEqual(screen, hub.CurrentScreen, $"{button} không mở đúng màn.");
                Assert.IsFalse(ButtonNamed("PlayButton").gameObject.activeInHierarchy, "Bottom bar phải ẩn ở màn con.");

                Assert.IsTrue(hub.HandleBack(), "Back ở màn con phải làm gì đó.");
                yield return null;
                Assert.AreEqual(HubScreen.Home, hub.CurrentScreen, $"Back từ {screen} phải về Home.");
                Assert.IsTrue(ButtonNamed("PlayButton").gameObject.activeInHierarchy);
            }
            Assert.IsFalse(hub.HandleBack(), "Ở Home không còn gì để Back.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Back_ClosesPopupsBeforeLeavingScreen()
        {
            yield return EnterHub();
            ButtonNamed("ShopButton").onClick.Invoke();
            yield return null;
            ButtonNamed("SettingsButton").onClick.Invoke();
            yield return null;
            Assert.IsTrue(hub.IsSettingsOpen);

            Assert.IsTrue(hub.HandleBack());
            Assert.IsFalse(hub.IsSettingsOpen, "Back đầu tiên phải đóng popup.");
            Assert.AreEqual(HubScreen.Shop, hub.CurrentScreen, "Popup đóng nhưng vẫn ở màn Shop.");
            Assert.IsTrue(hub.HandleBack());
            Assert.AreEqual(HubScreen.Home, hub.CurrentScreen);

            ButtonNamed("PlayButton").onClick.Invoke();
            yield return null;
            Assert.IsTrue(hub.IsModePopupOpen, "Play phải mở popup chọn chế độ.");
            Assert.IsFalse(ButtonNamed("CoopButton").interactable, "2 người chơi phải khoá.");
            Assert.IsTrue(hub.HandleBack());
            Assert.IsFalse(hub.IsModePopupOpen);

            var confirmed = false;
            hub.Confirm.Show("test?", () => confirmed = true);
            yield return null;
            Assert.IsTrue(hub.Confirm.IsOpen);
            Assert.IsTrue(hub.HandleBack());
            Assert.IsFalse(hub.Confirm.IsOpen);
            Assert.IsFalse(confirmed, "Back không được tính là Có.");
            hub.Confirm.Show("test?", () => confirmed = true);
            ButtonNamed("YesButton").onClick.Invoke();
            Assert.IsTrue(confirmed);
            Assert.IsFalse(hub.Confirm.IsOpen);
            AssertNoErrors();
        }

        // Xếp hạng + Thành tựu ----------

        private static Rect ScreenRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners); // canvas Overlay: world = pixel
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        /// <summary>Save test sạch phần xếp hạng (xếp hạng, thống kê, thành tựu) để mọi test bắt đầu từ cùng một trạng thái.</summary>
        private SaveSystem PrepareRankingSave(int coins, System.Action<SaveData> seed = null)
        {
            var save = PrepareSave(coins);
            Assert.IsTrue(save.Transact(d =>
            {
                d.stats = new PlayerStats();
                d.leaderboard = new List<LeaderboardEntry>();
                d.lastRunTicks = 0;
                d.achievementsUnlocked = new List<string>();
                d.achievementsClaimed = new List<string>();
                d.unlockedBiomeCount = 1;
                seed?.Invoke(d);
                return true;
            }));
            return save;
        }

        [UnityTest]
        public IEnumerator Ranking_EmptyBoard_ShowsEmptyMessage_ThenBackToHome()
        {
            yield return EnterHub();
            PrepareRankingSave(0);
            ButtonNamed("RankingButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual(HubScreen.Ranking, hub.CurrentScreen, "Nút Xếp hạng phải mở màn Xếp hạng (không còn Toast 'Sắp ra mắt').");
            Assert.IsFalse(ButtonNamed("PlayButton").gameObject.activeInHierarchy, "Bottom bar ẩn ở màn con.");
            var screen = Object.FindObjectOfType<RankingScreen>(true);
            Assert.IsTrue(screen.BoardVisible, "Mở từ nút Xếp hạng → tab Xếp hạng trước.");
            Assert.IsTrue(screen.EmptyVisible);
            Assert.AreEqual(0, screen.BoardRows.Count);
            Assert.IsFalse(screen.FewRunsHintVisible, "Bảng rỗng đã có chữ riêng, không thêm gợi ý.");
            Assert.IsTrue(hub.HandleBack());
            Assert.AreEqual(HubScreen.Home, hub.CurrentScreen);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Ranking_ListsTopRuns_Descending_HighlightsLatest_ShowsBiomeSkinDate()
        {
            yield return EnterHub();
            var ticks = new System.DateTime(2026, 12, 8, 12, 0, 0, System.DateTimeKind.Utc).Ticks;
            PrepareRankingSave(0, d =>
            {
                d.leaderboard.Add(new LeaderboardEntry { score = 5400, biomeIndex = 1, won = true, skinId = "Classic_Cat", dateTicks = ticks + 3 });
                d.leaderboard.Add(new LeaderboardEntry { score = 3100, biomeIndex = 0, won = false, skinId = "Classic_Cat", dateTicks = ticks + 2 });
                d.leaderboard.Add(new LeaderboardEntry { score = 900, biomeIndex = 2, won = false, skinId = "Classic_Cat", dateTicks = ticks + 1 });
                d.lastRunTicks = ticks + 2; // run vừa chơi = dòng thứ hai
            });
            var language = Localization.Language;
            Localization.SetLanguage(SaveSettings.LanguageVi);
            ButtonNamed("RankingButton").onClick.Invoke();
            yield return null;
            var screen = Object.FindObjectOfType<RankingScreen>(true);
            Assert.IsFalse(screen.EmptyVisible);
            Assert.AreEqual(3, screen.BoardRows.Count);
            CollectionAssert.AreEqual(new[] { "5.400", "3.100", "900" }, screen.BoardRows.Select(r => r.Score).ToArray());
            Assert.IsFalse(screen.BoardRows[0].IsHighlighted);
            Assert.IsTrue(screen.BoardRows[1].IsHighlighted, "Run vừa chơi phải được tô sáng.");
            Assert.IsFalse(screen.BoardRows[2].IsHighlighted);
            Assert.IsTrue(screen.BoardRows[1].LatestPillVisible && !screen.BoardRows[0].LatestPillVisible, "Nhãn 'Vừa chơi' chỉ ở dòng run vừa chơi.");
            Assert.IsTrue(screen.FewRunsHintVisible, "Bảng < 10 run → gợi ý chơi thêm.");
            StringAssert.Contains(Localization.Get("biome.ice"), screen.BoardRows[0].Info, "Hiện biome.");
            StringAssert.Contains("08/12/2026", screen.BoardRows[0].Info, "Hiện ngày.");
            StringAssert.Contains(Localization.Get("skin.Classic_Cat.name"), screen.BoardRows[0].Info, "Hiện skin.");
            Localization.SetLanguage(language);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Achievements_ListAll14_ClaimPaysOnce_DotsClear_LayoutDoesNotOverlap()
        {
            yield return EnterHub();
            var table = AchievementTable.Current;
            Assert.AreEqual(14, table.Count);
            var save = PrepareRankingSave(1000, d =>
            {
                d.stats.runsPlayed = 1;
                d.achievementsUnlocked.Add("first_run");
            });
            yield return null;
            Assert.IsTrue(hub.RankingDotVisible, "Có thưởng chưa nhận → chấm đỏ ở ô Xếp hạng.");

            ButtonNamed("RankingButton").onClick.Invoke();
            yield return null;
            var screen = Object.FindObjectOfType<RankingScreen>(true);
            screen.AchievementTab.onClick.Invoke();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(screen.AchievementsVisible);
            Assert.AreEqual(14, screen.AchievementRows.Count);
            Assert.IsTrue(screen.AchievementDotVisible, "Chấm đỏ ở tab Thành tựu.");

            var first = screen.AchievementRows[0];
            Assert.AreEqual("first_run", first.Id, "Thành tựu nhận được xếp lên đầu.");
            Assert.IsTrue(first.ClaimVisible);
            Assert.IsFalse(first.ClaimedVisible);
            Assert.AreEqual(1f, first.Progress01, 1e-4f);
            Assert.IsFalse(screen.AchievementRows[1].ClaimVisible, "Thành tựu chưa đạt không có nút Nhận.");
            Assert.Less(screen.AchievementRows[1].Progress01, 1f);

            // Bố cục dòng: tên / thưởng / tiến độ / nút Nhận không chồng nhau.
            var row = first.transform;
            var name = ScreenRect((RectTransform)row.Find("Name"));
            var reward = ScreenRect((RectTransform)row.Find("Reward"));
            var progress = ScreenRect((RectTransform)row.Find("ProgressText"));
            var claim = ScreenRect((RectTransform)row.Find("ClaimButton"));
            Assert.IsFalse(name.Overlaps(reward), "Tên đè chữ thưởng.");
            Assert.IsFalse(name.Overlaps(claim), "Tên đè nút Nhận.");
            Assert.IsFalse(progress.Overlaps(claim), "Tiến độ đè nút Nhận.");
            Assert.IsFalse(reward.Overlaps(claim), "Thưởng đè nút Nhận.");

            first.ClaimButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(1000 + 100, save.Data.coins, "Nhận first_run = +100 xu.");
            Assert.IsTrue(AchievementTracker.IsClaimed(save.Data, "first_run"));
            var claimedRow = screen.AchievementRows.First(r => r.Id == "first_run");
            Assert.IsTrue(claimedRow.ClaimedVisible);
            Assert.IsFalse(claimedRow.ClaimVisible);
            Assert.AreEqual(screen.AchievementRows.Count - 1, screen.AchievementRows.ToList().IndexOf(claimedRow), "Đã nhận xuống cuối danh sách.");
            Assert.IsFalse(screen.AchievementDotVisible);

            Assert.AreEqual(0, AchievementService.Claim("first_run"), "Nhận lần hai trả 0.");
            Assert.AreEqual(1100, save.Data.coins, "Xu không đổi khi nhận lần hai.");
            hub.HandleBack();
            yield return null;
            Assert.IsFalse(hub.RankingDotVisible, "Hết thưởng → tắt chấm đỏ ở Hub.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Stats_AreNotCountedOutsideTheGameScene()
        {
            yield return EnterHub();
            PrepareRankingSave(0);
            var service = AchievementService.Instance;
            Assert.IsNotNull(service, "Bootstrap phải tạo AchievementService.");
            GameEvents.RaiseFruitCollected(FruitType.Grape, Vector3.zero);
            GameEvents.RaiseEnemyKilled(Vector3.zero);
            GameEvents.RaiseComboChanged(12, 2f);
            GameEvents.RaiseHeightProgressChanged(400f, 400f);
            Assert.IsTrue(service.Pending.IsEmpty, "Ngoài scene Game (Hub/Tutorial/Lesson) không tính chỉ số.");
            AssertNoErrors();
        }

        /// <summary>Chụp save để TearDown khôi phục, rồi đặt xu và chỉ sở hữu/mặc skin mặc định.</summary>
        private SaveSystem PrepareSave(int coins)
        {
            var save = SaveSystem.Instance;
            Assert.IsNotNull(save, "Chưa có SaveSystem (Bootstrap).");
            saveSnapshot = JsonUtility.ToJson(save.Data);
            Assert.IsTrue(save.Transact(d =>
            {
                d.coins = coins;
                d.ownedSkins.Clear();
                d.ownedSkins.Add(SaveData.DefaultSkinId);
                d.equippedSkin = SaveData.DefaultSkinId;
                return true;
            }));
            return save;
        }

        private static SkinCardView CardOf(SkinCardView[] cards, string skinId)
        {
            foreach (var c in cards)
                if (c.Skin != null && c.Skin.skinId == skinId) return c;
            Assert.Fail($"Không có ô {skinId}.");
            return null;
        }

        [UnityTest]
        public IEnumerator Shop_BuyPanda_With2000Coins_ConfirmsThenSpendsAndOwns()
        {
            yield return EnterHub();
            var save = PrepareSave(2000);
            ButtonNamed("ShopButton").onClick.Invoke();
            yield return null;
            var shop = Object.FindObjectOfType<ShopScreen>(true);
            var panda = CardOf(shop.Cards, "Panda_Poinpy");
            Assert.AreEqual(8, shop.Cards.Length);
            Assert.IsTrue(panda.PriceVisible, "Chưa sở hữu phải hiện giá.");
            Assert.AreEqual("2.000", panda.PriceLabel);
            Assert.Greater(panda.PriceColor.g, 0.9f, "Đủ xu thì giá không đỏ.");
            var classic = CardOf(shop.Cards, SaveData.DefaultSkinId);
            Assert.IsTrue(classic.StatusVisible);
            Assert.AreEqual(Localization.Get("shop.owned"), classic.StatusLabel);

            panda.OnClick.Invoke();
            yield return null;
            Assert.IsTrue(hub.Confirm.IsOpen, "Phải hỏi xác nhận trước khi mua.");
            Assert.AreEqual(2000, save.Data.coins, "Chưa xác nhận thì chưa trừ xu.");
            Assert.IsFalse(SkinInventory.Owns(save.Data, "Panda_Poinpy"));

            ButtonNamed("YesButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual(0, save.Data.coins);
            Assert.IsTrue(SkinInventory.Owns(save.Data, "Panda_Poinpy"));
            Assert.AreEqual(SaveData.DefaultSkinId, save.Data.equippedSkin, "Mua không tự trang bị.");
            Assert.IsTrue(hub.Toast.IsShowing);
            Assert.AreEqual(Localization.Get("shop.bought"), hub.Toast.CurrentText);
            Assert.AreEqual("0", CoinsLabel(), "Top bar phải cập nhật xu ngay.");
            Assert.AreEqual(Localization.Get("shop.owned"), panda.StatusLabel);
            Assert.IsFalse(panda.PriceVisible);
            Assert.IsTrue(shop.EquipNowVisible);

            ButtonNamed("EquipNowButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual("Panda_Poinpy", save.Data.equippedSkin);
            Assert.IsFalse(shop.EquipNowVisible);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Shop_NotEnoughCoins_ToastsAndDoesNotSpend()
        {
            yield return EnterHub();
            var save = PrepareSave(1999);
            ButtonNamed("ShopButton").onClick.Invoke();
            yield return null;
            var shop = Object.FindObjectOfType<ShopScreen>(true);
            var panda = CardOf(shop.Cards, "Panda_Poinpy");
            Assert.Less(panda.PriceColor.g, 0.5f, "Thiếu xu thì giá phải đỏ.");

            panda.OnClick.Invoke();
            yield return null;
            Assert.IsFalse(hub.Confirm.IsOpen, "Thiếu xu không được mở xác nhận.");
            Assert.IsTrue(hub.Toast.IsShowing);
            Assert.AreEqual(Localization.Format("shop.not_enough", 1), hub.Toast.CurrentText);
            Assert.AreEqual(1999, save.Data.coins);
            Assert.IsFalse(SkinInventory.Owns(save.Data, "Panda_Poinpy"));

            CardOf(shop.Cards, SaveData.DefaultSkinId).OnClick.Invoke(); // đã sở hữu: bấm không làm gì
            yield return null;
            Assert.IsFalse(hub.Confirm.IsOpen);
            Assert.AreEqual(1999, save.Data.coins);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Wardrobe_LockedOwnedEquip_UpdatesPedestalAndLabels()
        {
            yield return EnterHub();
            var save = PrepareSave(0);
            Assert.IsTrue(save.Transact(d => { SkinInventory.Grant(d, "Panda_Poinpy"); return true; }));
            ButtonNamed("WardrobeButton").onClick.Invoke();
            yield return null;
            var wardrobe = Object.FindObjectOfType<WardrobeScreen>(true);
            var preview = Object.FindObjectOfType<HubSkinPreview>(true);
            var flipbook = wardrobe.GetComponentInChildren<UiSpriteFlipbook>(true);

            Assert.AreEqual(SaveData.DefaultSkinId, wardrobe.SelectedSkinId, "Mở Tủ đồ phải chọn sẵn skin đang mặc.");
            Assert.IsTrue(CardOf(wardrobe.Cards, "Sakura_Cat").IsLocked, "Chưa sở hữu phải tối + khoá.");
            Assert.IsFalse(CardOf(wardrobe.Cards, "Panda_Poinpy").IsLocked);
            Assert.AreEqual(Localization.Get("wardrobe.equipped"), CardOf(wardrobe.Cards, SaveData.DefaultSkinId).StatusLabel);
            Assert.IsFalse(wardrobe.EquipButtonVisible, "Skin đang mặc: không còn nút Trang bị.");

            CardOf(wardrobe.Cards, "Sakura_Cat").OnClick.Invoke();
            yield return null;
            Assert.AreEqual("Sakura_Cat", wardrobe.SelectedSkinId);
            Assert.IsFalse(wardrobe.EquipButtonVisible, "Chưa sở hữu: không được trang bị.");
            Assert.AreEqual(Localization.Get("wardrobe.locked"), wardrobe.StatusLabel);

            CardOf(wardrobe.Cards, "Panda_Poinpy").OnClick.Invoke();
            yield return null;
            Assert.IsTrue(wardrobe.EquipButtonVisible);
            Assert.IsTrue(CardOf(wardrobe.Cards, "Panda_Poinpy").IsSelected);
            ButtonNamed("EquipButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual("Panda_Poinpy", save.Data.equippedSkin);
            Assert.IsFalse(wardrobe.EquipButtonVisible);
            Assert.AreEqual(Localization.Get("wardrobe.equipped"), wardrobe.StatusLabel);
            Assert.IsTrue(CardOf(wardrobe.Cards, "Panda_Poinpy").StatusVisible);
            Assert.IsFalse(CardOf(wardrobe.Cards, SaveData.DefaultSkinId).StatusVisible);

            Assert.Greater(flipbook.FrameCount, 1, "Preview phải có dải Idle nhiều frame.");
            var seen = new HashSet<int> { flipbook.FrameIndex };
            var until = Time.realtimeSinceStartup + 2f; // Idle 6 fps: frame mới sau ~0.17s thật
            while (Time.realtimeSinceStartup < until && seen.Count < 2)
            {
                yield return null;
                seen.Add(flipbook.FrameIndex);
            }
            Assert.GreaterOrEqual(seen.Count, 2, "Preview không chạy Idle.");

            // Bệ Hub bị ẩn khi ở Tủ đồ; về Home thì hiện đúng skin vừa trang bị.
            Assert.IsTrue(hub.HandleBack());
            yield return null;
            Assert.AreEqual(HubScreen.Home, hub.CurrentScreen);
            Assert.AreEqual("Panda_Poinpy", preview.AppliedSkinId, "Bệ Hub phải đổi theo skin vừa trang bị.");
            AssertNoErrors();
        }

        // ---------- Gacha x1 ----------

        private static Button GachaButton(GachaScreen screen, string name)
        {
            foreach (var b in screen.GetComponentsInChildren<Button>(true))
                if (b.name == name) return b;
            Assert.Fail($"Màn Gacha không có nút {name}.");
            return null;
        }

        private IEnumerator OpenGacha(int coins, int pity, System.Action<GachaScreen, SaveSystem> then)
        {
            yield return EnterHub();
            var save = PrepareSave(coins);
            Assert.IsTrue(save.Transact(d => { d.gachaPity = pity; return true; }));
            ButtonNamed("GachaButton").onClick.Invoke();
            yield return null;
            var screen = Object.FindObjectOfType<GachaScreen>(true);
            Assert.IsNotNull(screen, "Hub thiếu GachaScreen.");
            Assert.AreEqual(HubScreen.Gacha, hub.CurrentScreen);
            then(screen, save);
        }

        private IEnumerator WaitUntilResult(GachaScreen screen)
        {
            for (var i = 0; screen.Current != GachaScreen.Phase.Result; i++)
            {
                Assert.Less(i, MaxWaitFrames, $"Gacha kẹt ở pha {screen.Current}.");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Gacha_X1_Skip_FinishesSavesOnceAndUnlocks()
        {
            GachaScreen screen = null;
            SaveSystem save = null;
            yield return OpenGacha(500, 0, (g, s) => { screen = g; save = s; });
            Assert.IsTrue(screen.Pull1.Affordable);
            Assert.IsTrue(screen.Pull1.Button.interactable);
            Assert.AreEqual("0/50", screen.Pity.LabelText);

            GachaButton(screen, "Pull1Button").onClick.Invoke();
            yield return null;
            Assert.IsTrue(screen.IsBusy);
            var pull = screen.LastReport.Pulls[0];
            var expectedCoins = pull.IsNew ? 0 : 250;
            Assert.AreEqual(expectedCoins, save.Data.coins, "Save phải ghi ngay khi bấm quay (trước animation).");
            Assert.AreEqual("500", CoinsLabel(), "Top bar giữ số cũ trong lúc quay (không lộ kết quả).");
            Assert.IsTrue(hub.BackLocked);
            Assert.AreEqual("0/50", screen.Pity.LabelText, "Pity chỉ cập nhật sau khi lật (không lộ kết quả khi thẻ còn úp).");
            Assert.IsFalse(screen.RateButtonVisible, "Nút Tỷ lệ ẩn trong lúc quay.");
            Assert.IsFalse(GachaButton(screen, "BackButton").interactable, "Back phải khoá khi đang quay.");
            Assert.IsTrue(hub.HandleBack(), "Back khi đang quay: nuốt phím, không làm gì.");
            Assert.AreEqual(HubScreen.Gacha, hub.CurrentScreen);

            // Bấm liên tục: các lượt thêm bị bỏ qua, không trừ thêm.
            Assert.IsFalse(screen.TryStart(GachaKind.Single));
            GachaButton(screen, "Pull1Button").onClick.Invoke();
            Assert.AreEqual(expectedCoins, save.Data.coins);

            GachaButton(screen, "SkipButton").onClick.Invoke();
            yield return WaitUntilResult(screen);
            Assert.IsTrue(screen.Card.IsRevealed);
            Assert.IsTrue(screen.Card.PlateVisible);
            Assert.AreEqual(Localization.Get(Bootstrap.SkinCatalog.Find(pull.SkinId).nameKey), screen.Card.PlateName);
            Assert.AreEqual(pull.IsNew ? Localization.Get("gacha.new") : Localization.Format("gacha.dup_refund", 250), screen.ResultLabel);
            Assert.AreEqual(pull.IsNew, screen.EquipNowVisible, "\"Trang bị ngay\" chỉ cho skin mới.");
            Assert.AreEqual(pull.Rarity == Rarity.Legendary ? "0/50" : "1/50", screen.Pity.LabelText);
            Assert.AreEqual(expectedCoins == 0 ? "0" : "250", CoinsLabel(), "Mở khoá top bar khi có kết quả.");

            GachaButton(screen, "OkButton").onClick.Invoke();
            yield return null;
            Assert.IsFalse(screen.IsBusy);
            Assert.IsFalse(hub.BackLocked);
            Assert.IsTrue(GachaButton(screen, "BackButton").interactable);
            Assert.IsFalse(screen.Pull1.Button.interactable, "Coin còn lại < 500 thì nút x1 phải mờ.");
            Assert.IsTrue(hub.HandleBack());
            Assert.AreEqual(HubScreen.Home, hub.CurrentScreen);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Gacha_NotEnoughCoins_ButtonsDimAndNothingSpent()
        {
            GachaScreen screen = null;
            SaveSystem save = null;
            yield return OpenGacha(499, 7, (g, s) => { screen = g; save = s; });
            Assert.IsFalse(screen.Pull1.Affordable);
            Assert.IsFalse(screen.Pull1.Button.interactable, "Thiếu xu: x1 không bấm được.");
            Assert.IsFalse(screen.Pull10.Affordable);
            Assert.Less(screen.Pull1.PriceColor.g, 0.5f, "Giá phải đỏ khi thiếu xu.");
            Assert.IsFalse(screen.TryStart(GachaKind.Single));
            Assert.IsFalse(screen.IsBusy);
            Assert.AreEqual(499, save.Data.coins);
            Assert.AreEqual(7, save.Data.gachaPity);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Gacha_Pity49_GivesLegendaryWithFxAndEquipNow()
        {
            GachaScreen screen = null;
            SaveSystem save = null;
            yield return OpenGacha(500, 49, (g, s) => { screen = g; save = s; });
            Assert.AreEqual("49/50", screen.Pity.LabelText);
            Assert.IsTrue(screen.Pity.NextLabelVisible, "Còn 1 lượt: phải báo lượt sau chắc chắn Huyền thoại.");

            GachaButton(screen, "Pull1Button").onClick.Invoke();
            yield return null;
            var pull = screen.LastReport.Pulls[0];
            Assert.AreEqual(Rarity.Legendary, pull.Rarity);
            Assert.IsTrue(pull.ByPity);
            Assert.AreEqual(0, save.Data.gachaPity);
            Assert.AreEqual("49/50", screen.Pity.LabelText, "Thanh pity không được về 0 khi thẻ Legendary còn úp.");
            Assert.IsTrue(screen.Pity.NextLabelVisible, "Nhãn 'lượt sau chắc chắn' không được đổi khi thẻ còn úp.");

            GachaButton(screen, "SkipButton").onClick.Invoke();
            yield return WaitUntilResult(screen);
            Assert.IsTrue(screen.LegendaryFxTitleVisible, "Legendary phải có chữ HUYỀN THOẠI!.");
            Assert.AreEqual("0/50", screen.Pity.LabelText);
            Assert.IsFalse(screen.Pity.NextLabelVisible);

            if (pull.IsNew)
            {
                GachaButton(screen, "GachaEquipNowButton").onClick.Invoke();
                yield return null;
                Assert.AreEqual(pull.SkinId, save.Data.equippedSkin, "Trang bị ngay phải mặc skin vừa ra.");
                Assert.IsFalse(screen.EquipNowVisible);
            }
            GachaButton(screen, "OkButton").onClick.Invoke();
            yield return null;
            Assert.IsFalse(screen.IsBusy);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Gacha_RateTable_OpensShowsRatesAndClosesBeforeBack()
        {
            GachaScreen screen = null;
            yield return OpenGacha(0, 0, (g, s) => screen = g);
            GachaButton(screen, "RateButton").onClick.Invoke();
            yield return null;
            var popup = Object.FindObjectOfType<RateTablePopup>(true);
            Assert.IsTrue(popup.IsOpen);
            CollectionAssert.AreEqual(new[] { "70%", "20%", "9%", "1%" }, popup.RateLabels);
            StringAssert.Contains("1%", popup.GuaranteeLabel);
            StringAssert.Contains("50", popup.GuaranteeLabel);

            Assert.IsTrue(hub.HandleBack());
            Assert.IsFalse(popup.IsOpen, "Back đầu tiên đóng bảng tỷ lệ.");
            Assert.AreEqual(HubScreen.Gacha, hub.CurrentScreen);
            AssertNoErrors();
        }

        // ---------- Gacha x10 ----------

        private static string Short(int coins) => CoinFormat.Short(coins);

        [UnityTest]
        public IEnumerator Gacha_X10_Skip_ChargesOnceRevealsAllAndSummarizes()
        {
            GachaScreen screen = null;
            SaveSystem save = null;
            yield return OpenGacha(10000, 0, (g, s) => { screen = g; save = s; });
            Assert.IsTrue(screen.Pull10.Affordable);

            GachaButton(screen, "Pull10Button").onClick.Invoke();
            yield return null;
            Assert.IsTrue(screen.IsBusy);
            var report = screen.LastReport;
            Assert.AreEqual(GachaKind.Ten, report.Kind);
            Assert.AreEqual(10, report.Pulls.Count);
            Assert.AreEqual(10000 - 4500 + report.TotalRefund, save.Data.coins, "x10 trừ đúng 4.500 rồi cộng hoàn; save ghi ngay.");
            Assert.AreEqual(Short(10000), CoinsLabel(), "Top bar giữ số cũ tới khi lật.");
            Assert.AreEqual("0/50", screen.Pity.LabelText, "Pity chưa đổi khi các thẻ còn úp.");
            Assert.IsFalse(screen.TryStart(GachaKind.Ten), "Đang quay: không nhận lượt thứ hai.");
            Assert.AreEqual(10000 - 4500 + report.TotalRefund, save.Data.coins);

            GachaButton(screen, "SkipButton").onClick.Invoke();
            yield return WaitUntilResult(screen);
            Assert.AreEqual(10, screen.Grid.Cells.Count);
            var refund = 0;
            for (var i = 0; i < 10; i++)
            {
                var cell = screen.Grid.Cells[i];
                var pull = report.Pulls[i];
                Assert.IsTrue(cell.IsRevealed, $"Ô {i} chưa lật.");
                Assert.AreEqual(pull.IsNew ? Localization.Get("gacha.new") : "+" + pull.Refund, cell.BadgeLabel, $"Nhãn ô {i}.");
                if (!pull.IsNew) Assert.AreEqual(225, pull.Refund);
                Assert.AreEqual(Localization.Get(Bootstrap.SkinCatalog.Find(pull.SkinId).nameKey), cell.PlateName);
                refund += pull.Refund;
            }
            Assert.AreEqual(report.TotalRefund, refund, "Tổng hoàn = tổng nhãn +225.");
            if (report.TotalRefund > 0)
                StringAssert.Contains(Localization.Format("gacha.total_refund", Short(report.TotalRefund)), screen.SummaryLabel);
            var anyNew = GachaResultGrid.BestNewIndex(report.Pulls) >= 0;
            Assert.AreEqual(anyNew, screen.EquipNowVisible, "\"Trang bị ngay\" chỉ khi có skin mới.");
            Assert.AreEqual(Short(save.Data.coins), CoinsLabel(), "Mở khoá top bar khi có kết quả.");
            Assert.AreEqual(save.Data.gachaPity + "/50", screen.Pity.LabelText);

            if (anyNew)
            {
                var best = report.Pulls[GachaResultGrid.BestNewIndex(report.Pulls)].SkinId;
                GachaButton(screen, "GachaEquipNowButton").onClick.Invoke();
                yield return null;
                Assert.AreEqual(best, save.Data.equippedSkin, "Trang bị ngay mặc skin mới hiếm nhất.");
            }
            GachaButton(screen, "OkButton").onClick.Invoke();
            yield return null;
            Assert.IsFalse(screen.IsBusy);
            Assert.IsFalse(hub.BackLocked);
            Assert.IsTrue(screen.RateButtonVisible);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Gacha_X10_TapsFlipInOrder_FlipAllLeavesLegendaryLast()
        {
            GachaScreen screen = null;
            SaveSystem save = null;
            yield return OpenGacha(4500, 45, (g, s) => { screen = g; save = s; }); // pity 45 → lượt thứ 5 chắc chắn Legendary
            // Chọn seed mà bốn lượt đầu không tự ra Legendary (tránh test chập chờn), rồi tiêm RNG cố định đó.
            var config = GachaConfig.FromBalance(Bootstrap.Balance);
            var ids = Bootstrap.SkinCatalog.IdsByRarity();
            var seed = 0;
            for (var candidate = 1; candidate < 500 && seed == 0; candidate++)
            {
                var probe = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save.Data));
                Assert.IsTrue(new GachaService(config, ids, new SeededRandom(candidate)).TryPull(probe, GachaKind.Ten, out var trial));
                var early = false;
                for (var i = 0; i < 4; i++) early |= trial.Pulls[i].Rarity == Rarity.Legendary;
                if (!early) seed = candidate;
            }
            Assert.AreNotEqual(0, seed, "Không tìm được seed phù hợp.");
            screen.UseService(new GachaService(config, ids, new SeededRandom(seed)));
            GachaButton(screen, "Pull10Button").onClick.Invoke();
            yield return null;
            var report = screen.LastReport;
            Assert.AreEqual(0, save.Data.coins - report.TotalRefund, "x10 trừ đủ 4.500.");
            Assert.AreEqual(Rarity.Legendary, report.Pulls[4].Rarity);
            var order = GachaResultGrid.FlipOrder(report.Pulls);

            var deadline = Time.realtimeSinceStartup + 20f; // theo giờ thật: batchmode chạy hàng nghìn frame/giây nên không đếm frame
            while (screen.Current != GachaScreen.Phase.WaitTap)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, $"Gacha x10 kẹt ở pha {screen.Current}.");
                yield return null;
            }
            Assert.IsTrue(screen.FlipAllVisible, "Phải có nút Lật hết.");
            Assert.AreEqual(Localization.Get("gacha.tap_to_flip"), screen.SummaryLabel);
            for (var i = 0; i < 10; i++) Assert.IsFalse(screen.Grid.Cells[i].IsRevealed);

            // Chạm 3 lần (ô nào cũng được): đúng 3 ô đầu theo thứ tự được lật.
            for (var tap = 0; tap < 3; tap++)
            {
                screen.Grid.Cells[9].TapButton.onClick.Invoke();
                yield return null;
            }
            for (var k = 0; k < order.Length; k++)
            {
                var started = screen.Grid.Cells[order[k]].IsFlipping || screen.Grid.Cells[order[k]].IsRevealed;
                Assert.AreEqual(k < 3, started, $"Thứ tự lật sai ở vị trí {k} (ô {order[k]}).");
            }

            // Lật hết: ghi frame bắt đầu lật của từng ô; Legendary phải sau tất cả.
            GachaButton(screen, "FlipAllButton").onClick.Invoke();
            var startFrame = new int[10];
            for (var i = 0; i < 10; i++) startFrame[i] = -1;
            deadline = Time.realtimeSinceStartup + 20f;
            for (var frame = 0; screen.Current != GachaScreen.Phase.Result; frame++)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, $"Gacha x10 kẹt ở pha {screen.Current}.");
                for (var i = 0; i < 10; i++)
                {
                    var c = screen.Grid.Cells[i];
                    if (startFrame[i] < 0 && (c.IsFlipping || c.IsRevealed)) startFrame[i] = frame;
                }
                yield return null;
            }
            for (var i = 0; i < 10; i++)
            {
                Assert.IsTrue(screen.Grid.Cells[i].IsRevealed);
                if (i != 4 && startFrame[i] >= 0) Assert.LessOrEqual(startFrame[i], startFrame[4], $"Ô {i} lật sau Legendary.");
            }
            Assert.AreEqual(report.PityAfter, save.Data.gachaPity);
            Assert.Less(report.PityAfter, 45, "Legendary ở lượt 5 reset pity (rồi 5 lượt sau cộng lại).");
            Assert.AreEqual(report.PityAfter + "/50", screen.Pity.LabelText, "Pity hiện sau khi lật hết.");
            Assert.IsFalse(screen.LegendaryFxTitleVisible, "Chữ HUYỀN THOẠI! phải tắt sau cú nổ để không che lưới.");
            GachaButton(screen, "OkButton").onClick.Invoke();
            yield return null;
            Assert.IsFalse(screen.IsBusy);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Gacha_X10_NotEnoughCoins_NothingSpent()
        {
            GachaScreen screen = null;
            SaveSystem save = null;
            yield return OpenGacha(4499, 3, (g, s) => { screen = g; save = s; });
            Assert.IsTrue(screen.Pull1.Affordable);
            Assert.IsFalse(screen.Pull10.Affordable);
            Assert.IsFalse(screen.Pull10.Button.interactable);
            Assert.IsFalse(screen.TryStart(GachaKind.Ten));
            Assert.IsFalse(screen.IsBusy);
            Assert.AreEqual(4499, save.Data.coins);
            Assert.AreEqual(3, save.Data.gachaPity);
            AssertNoErrors();
        }

        private static string CoinsLabel() => Object.FindObjectOfType<HubTopBar>(true).CoinsLabel;

        [UnityTest]
        public IEnumerator EquippedSkin_ShowsOnPedestalAndBuffPanel()
        {
            yield return EnterHub();
            var save = SaveSystem.Instance;
            Assert.IsNotNull(save, "Chưa có SaveSystem (Bootstrap).");
            saveSnapshot = JsonUtility.ToJson(save.Data);
            var catalog = Bootstrap.SkinCatalog;
            var preview = Object.FindObjectOfType<HubSkinPreview>();
            var panel = Object.FindObjectOfType<SkinBuffPanel>();
            Assert.IsNotNull(preview);
            Assert.IsNotNull(panel);

            var expected = new Dictionary<string, int> { { "Classic_Cat", 0 }, { "Sakura_Cat", 1 }, { "Galaxy_Cat", 2 }, { "Golden_King", 3 } };
            foreach (var pair in expected)
            {
                Assert.IsTrue(save.Transact(d => { SkinInventory.Grant(d, pair.Key); return true; }));
                Assert.IsTrue(save.TryEquipSkin(catalog, pair.Key), $"Không trang bị được {pair.Key}.");
                yield return null;
                Assert.AreEqual(pair.Key, preview.AppliedSkinId);
                var def = catalog.Find(pair.Key);
                Assert.IsNotNull(def.overrideController, $"{pair.Key}: SkinDefinition thiếu overrideController.");
                Assert.AreEqual(def.overrideController, preview.AppliedController,
                    $"{pair.Key}: sai Animator (base={((AnimatorOverrideController)def.overrideController).runtimeAnimatorController}).");
                Assert.AreEqual(pair.Value, panel.VisibleLines, $"{pair.Key}: số dòng buff.");
            }
            AssertNoErrors();
        }

        /// <summary>Props Khu Vườn cố định, mây + lấp lánh (tắt ở Thấp), nhân vật idle chuyển động, khung buff thu gọn khi không có buff.</summary>
        [UnityTest]
        public IEnumerator Hub_Props_Ambience_Idle_AndCollapsedBuffPanel()
        {
            yield return EnterHub();
            var save = SaveSystem.Instance;
            saveSnapshot = JsonUtility.ToJson(save.Data);
            save.Data.settings.graphicsQuality = 1;

            // Lần hiện ĐẦU sau khi load Hub (skin mặc định, không buff): khung phải đã thu về 1 dòng, không phải 280px.
            var firstPanel = Object.FindObjectOfType<SkinBuffPanel>();
            Assert.AreEqual(0, firstPanel.VisibleLines, "Skin mặc định không có buff.");
            Assert.Less(firstPanel.Height, 150f, $"Không có buff: khung chỉ cao 1 dòng (đang {firstPanel.Height}).");

            var props = GameObject.Find("PreviewRoot")?.transform.Find("HubProps");
            Assert.IsNotNull(props, "Hub thiếu HubProps – chạy Poinpy/Build/Rebuild All UI.");
            Assert.GreaterOrEqual(props.childCount, 4, "Cần vài prop Khu Vườn.");
            var ambience = Object.FindObjectOfType<HubAmbience>();
            Assert.IsNotNull(ambience, "Hub thiếu HubAmbience – chạy Poinpy/Build/Rebuild All UI.");

            // Idle: sprite của nhân vật phải đổi theo thời gian (animation đang chạy).
            var preview = Object.FindObjectOfType<HubSkinPreview>();
            var renderer = preview.GetComponent<SpriteRenderer>();
            var seen = new HashSet<Sprite>();
            var end = Time.realtimeSinceStartup + 2.5f;
            var sparkled = false;
            while (Time.realtimeSinceStartup < end)
            {
                seen.Add(renderer.sprite);
                sparkled |= ambience.VisibleSparkles > 0;
                yield return null;
            }
            Assert.GreaterOrEqual(seen.Count, 2, "Nhân vật giữa sảnh phải có idle animation (sprite không đổi).");
            Assert.Greater(ambience.VisibleClouds, 0, "Vừa/Cao: có mây trôi.");
            Assert.IsTrue(sparkled, "Vừa/Cao: có hạt lấp lánh.");

            // Mây: pixel-art (Point), nhỏ, nhạt, nằm trên vùng nhân vật.
            var cloudSprites = ambience.transform.Find("Clouds").GetComponentsInChildren<SpriteRenderer>();
            Assert.Greater(cloudSprites.Length, 0);
            foreach (var cloud in cloudSprites)
            {
                Assert.AreEqual(FilterMode.Point, cloud.sprite.texture.filterMode, "Mây phải là pixel-art (Point filter).");
                Assert.LessOrEqual(cloud.color.a, 0.6f, "Mây phải nhạt.");
                Assert.LessOrEqual(cloud.bounds.size.x, 4.5f, "Mây phải nhỏ (≈ nửa cỡ cũ).");
                Assert.Greater(cloud.bounds.min.y, 2.5f, "Mây không được đè vùng nhân vật / bảng tên.");
            }

            // Khung buff: không có buff thì thấp hơn khung có buff.
            var panel = Object.FindObjectOfType<SkinBuffPanel>();
            var catalog = Bootstrap.SkinCatalog;
            Assert.IsTrue(save.Transact(d => { SkinInventory.Grant(d, "Classic_Cat"); SkinInventory.Grant(d, "Golden_King"); return true; }));
            Assert.IsTrue(save.TryEquipSkin(catalog, "Classic_Cat"));
            yield return null;
            var none = panel.Height;
            Assert.IsTrue(save.TryEquipSkin(catalog, "Golden_King"));
            yield return null;
            var full = panel.Height;
            Assert.Less(none, full * 0.6f, $"Không có buff phải thu gọn (none={none}, 3 dòng={full}).");

            // Chất lượng Thấp: tắt mây + hạt phụ.
            save.Data.settings.graphicsQuality = 0;
            yield return null;
            yield return null;
            Assert.AreEqual(0, ambience.VisibleClouds, "Thấp: tắt mây.");
            Assert.AreEqual(0, ambience.VisibleSparkles, "Thấp: tắt hạt lấp lánh.");
            AssertNoErrors();
        }
    }
}
