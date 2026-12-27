using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using Poinpy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Poinpy.Tests.PlayMode
{
    public class SettingsFlowTests
    {
        private const int MaxWaitFrames = 1800;
        private const float MinWaitSeconds = 8f;
        private const float BotTimeoutSeconds = 240f;

        private readonly List<string> errors = new List<string>();
        private string saveDir;

        [SetUp]
        public void SetUp()
        {
            errors.Clear();
            Time.captureFramerate = 60;
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseString(Bootstrap.EditorReturnSceneKey);
#endif
            FtueRouter.TestOverride = SceneId.Hub;
            TutorialLauncher.Clear();
            HubLaunchIntent.Clear();
            TutorialProgress.Clear();
            TutorialDirector.AspectOverride = 1080f / 1920f;
            Localization.SetLanguage(SaveSettings.LanguageVi);
            saveDir = Path.Combine(Path.GetTempPath(), "PoinpySettingsTest_" + System.Guid.NewGuid().ToString("N"));
            SavePaths.DirectoryOverride = saveDir;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            LogAssert.ignoreFailingMessages = false;
            TutorialDirector.AspectOverride = null;
            Time.captureFramerate = 0;
            GraphicsQualityService.Apply(GraphicsQuality.Default);
            Time.timeScale = 1f;
            HubLaunchIntent.Clear();
            TutorialProgress.Clear();

            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader kẹt ở trạng thái đang load.");
            if (Bootstrap.Instance != null) Object.Destroy(Bootstrap.Instance.gameObject);
            yield return WaitUntil(() => Bootstrap.Instance == null, "Bootstrap cũ chưa bị huỷ.");
            SavePaths.DirectoryOverride = null;
            Localization.SetLanguage(SaveSettings.LanguageVi);
            SceneManager.LoadScene(SceneId.Boot.ToString());
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == SceneId.Hub.ToString() && !SceneLoader.IsLoading,
                "Không dựng lại được Bootstrap + Hub sau test.");
            FtueRouter.TestOverride = null;
            try { if (Directory.Exists(saveDir)) Directory.Delete(saveDir, true); } catch (IOException) { }
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}\n{stackTrace}");
        }

        private void AssertNoErrors() => Assert.IsEmpty(errors, "Log lỗi trong lúc chạy:\n" + string.Join("\n---\n", errors));

        private static IEnumerator WaitUntil(System.Func<bool> condition, string message)
        {
            var start = Time.realtimeSinceStartup;
            for (var i = 0; ; i++)
            {
                if (condition()) yield break;
                if (i >= MaxWaitFrames && Time.realtimeSinceStartup - start >= MinWaitSeconds) break;
                yield return null;
            }
            Assert.Fail(message);
        }

        private static IEnumerator RebootToHub()
        {
            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader kẹt ở trạng thái đang load.");
            if (Bootstrap.Instance != null) Object.Destroy(Bootstrap.Instance.gameObject);
            yield return WaitUntil(() => Bootstrap.Instance == null, "Bootstrap cũ chưa bị huỷ.");
            SceneManager.LoadScene(SceneId.Boot.ToString());
            yield return WaitUntil(() => SceneManager.GetActiveScene().name != SceneId.Hub.ToString(), "Không rời được Hub cũ.");
            yield return WaitForScene(SceneId.Hub);
        }

        private static IEnumerator WaitForScene(SceneId id)
        {
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == id.ToString() && !SceneLoader.IsLoading,
                $"Không vào được scene {id} (đang ở {SceneManager.GetActiveScene().name}).");
            yield return null;
            yield return null;
        }

        private string SaveText() => File.ReadAllText(Path.Combine(saveDir, SaveStore.FileName)).Replace(" ", "");

        private static T Find<T>(string name) where T : Component
        {
            foreach (var c in Object.FindObjectsOfType<T>(true))
                if (c.name == name) return c;
            Assert.Fail($"Không thấy {typeof(T).Name} '{name}'.");
            return null;
        }

        private static string LabelOf(string buttonName) => Find<Button>(buttonName).GetComponentInChildren<TMP_Text>(true).text;

        private static IEnumerator RealSeconds(float seconds)
        {
            var end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }

        private static void OpenSettings()
        {
            Find<Button>("SettingsButton").onClick.Invoke();
            Assert.IsTrue(HubController.Current.IsSettingsOpen);
        }

        [UnityTest]
        public IEnumerator Settings_Language_ChangesAtOnce_AndPersistsAcrossBoot()
        {
            yield return RebootToHub();
            Assert.AreEqual("Chơi", LabelOf("PlayButton"));

            OpenSettings();
            Find<Button>("EnButton").onClick.Invoke();
            Assert.AreEqual(SaveSettings.LanguageEn, Localization.Language);
            Assert.AreEqual("Play", LabelOf("PlayButton"), "Chữ Hub phải đổi ngay.");
            Assert.AreEqual("Shop", LabelOf("ShopButton"));
            Assert.AreEqual("Replay tutorial", LabelOf("ReplayTutorialButton"), "Cả Cài đặt cũng đổi ngay.");
            StringAssert.Contains("\"language\":\"en\"", SaveText());

            yield return RebootToHub();
            Assert.AreEqual(SaveSettings.LanguageEn, Localization.Language, "Khởi động lại vẫn giữ tiếng Anh.");
            Assert.AreEqual("Play", LabelOf("PlayButton"));

            OpenSettings();
            Find<Button>("ViButton").onClick.Invoke();
            Assert.AreEqual("Chơi", LabelOf("PlayButton"));
            StringAssert.Contains("\"language\":\"vi\"", SaveText());
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Audio_SingleManager_HubMusic_SlidersDriveMixerLive_AndBootAppliesSave()
        {
            yield return RebootToHub();
            Assert.AreEqual(1, Object.FindObjectsOfType<Poinpy.Core.AudioManager>().Length, "Boot phải có đúng 1 AudioManager.");
            var audio = Poinpy.Core.AudioManager.Instance;
            Assert.IsNotNull(audio);
            Assert.IsNotNull(audio.Mixer, "AudioLibrary chưa gán mixer – chạy Poinpy/Audio/Build All Audio.");
            Assert.AreEqual(Poinpy.Core.MusicId.Hub, audio.CurrentMusic);
            Assert.AreEqual(0f, audio.DebugGetMixerDb(Poinpy.Core.AudioManager.MusicParam).Value, 0.01f, "Mặc định 1.0 = 0 dB.");

            OpenSettings();
            var popup = Object.FindObjectOfType<SettingsPopup>(true);
            popup.MusicSlider.value = 0f;
            popup.SfxSlider.value = 0.5f;
            Assert.AreEqual(-80f, audio.DebugGetMixerDb(Poinpy.Core.AudioManager.MusicParam).Value, 0.01f, "0 = tắt hẳn (−80 dB), áp ngay khi kéo.");
            Assert.AreEqual(-6.02f, audio.DebugGetMixerDb(Poinpy.Core.AudioManager.SfxParam).Value, 0.05f);
            Assert.AreEqual(1f, SaveSystem.Instance.Data.settings.musicVolume, 0.001f, "Đang kéo: save chưa ghi.");
            popup.FlushVolumes();

            yield return RebootToHub();
            Assert.AreEqual(1, Object.FindObjectsOfType<Poinpy.Core.AudioManager>().Length, "Boot lại vẫn 1 AudioManager.");
            audio = Poinpy.Core.AudioManager.Instance;
            Assert.AreEqual(-80f, audio.DebugGetMixerDb(Poinpy.Core.AudioManager.MusicParam).Value, 0.01f, "Khởi động áp âm lượng từ save.");
            Assert.AreEqual(-6.02f, audio.DebugGetMixerDb(Poinpy.Core.AudioManager.SfxParam).Value, 0.05f);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Settings_Volumes_SavedOnRelease_AndOnClose_AndShownAgain()
        {
            yield return RebootToHub();
            OpenSettings();
            var popup = Object.FindObjectOfType<SettingsPopup>(true);
            Assert.AreEqual(1f, popup.MusicSlider.value, 0.001f, "Mặc định đầy.");

            popup.MusicSlider.value = 0.3f;
            popup.SfxSlider.value = 0.6f;
            Assert.AreEqual(1f, SaveSystem.Instance.Data.settings.musicVolume, 0.001f, "Đang kéo: chưa ghi.");
            popup.FlushVolumes();
            Assert.AreEqual(0.3f, SaveSystem.Instance.Data.settings.musicVolume, 0.001f);
            Assert.AreEqual(0.6f, SaveSystem.Instance.Data.settings.sfxVolume, 0.001f);

            popup.MusicSlider.value = 0.1f;
            Assert.IsTrue(HubController.Current.HandleBack());
            Assert.IsFalse(HubController.Current.IsSettingsOpen);
            Assert.AreEqual(0.1f, SaveSystem.Instance.Data.settings.musicVolume, 0.001f);

            OpenSettings();
            Assert.AreEqual(0.1f, popup.MusicSlider.value, 0.001f, "Vào lại vẫn giữ giá trị.");
            Assert.AreEqual(0.6f, popup.SfxSlider.value, 0.001f);

            yield return RebootToHub();
            OpenSettings();
            popup = Object.FindObjectOfType<SettingsPopup>(true);
            Assert.AreEqual(0.1f, popup.MusicSlider.value, 0.001f, "Khởi động lại vẫn giữ.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Settings_StageGoalToggle_Persists()
        {
            yield return RebootToHub();
            OpenSettings();
            var popup = Object.FindObjectOfType<SettingsPopup>(true);
            Assert.IsTrue(popup.StageGoalOn, "Mặc định bật.");
            Find<Button>("StageGoalToggle").onClick.Invoke();
            Assert.IsFalse(popup.StageGoalOn);
            StringAssert.Contains("\"showStageGoal\":false", SaveText());
            Find<Button>("StageGoalToggle").onClick.Invoke();
            StringAssert.Contains("\"showStageGoal\":true", SaveText());
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Settings_ScreenShakeToggle_Persists()
        {
            yield return RebootToHub();
            OpenSettings();
            var popup = Object.FindObjectOfType<SettingsPopup>(true);
            Assert.IsTrue(popup.ScreenShakeOn, "Mặc định bật.");
            Assert.IsTrue(Poinpy.Gameplay.CameraShake.Enabled);
            Find<Button>("ScreenShakeToggle").onClick.Invoke();
            Assert.IsFalse(popup.ScreenShakeOn);
            Assert.IsFalse(Poinpy.Gameplay.CameraShake.Enabled);
            StringAssert.Contains("\"screenShake\":false", SaveText());
            Find<Button>("ScreenShakeToggle").onClick.Invoke();
            Assert.IsTrue(Poinpy.Gameplay.CameraShake.Enabled);
            StringAssert.Contains("\"screenShake\":true", SaveText());
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Settings_GraphicsQuality_DefaultsMedium_ChangesAtOnce_AndPersistsAcrossBoot()
        {
            yield return RebootToHub();
            Assert.AreEqual(GraphicsQuality.Medium, SaveSystem.Instance.Data.settings.graphicsQuality, "Mặc định Vừa.");
            Assert.AreEqual(60, Application.targetFrameRate);
            var ambience = Object.FindObjectOfType<HubAmbience>();

            OpenSettings();
            Find<Button>("QualityLowButton").onClick.Invoke();
            Assert.AreEqual(30, Application.targetFrameRate, "Thấp: 30 fps, không cần khởi động lại.");
            Assert.AreEqual(GraphicsQuality.Low, SaveSystem.Instance.Data.settings.graphicsQuality);
            StringAssert.Contains("\"graphicsQuality\":0", SaveText());
            yield return null;
            yield return null;
            Assert.AreEqual(0, ambience.VisibleClouds, "Thấp: tắt mây ngay.");
            Assert.IsFalse(Find<Outline>("QualityMediumButton").enabled);
            Assert.IsTrue(Find<Outline>("QualityLowButton").enabled, "Nút đang chọn có viền.");

            Find<Button>("QualityHighButton").onClick.Invoke();
            Assert.AreEqual(60, Application.targetFrameRate);
            yield return null;
            yield return null;
            Assert.Greater(ambience.VisibleClouds, 0, "Cao: mây hiện lại ngay.");
            Assert.AreEqual(GraphicsQuality.High, SaveSystem.Instance.Data.settings.graphicsQuality);

            Find<Button>("QualityLowButton").onClick.Invoke();
            yield return RebootToHub();
            Assert.AreEqual(GraphicsQuality.Low, SaveSystem.Instance.Data.settings.graphicsQuality, "Còn sau khởi động lại.");
            Assert.AreEqual(30, Application.targetFrameRate, "Boot áp lại 30 fps.");
            OpenSettings();
            Assert.IsTrue(Find<Outline>("QualityLowButton").enabled, "Mở Cài đặt: nút Thấp đang chọn.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Settings_Popup_FitsEveryAspect_BothLanguages_ScrollsWhenNeeded()
        {
            yield return RebootToHub();
            OpenSettings();
            var fitter = Find<ScrollablePopupFitter>("SettingsPopup");
            var aspects = new[] { 9f / 16f, 9f / 19.5f, 9f / 20f, 3f / 4f };
            foreach (var language in new[] { SaveSettings.LanguageVi, SaveSettings.LanguageEn })
            {
                Find<Button>(language == SaveSettings.LanguageVi ? "ViButton" : "EnButton").onClick.Invoke();
                yield return null;
                foreach (var aspect in aspects)
                {
                    var height = 1440f / Mathf.Sqrt(aspect);
                    var width = aspect * height;
                    var fit = fitter.Fit(height);
                    var tag = $"{language} {aspect:0.000} (canvas {width:0}×{height:0})";
                    Assert.LessOrEqual(fitter.Card.rect.height, height * 0.92f + 0.5f, $"Thẻ cao quá màn: {tag}");
                    Assert.LessOrEqual(fitter.Card.rect.width, width, $"Thẻ rộng quá màn: {tag}");
                    var viewportHeight = ((RectTransform)fitter.Scroll.transform).rect.height;
                    if (fit.Scrollable) Assert.IsTrue(fitter.Scroll.vertical && fitter.Content.rect.height > viewportHeight, $"Thiếu cuộn: {tag}");
                    else Assert.LessOrEqual(fitter.Content.rect.height, viewportHeight + 0.5f, $"Nội dung tràn mà không cuộn: {tag}");
                }
                foreach (var text in fitter.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.ForceMeshUpdate();
                    Assert.IsFalse(text.isTextOverflowing, $"Chữ tràn: {text.name} = '{text.text}' ({language})");
                }
            }
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Settings_FirstOpenRightAfterHubLoad_HasRealViewport()
        {
            yield return RebootToHub();
            OpenSettings();
            yield return null;
            SettingsLayoutAssert.Check(Find<ScrollablePopupFitter>("SettingsPopup"), "Hub, lần mở đầu");
            Find<ScrollablePopupFitter>("SettingsPopup").transform.Find("Card/CloseButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            OpenSettings();
            yield return null;
            SettingsLayoutAssert.Check(Find<ScrollablePopupFitter>("SettingsPopup"), "Hub, mở lần hai");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator HazardWarnFreeze_AlsoInLessonAndReplay()
        {
            yield return RebootToHub();
            var balance = GameContext.Balance;
            var shipped = balance.tutorialHazardWarnSeconds;
            balance.tutorialHazardWarnSeconds = 1f;
            try
            {
                OpenSettings();
                Find<Button>("ReplayTutorialButton").onClick.Invoke();
                Find<Button>("Lesson_4").onClick.Invoke();
                yield return WaitForScene(SceneId.Tutorial);
                var director = Object.FindObjectOfType<TutorialDirector>();
                Assert.AreEqual(TutorialMode.Lesson, director.Mode);
                yield return WaitUntil(() => director.Ready, "Intro Stage chưa sẵn sàng.");
                director.Flow.Begin((int)TutorialStepId.Hazard, TutorialSteps.StepCount - 1);
                yield return null;
                Assert.IsTrue(director.HazardWarnActive, "Lesson: vẫn có khung dừng bẫy.");
                director.Skip();
                yield return WaitForScene(SceneId.Hub);

                Find<Button>("PlayAllButton").onClick.Invoke();
                yield return WaitForScene(SceneId.Tutorial);
                director = Object.FindObjectOfType<TutorialDirector>();
                Assert.AreEqual(TutorialMode.Replay, director.Mode);
                yield return WaitUntil(() => director.Ready, "Intro Stage chưa sẵn sàng.");
                director.Flow.Begin((int)TutorialStepId.Hazard, TutorialSteps.StepCount - 1);
                yield return null;
                Assert.IsTrue(director.HazardWarnActive, "Replay: vẫn có khung dừng bẫy.");
                director.Skip();
                yield return WaitForScene(SceneId.Hub);
                Assert.AreEqual(1f, Time.timeScale, 0.001f);
                AssertNoErrors();
            }
            finally
            {
                balance.tutorialHazardWarnSeconds = shipped;
            }
        }

        [UnityTest]
        public IEnumerator Settings_Replay_OpensTutorialHub_BackLayersInOrder()
        {
            yield return RebootToHub();
            var hub = HubController.Current;
            OpenSettings();
            Find<Button>("ReplayTutorialButton").onClick.Invoke();
            Assert.AreEqual(HubScreen.Tutorial, hub.CurrentScreen);
            Assert.IsFalse(hub.IsSettingsOpen, "Cài đặt đóng khi sang Tutorial Hub.");

            var screen = Object.FindObjectOfType<TutorialHubScreen>(true);
            Assert.AreEqual(TutorialSteps.Lessons.Length, screen.LessonButtons.Length, "5 bài luyện tập.");
            Assert.IsNotNull(screen.PlayAllButton);
            for (var i = 0; i < screen.LessonButtons.Length; i++)
                Assert.IsTrue(screen.LessonButtons[i].interactable);

            Assert.IsTrue(hub.HandleBack());
            Assert.AreEqual(HubScreen.Home, hub.CurrentScreen);
            AssertNoErrors();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Lesson3_RunsByBot_ReturnsToTutorialHub_SaveProgressUnchanged()
        {
            yield return RebootToHub();
            var coins = SaveSystem.Instance.Data.coins;
            var skins = SaveSystem.Instance.Data.ownedSkins.Count;
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted);

            OpenSettings();
            Find<Button>("ReplayTutorialButton").onClick.Invoke();
            Find<Button>("Lesson_3").onClick.Invoke();
            yield return WaitForScene(SceneId.Tutorial);

            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.AreEqual(TutorialMode.Lesson, director.Mode);
            yield return WaitUntil(() => director.Ready, "Intro Stage chưa sẵn sàng.");
            Assert.AreEqual(TutorialStepId.Fruit, director.Flow.Current.id, "Bài 3 bắt đầu ở thẻ Trái cây.");

            var bot = new TutorialBot(director);
            yield return bot.Run(BotTimeoutSeconds);
            Assert.IsNull(bot.Failure, bot.Failure);

            yield return WaitForScene(SceneId.Hub);
            Assert.AreEqual(HubScreen.Tutorial, HubController.Current.CurrentScreen, "Xong bài → về Hub ở màn Tutorial Hub.");
            Assert.IsTrue(TutorialProgress.IsLessonDone(2));
            var badge = Object.FindObjectOfType<TutorialHubScreen>(true).transform.Find("Content/Lessons/Lesson_3/DoneBadge");
            Assert.IsNotNull(badge);
            Assert.IsTrue(badge.gameObject.activeSelf, "Bài 3 hiện dấu OK.");
            Assert.AreEqual(coins, SaveSystem.Instance.Data.coins, "Bài luyện tập không cộng coin.");
            Assert.AreEqual(skins, SaveSystem.Instance.Data.ownedSkins.Count);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted, "Bài luyện tập không ghi FTUE.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Lesson2_HopInPlaceThenFreezeTeachesAirLaunch_ByBot_ReturnsToTutorialHub()
        {
            yield return RebootToHub();
            OpenSettings();
            Find<Button>("ReplayTutorialButton").onClick.Invoke();
            Find<Button>("Lesson_2").onClick.Invoke();
            yield return WaitForScene(SceneId.Tutorial);

            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.AreEqual(TutorialMode.Lesson, director.Mode);
            yield return WaitUntil(() => director.Ready, "Intro Stage chưa sẵn sàng.");
            Assert.AreEqual(TutorialStepId.Charges, director.Flow.Current.id, "Bài 2 bắt đầu ở bước Lên cao hơn.");
            Assert.AreEqual(AirFreezeState.Idle, director.AirFreeze.State, "Vào bài: chưa đứng hình.");
            Assert.AreEqual(0, director.AirFreeze.FreezeCount);

            var started = new List<TutorialStepId> { director.Flow.Current.id };
            director.Flow.StepStarted += s => started.Add(s.id);
            var bot = new TutorialBot(director) { ChargesFailures = 1 };
            yield return bot.Run(BotTimeoutSeconds);
            Assert.IsNull(bot.Failure, bot.Failure);
            Assert.GreaterOrEqual(director.AirFreeze.FreezeCount, 1, "Nhảy tại chỗ: gần đỉnh game đứng hình chờ kéo lần nữa.");
            Assert.AreEqual(director.AirFreeze.FreezeCount, bot.FreezeFollowed, "Kéo theo bàn tay là qua bước.");
            Assert.AreEqual(0, director.Safety.ResetCount, "Không bị đặt lại.");
            CollectionAssert.AreEqual(new[] { TutorialStepId.Charges, TutorialStepId.WallBounce, TutorialStepId.Dive }, started);

            yield return WaitForScene(SceneId.Hub);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.AreEqual(HubScreen.Tutorial, HubController.Current.CurrentScreen);
            Assert.IsTrue(TutorialProgress.IsLessonDone(1));
            AssertNoErrors();
        }

        private static void AssertCardTexts(SkinCardView[] cards, string screen)
        {
            var bound = 0;
            foreach (var card in cards)
            {
                if (card.Skin == null || !card.gameObject.activeSelf) continue;
                bound++;
                var tag = $"{screen} {card.Skin.skinId} ({Localization.Language})";
                Assert.AreEqual(Localization.Get(card.Skin.nameKey), card.NameLabel, "Tên skin trên thẻ: " + tag);
                Assert.AreEqual(Localization.Get(RarityKey(card.Skin.rarity)), card.RarityLabel, "Độ hiếm trên thẻ: " + tag);
                if (card.StatusVisible)
                    CollectionAssert.Contains(new[] { Localization.Get("shop.owned"), Localization.Get("wardrobe.equipped") }, card.StatusLabel, "Nhãn trạng thái: " + tag);
            }
            Assert.Greater(bound, 0, screen + ": không có thẻ nào.");
        }

        private static string RarityKey(Rarity rarity) => "rarity." + rarity.ToString().ToLowerInvariant();

        private static void AssertWardrobePreview(WardrobeScreen wardrobe)
        {
            var skin = Bootstrap.SkinCatalog.Find(wardrobe.SelectedSkinId);
            Assert.AreEqual(Localization.Get(skin.nameKey), wardrobe.NameLabel, "Tên skin ở khung xem trước Tủ đồ.");
            Assert.AreEqual(Localization.Get(RarityKey(skin.rarity)), wardrobe.RarityLabel, "Độ hiếm ở khung xem trước Tủ đồ.");
        }

        private static void AssertHomeSkinInfo()
        {
            var info = Object.FindObjectOfType<HubSkinInfo>(true);
            var skin = Bootstrap.SkinCatalog.Find(SaveSystem.Instance.Data.equippedSkin);
            Assert.AreEqual(Localization.Get(skin.nameKey), info.NameLabel, "Tên skin ở Home.");
            Assert.AreEqual(Localization.Get(RarityKey(skin.rarity)), info.RarityLabel, "Độ hiếm ở Home.");
        }

        private static void SwitchLanguage(string language)
        {
            OpenSettings();
            Find<Button>(language == SaveSettings.LanguageVi ? "ViButton" : "EnButton").onClick.Invoke();
            Assert.AreEqual(language, Localization.Language);
        }

        private static string ShippedText(string language, string key)
        {
            var table = LocalizationTable.Parse(Resources.Load<TextAsset>(Localization.ResourcePath).text);
            Assert.IsTrue(table.TryGet(language, key, out var text), key);
            return text;
        }

        [UnityTest]
        public IEnumerator ShopAndWardrobe_CardTexts_FollowLanguage_ViEnVi()
        {
            yield return RebootToHub();
            Assert.IsTrue(SaveSystem.Instance.Transact(d => { Poinpy.Meta.SkinInventory.Grant(d, "Panda_Poinpy"); return true; }));
            var hub = HubController.Current;
            var shop = Object.FindObjectOfType<ShopScreen>(true);
            var wardrobe = Object.FindObjectOfType<WardrobeScreen>(true);
            Assert.AreNotEqual(ShippedText("vi", "rarity.common"), ShippedText("en", "rarity.common"), "Cần chữ vi/en khác nhau để test có nghĩa.");
            Assert.AreNotEqual(ShippedText("vi", "skin.Classic_Cat.name"), ShippedText("en", "skin.Classic_Cat.name"));

            Find<Button>("ShopButton").onClick.Invoke();
            yield return null;
            AssertCardTexts(shop.Cards, "Shop vi");

            foreach (var language in new[] { SaveSettings.LanguageEn, SaveSettings.LanguageVi })
            {
                var other = language == SaveSettings.LanguageEn ? SaveSettings.LanguageVi : SaveSettings.LanguageEn;

                // Đổi ngôn ngữ khi Shop đang mở.
                Assert.AreEqual(HubScreen.Shop, hub.CurrentScreen);
                SwitchLanguage(language);
                yield return null;
                AssertCardTexts(shop.Cards, "Shop đang mở, đổi sang " + language);
                Assert.IsTrue(hub.HandleBack(), "Đóng Cài đặt.");

                // Tủ đồ bị tắt lúc đổi: mở lại phải ra chữ mới.
                Assert.IsTrue(hub.HandleBack(), "Về Home.");
                AssertHomeSkinInfo();
                Find<Button>("WardrobeButton").onClick.Invoke();
                yield return null;
                AssertCardTexts(wardrobe.Cards, "Tủ đồ mở lại, " + language);
                AssertWardrobePreview(wardrobe);

                // Đổi qua lại khi Tủ đồ đang mở.
                SwitchLanguage(other);
                yield return null;
                AssertCardTexts(wardrobe.Cards, "Tủ đồ đang mở, đổi sang " + other);
                AssertWardrobePreview(wardrobe);
                SwitchLanguage(language);
                yield return null;
                AssertCardTexts(wardrobe.Cards, "Tủ đồ đang mở, đổi lại " + language);
                AssertWardrobePreview(wardrobe);
                Assert.IsTrue(hub.HandleBack(), "Đóng Cài đặt.");

                // Shop: đổi sang ngôn ngữ kia khi Shop tắt rồi mở lại, sau đó trả về ngôn ngữ của vòng này.
                Assert.IsTrue(hub.HandleBack(), "Về Home.");
                SwitchLanguage(other);
                Assert.IsTrue(hub.HandleBack(), "Đóng Cài đặt.");
                AssertHomeSkinInfo();
                Find<Button>("ShopButton").onClick.Invoke();
                yield return null;
                AssertCardTexts(shop.Cards, "Shop mở lại, " + other);
                SwitchLanguage(language);
                yield return null;
                AssertCardTexts(shop.Cards, "Shop đang mở, đổi lại " + language);
                Assert.IsTrue(hub.HandleBack(), "Đóng Cài đặt.");
            }
            Assert.AreEqual(SaveSettings.LanguageVi, Localization.Language);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator EnglishCoinWording_FitsHubTexts()
        {
            yield return RebootToHub();
            var hub = HubController.Current;
            var catalog = Bootstrap.SkinCatalog;
            Assert.IsTrue(SaveSystem.Instance.Transact(d =>
            {
                foreach (var skin in catalog.Skins) Poinpy.Meta.SkinInventory.Grant(d, skin.skinId);
                return true;
            }));
            SwitchLanguage(SaveSettings.LanguageEn);
            Assert.IsTrue(hub.HandleBack());
            StringAssert.DoesNotContain("Fruit Coin", Localization.Get("buff.skin.coin"));
            StringAssert.DoesNotContain("Fruit Coin", Localization.Get("tut.lesson.3.desc"));

            var coinSkins = 0;
            var wardrobe = Object.FindObjectOfType<WardrobeScreen>(true);
            var info = Object.FindObjectOfType<HubSkinInfo>(true);
            foreach (var skin in catalog.Skins)
            {
                var hasCoin = false;
                foreach (var line in Poinpy.Meta.SkinLoadout.From(Bootstrap.Balance, skin.skinId).BuffLines())
                    hasCoin |= line.LocalizationKey == "buff.skin.coin";
                if (!hasCoin) continue;
                coinSkins++;
                Assert.IsTrue(SaveSystem.Instance.TryEquipSkin(catalog, skin.skinId));
                yield return null;
                AssertTextsFit(info.transform, "Home " + skin.skinId, " coin");
                Find<Button>("WardrobeButton").onClick.Invoke();
                wardrobe.Select(skin.skinId);
                yield return null;
                AssertTextsFit(wardrobe.transform, "Tủ đồ " + skin.skinId, " coin");
                Assert.IsTrue(hub.HandleBack());
            }
            Assert.Greater(coinSkins, 0, "Không có skin nào có buff coin để kiểm tra.");

            hub.Show(HubScreen.Tutorial);
            yield return null;
            AssertTextsFit(Object.FindObjectOfType<TutorialHubScreen>().transform, "Hub hướng dẫn", Localization.Get("tut.lesson.3.desc"));
            hub.Show(HubScreen.Home);
            AssertNoErrors();
        }

        private static void AssertTextsFit(Transform root, string where, string mustShow)
        {
            var found = false;
            foreach (var text in root.GetComponentsInChildren<TMP_Text>())
            {
                if (!text.text.Contains(mustShow)) continue;
                found = true;
                text.ForceMeshUpdate();
                var tag = $"{where}: {text.name} = '{text.text}'";
                Assert.IsFalse(text.isTextOverflowing, "Chữ tràn: " + tag);
                var rect = text.rectTransform.rect;
                Assert.LessOrEqual(text.textBounds.size.x, rect.width + 1f, "Chữ rộng quá khung: " + tag);
                Assert.LessOrEqual(text.textBounds.size.y, rect.height + 1f, "Chữ cao quá khung: " + tag);
            }
            Assert.IsTrue(found, $"{where}: không thấy chữ '{mustShow}'.");
        }

        [UnityTest]
        public IEnumerator PlayAll_Replay_ExitReturnsToTutorialHub_WithoutSaving()
        {
            yield return RebootToHub();
            OpenSettings();
            Find<Button>("ReplayTutorialButton").onClick.Invoke();
            Find<Button>("PlayAllButton").onClick.Invoke();
            yield return WaitForScene(SceneId.Tutorial);

            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.AreEqual(TutorialMode.Replay, director.Mode);
            yield return WaitUntil(() => director.Ready, "Intro Stage chưa sẵn sàng.");
            yield return RealSeconds(0.2f);
            director.Skip();

            yield return WaitForScene(SceneId.Hub);
            Assert.AreEqual(HubScreen.Tutorial, HubController.Current.CurrentScreen);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted, "Replay không ghi FTUE.");
            AssertNoErrors();
        }
    }
}
