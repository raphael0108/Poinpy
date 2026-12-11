using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>
    /// FTUE chơi thật: bot dùng <see cref="ScriptedPointerSource"/> đi từ Boot qua 11 bước của Intro Stage tới Hub;
    /// chết ở một bước thì đặt lại đúng bước, không có bảng hồi sinh / Game Over, không đụng coin.
    /// </summary>
    public class TutorialFlowPlayTests
    {
        private const int MaxWaitFrames = 1800;
        private const float MinWaitSeconds = 8f;
        private const float BotTimeoutSeconds = 300f;
        private const int BotFrameRate = 60;

        private readonly List<string> errors = new List<string>();
        private string saveDir;

        [SetUp]
        public void SetUp()
        {
            errors.Clear();
            // TutorialBot chờ đỉnh quỹ đạo / giữ ngắm theo từng frame: ở 30 fps (Chất lượng Thấp, targetFrameRate) hoặc khi máy tải nặng
            // nó phóng lệch và 2 test Ftue fail ngẫu nhiên. Ghim 60 frame/s cố định (captureFramerate: mỗi frame = 1/60 s, không phụ thuộc tải máy).
            Time.captureFramerate = BotFrameRate;
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseString(Bootstrap.EditorReturnSceneKey);
#endif
            FtueRouter.TestOverride = null;
            TutorialLauncher.Clear();
            TutorialDirector.AspectOverride = 1080f / 1920f;
            saveDir = Path.Combine(Path.GetTempPath(), "PoinpyTutorialTest_" + System.Guid.NewGuid().ToString("N"));
            SavePaths.DirectoryOverride = saveDir;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            LogAssert.ignoreFailingMessages = false;
            TutorialDirector.AspectOverride = null;
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            HubLaunchIntent.Clear();

            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader kẹt ở trạng thái đang load.");
            if (Bootstrap.Instance != null) Object.Destroy(Bootstrap.Instance.gameObject);
            yield return WaitUntil(() => Bootstrap.Instance == null, "Bootstrap tạm chưa bị huỷ.");
            SavePaths.DirectoryOverride = null;
            FtueRouter.TestOverride = SceneId.Hub;
            SceneManager.LoadScene(SceneId.Boot.ToString());
            yield return WaitUntil(
                () => Bootstrap.Instance != null && SceneManager.GetActiveScene().name == SceneId.Hub.ToString() && !SceneLoader.IsLoading,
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

        private static IEnumerator WaitUntil(System.Func<bool> condition, string message) => WaitUntil(condition, () => message);

        private static IEnumerator WaitUntil(System.Func<bool> condition, System.Func<string> message)
        {
            // Fail chỉ khi vượt CẢ số frame lẫn thời gian thật (batch chạy hàng nghìn frame/giây nên số frame một mình là quá ngắn).
            var start = Time.realtimeSinceStartup;
            for (var i = 0; ; i++)
            {
                if (condition()) yield break;
                if (i >= MaxWaitFrames && Time.realtimeSinceStartup - start >= MinWaitSeconds) break;
                yield return null;
            }
            Assert.Fail(message());
        }

        private static IEnumerator Reboot()
        {
            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader kẹt ở trạng thái đang load.");
            if (Bootstrap.Instance != null) Object.Destroy(Bootstrap.Instance.gameObject);
            yield return WaitUntil(() => Bootstrap.Instance == null, "Bootstrap cũ chưa bị huỷ.");
            SceneManager.LoadScene(SceneId.Boot.ToString());
        }

        private static IEnumerator WaitForScene(SceneId id)
        {
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == id.ToString() && !SceneLoader.IsLoading,
                $"Không vào được scene {id} (đang ở {SceneManager.GetActiveScene().name}).");
            yield return null;
        }

        private string SaveText() => File.ReadAllText(Path.Combine(saveDir, SaveStore.FileName)).Replace(" ", "");

        /// <summary>Boot save trống → Tutorial, chờ Intro Stage dựng xong.</summary>
        private IEnumerator EnterTutorial()
        {
            yield return Reboot();
            yield return WaitForScene(SceneId.Tutorial);
            TutorialDirector director = null;
            yield return WaitUntil(() => (director = Object.FindObjectOfType<TutorialDirector>()) != null, "Tutorial không có TutorialDirector.");
            yield return WaitUntil(() => director.Ready, "Intro Stage chưa sẵn sàng.");
        }

        [UnityTest]
        public IEnumerator Ftue_FullRun_ByBot()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.AreEqual(TutorialMode.Ftue, director.Mode);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted);
            var coinsBefore = SaveSystem.Instance.Data.coins;

            // Thẻ ghi chú tự chuyển theo thời gian nên bot có thể bận leo lúc thẻ đổi: ghi nhận bước theo sự kiện của flow, không theo vòng lặp bot.
            var started = new List<TutorialStepId> { director.Flow.Current.id };
            director.Flow.StepStarted += step => started.Add(step.id);
            var bot = new TutorialBot(director);
            yield return bot.Run(BotTimeoutSeconds);

            Assert.IsNull(bot.Failure, bot.Failure);
            Assert.AreEqual(TutorialSteps.StepCount, started.Count, $"Số bước đã bắt đầu: {string.Join(",", started)}");
            for (var i = 0; i < TutorialSteps.StepCount; i++)
                Assert.AreEqual((TutorialStepId)i, started[i], $"Thứ tự bước sai ở vị trí {i}: {string.Join(",", started)}");

            yield return WaitForScene(SceneId.Hub);
            Assert.IsTrue(SaveSystem.Instance.Data.ftueCompleted, "Hoàn thành FTUE phải ghi ftueCompleted.");
            StringAssert.Contains("\"ftueCompleted\":true", SaveText());
            Assert.AreEqual(coinsBefore, SaveSystem.Instance.Data.coins, "Tutorial không được cộng coin vào save.");
            Debug.Log($"[TutorialBot] Xong FTUE: {bot.Launches} lần phóng, {director.RespawnCount} lần đặt lại, thứ tự {string.Join(",", started)}.");
            AssertNoErrors();

            yield return Reboot();
            yield return WaitForScene(SceneId.Hub); // lần sau vào thẳng Hub
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Ftue_FlyPastHazardZone_StillReachesPortalBuffAndHub()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var started = new List<TutorialStepId> { director.Flow.Current.id };
            var completed = new List<TutorialStepId>();
            director.Flow.StepStarted += step => started.Add(step.id);
            director.Flow.StepCompleted += step => completed.Add(step.id);
            var landedOnHazardZone = false;
            var body = director.Life.GetComponent<Collider2D>();
            void OnLanded()
            {
                if (TutorialZone.AnyContainsFeet(TutorialChunkLibrary.ZoneHazard, new Vector2(body.bounds.center.x, body.bounds.min.y)))
                    landedOnHazardZone = true;
            }
            GameEvents.PlayerLanded += OnLanded;

            var saveAtStart = SaveSystem.Instance;
            var bootstrapAtStart = Bootstrap.Instance;
            var bot = new TutorialBot(director) { FlyPastHazard = true };
            yield return bot.Run(BotTimeoutSeconds);
            GameEvents.PlayerLanded -= OnLanded;

            Assert.IsNull(bot.Failure, bot.Failure);
            Assert.IsFalse(landedOnHazardZone, "Kịch bản phải bay vượt vùng bẫy, không đáp vào đó.");
            CollectionAssert.Contains(completed, TutorialStepId.Hazard, "Bước Né bẫy phải tự hoàn thành khi lên cao hơn khu bẫy.");
            CollectionAssert.Contains(started, TutorialStepId.Portal);
            yield return WaitForScene(SceneId.Hub);
            Assert.IsTrue(SaveSystem.Instance.Data.ftueCompleted,
                $"DIAG scene={SceneManager.GetActiveScene().name} mode={director.Mode} finished={director.Finished} sameSave={ReferenceEquals(SaveSystem.Instance, saveAtStart)} " +
                $"bootstrapSame={ReferenceEquals(Bootstrap.Instance, bootstrapAtStart)} frame={Time.frameCount} save={SaveText()}");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Ftue_DeathResetsStep_NoReviveOrGameOver()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var coinsBefore = SaveSystem.Instance.Data.coins;

            var bot = new TutorialBot(director) { StopAt = TutorialStepId.Stomp, StopOn = TutorialChunkLibrary.Z7 };
            yield return bot.Run(BotTimeoutSeconds);
            Assert.IsNull(bot.Failure, bot.Failure);
            Assert.AreEqual(TutorialStepId.Stomp, director.Flow.Current.id);

            var life = director.Life;
            var respawnsBefore = director.RespawnCount;
            life.Die(DeathCause.Fall);
            Assert.IsTrue(life.IsDead);
            yield return WaitUntil(() => director.RespawnCount > respawnsBefore && !director.Respawning,
                () => $"Không đặt lại player sau khi chết. respawning={director.Respawning} count={director.RespawnCount} dead={life.IsDead} " +
                      $"timeScale={Time.timeScale} flowRunning={director.Flow.IsRunning} step={director.Flow.Index}");

            Assert.IsFalse(life.IsDead);
            Assert.AreEqual(TutorialStepId.Stomp, director.Flow.Current.id, "Chết không được đổi bước.");
            var zone = TutorialZone.Find(director.Flow.Current.respawnZoneId);
            Assert.IsNotNull(zone);
            Assert.Less(Vector2.Distance(life.transform.position, zone.RespawnPoint), 0.6f, "Phải về bục của bước trước (Z7).");
            Assert.AreEqual(director.Launcher.Charges.Max, director.Launcher.Charges.Remaining, "Đặt lại phải hồi đầy lượt.");
            Assert.IsNull(Object.FindObjectOfType<Poinpy.UI.RevivePanel>(true), "Scene Tutorial không được có bảng hồi sinh.");
            Assert.IsNull(Object.FindObjectOfType<Poinpy.UI.GameOverPanel>(true), "Scene Tutorial không được có Game Over.");
            Assert.AreEqual(coinsBefore, SaveSystem.Instance.Data.coins);
            AssertNoErrors();
        }

        // ---------- Thẻ ghi chú, bố cục, Bỏ qua, gợi ý ----------

        private static Rect ViewportRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c); // Canvas Overlay: world = pixel
            return Rect.MinMaxRect(c[0].x / Screen.width, c[0].y / Screen.height, c[2].x / Screen.width, c[2].y / Screen.height);
        }

        private static bool Overlaps(Rect a, Rect b) => a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;

        private static IEnumerator RealSeconds(float seconds)
        {
            var end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }

        /// <summary>Vào Tutorial, đợi Welcome đủ thời gian đọc rồi bấm Bắt đầu → bước Launch.</summary>
        private IEnumerator EnterLaunchStep(System.Action<TutorialDirector> got)
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            yield return RealSeconds(1.2f);
            director.Confirm();
            yield return WaitUntil(() => director.Flow.Current != null && director.Flow.Current.id == TutorialStepId.Launch, "Không sang được bước Launch.");
            got(director);
        }

        private static void Click(Transform root, string path)
        {
            var target = root.Find(path);
            Assert.IsNotNull(target, $"Không thấy {path}");
            target.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator Overlay_LabelSaysTutorial_AndPanelAvoidsHud()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            yield return RealSeconds(1.5f); // khung trượt tới khe

            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            var label = hud.transform.Find("SafeArea/StageLabel").GetComponent<TMPro.TMP_Text>();
            Assert.AreEqual(Localization.Get("tut.stage_label"), label.text, "Nhãn ải trong tutorial phải là 'Hướng dẫn'.");
            StringAssert.DoesNotContain("Ải", label.text);

            var overlay = director.Overlay;
            var panelRt = (RectTransform)overlay.transform.Find("Safe/InstructionPanel");
            var panel = ViewportRect(panelRt);
            var skip = ViewportRect((RectTransform)overlay.SkipButton.transform);
            Assert.IsTrue(panel.Contains(skip.min) && panel.Contains(skip.max), "Nút Bỏ qua nằm trong khung (không đè nhãn ải).");

            // Cửa sổ test có thể là ngang; HUD/khung chỉ có nghĩa hình học trên canvas dọc (xem TutorialOverlayLayoutTests cho hằng số).
            if (Screen.height > Screen.width * 1.6f)
            {
                foreach (var name in new[] { "TopRow", "StagePlate", "StageLabel", "ComboPlate", "LaunchBox" })
                {
                    var rt = (RectTransform)hud.transform.Find("SafeArea/" + name);
                    if (rt == null || !rt.gameObject.activeInHierarchy) continue;
                    Assert.IsFalse(Overlaps(panel, ViewportRect(rt)), $"Khung hướng dẫn che {name}: panel={panel} {name}={ViewportRect(rt)}");
                }
                var stage = ViewportRect((RectTransform)hud.transform.Find("SafeArea/StageLabel"));
                Assert.IsFalse(Overlaps(skip, stage), "Nút Bỏ qua không được đè nhãn ải.");
            }
            else
            {
                var slot = Poinpy.UI.TutorialPanelPlacement.SlotRect(overlay.Slot);
                Assert.AreEqual(slot.center.y, panel.center.y, 0.03f, "Khung nằm ở khe đã chọn.");
            }
            Assert.IsTrue(overlay.SkipVisible);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Skip_Yes_GoesToHub_AndMarksFtue()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var coinsBefore = SaveSystem.Instance.Data.coins;
            var step = director.Flow.Current.id;

            director.Overlay.SkipButton.onClick.Invoke();
            Assert.IsTrue(director.SkipPromptOpen, "Bỏ qua phải hỏi xác nhận trước.");
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "Game tạm dừng khi hộp xác nhận mở.");
            Assert.AreEqual(step, director.Flow.Current.id);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted, "Chưa xác nhận thì chưa ghi ftueCompleted.");

            Click(director.Overlay.transform, "ConfirmPopup/Card/Buttons/YesButton");
            yield return WaitForScene(SceneId.Hub);
            Assert.IsTrue(SaveSystem.Instance.Data.ftueCompleted);
            StringAssert.Contains("\"ftueCompleted\":true", SaveText());
            Assert.AreEqual(coinsBefore, SaveSystem.Instance.Data.coins);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Skip_No_StaysOnTheSameStep_AndResumes()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);

            director.Overlay.SkipButton.onClick.Invoke();
            Assert.IsTrue(director.SkipPromptOpen);
            Click(director.Overlay.transform, "ConfirmPopup/Card/Buttons/NoButton");
            yield return null;
            yield return null;
            Assert.IsFalse(director.SkipPromptOpen);
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Hộp đóng thì game chạy lại.");
            Assert.AreEqual(TutorialStepId.Launch, director.Flow.Current.id);
            Assert.IsFalse(director.Finished);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted);

            // Back/Esc cùng đường: mở rồi bấm lần nữa = đóng.
            director.RequestSkip();
            Assert.IsTrue(director.SkipPromptOpen);
            director.RequestSkip();
            Assert.IsFalse(director.SkipPromptOpen);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator PressOutsideSpotlight_DoesNotStartAiming_InsideDoes()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            var launcher = director.Launcher;
            var source = new ScriptedPointerSource();
            launcher.PointerSource = source;
            Assert.IsTrue(director.Overlay.Mask.IsShown, "Bước Launch có lớp tối + lỗ sáng ở nửa dưới.");

            var outside = new Vector2(Screen.width * 0.5f, Screen.height * 0.85f);
            source.Press(outside);
            source.MoveTo(outside + Vector2.down * (Screen.height * 0.08f));
            yield return RealSeconds(0.6f);
            Assert.IsFalse(launcher.IsAiming, "Nhấn ngoài vùng sáng không được bắt đầu ngắm.");
            source.Release();
            yield return null;

            var inside = new Vector2(Screen.width * 0.5f, Screen.height * 0.35f);
            source.Press(inside);
            source.MoveTo(inside + Vector2.down * (Screen.height * 0.08f));
            yield return RealSeconds(0.6f);
            Assert.IsTrue(launcher.IsAiming, "Nhấn trong vùng sáng phải ngắm được.");
            source.Cancel();
            yield return null;
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator StepEnd_ClearsGuidance_NothingLingers()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            var overlay = director.Overlay;
            Assert.IsTrue(overlay.Mask.IsShown);
            Assert.IsTrue(overlay.Gesture.IsDrag, "Bước Launch gợi ý kéo-thả.");
            Assert.AreEqual("tut.step.launch.title", overlay.TitleKey);

            // Nhảy vượt bục đích (Z2) lên Z3: bước Launch phải kết thúc, mọi gợi ý của nó biến mất, chữ đổi sang bước Lượt phóng.
            director.Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneCharges));
            Assert.AreEqual(TutorialStepId.Charges, director.Flow.Current.id);
            Assert.AreEqual("tut.step.charges.title", overlay.TitleKey);
            Assert.AreEqual("tut.step.charges.body", overlay.BodyKey);
            Assert.IsFalse(overlay.Mask.IsShown, "Lớp tối của bước cũ không được sót lại.");
            Assert.IsFalse(overlay.Gesture.IsShown, "Gợi ý kéo của bước cũ không được sót lại.");
            Assert.IsNull(overlay.HintLineKey);

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Notes_ShowCard_DoNotLockInput_AndAutoAdvance()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var noteSeconds = GameContext.Balance.tutorialNoteSeconds;

            director.Flow.Begin((int)TutorialStepId.Fruit, TutorialSteps.StepCount - 1);
            var overlay = director.Overlay;
            Assert.IsTrue(director.Flow.Current.isNote);
            Assert.IsTrue(overlay.PanelVisible);
            Assert.AreEqual("tut.step.fruit.title", overlay.TitleKey);
            Assert.IsTrue(overlay.NoteTappable, "Chạm thẻ để đóng.");
            Assert.IsFalse(overlay.ConfirmVisible, "Thẻ ghi chú không có nút xác nhận.");
            Assert.IsFalse(overlay.Mask.IsShown, "Thẻ ghi chú không chặn chạm.");
            Assert.IsTrue(director.Launcher.Gate.AllowsAimView && director.Launcher.Gate.AllowsLaunch && director.Launcher.Gate.AllowsDive);

            yield return RealSeconds(noteSeconds + 0.4f);
            Assert.AreEqual(TutorialStepId.Combo, director.Flow.Current.id, "Thẻ Trái cây tự chuyển.");
            Assert.AreEqual("tut.step.combo.title", overlay.TitleKey);

            yield return RealSeconds(0.8f);
            director.Confirm();
            Assert.AreEqual(TutorialStepId.Stomp, director.Flow.Current.id, "Chạm thẻ Combo = sang bước kế.");
            Assert.IsFalse(overlay.NoteTappable);
            Assert.AreEqual("tut.step.stomp.title", overlay.TitleKey);

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Buff_OnlyAfterTouchingPortal_ThenReadyFinale_TapGoesToHub_NoSkip()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var buffPanel = Object.FindObjectOfType<Poinpy.UI.BuffChoicePanel>(true);
            var overlay = director.Overlay;

            // Bước Né bẫy xong → sang Portal: KHÔNG được hiện chọn buff khi chưa chạm Cổng.
            director.Flow.Begin((int)TutorialStepId.Hazard, TutorialSteps.StepCount - 1);
            director.Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneHazard));
            yield return RealSeconds(director.Flow.Current.minShowSeconds + 0.3f);
            Assert.AreEqual(TutorialStepId.Portal, director.Flow.Current.id);
            Assert.IsFalse(buffPanel.gameObject.activeSelf, "Chưa chạm Cổng thì chưa có màn chọn buff.");
            Assert.IsFalse(director.BuffOpen);

            GameEvents.RaisePortalReached();
            yield return WaitUntil(() => buffPanel.gameObject.activeSelf, "Chạm Cổng phải mở màn chọn buff.");
            Assert.IsTrue(director.BuffOpen);
            Assert.AreEqual(TutorialStepId.Portal, director.Flow.Current.id, "Chọn xong buff mới qua bước.");
            buffPanel.Pick(0);
            yield return WaitUntil(() => director.Flow.Current != null && director.Flow.Current.id == TutorialStepId.Complete,
                "Chọn buff xong phải sang màn kết.");

            // Màn kết: phủ tối, chữ "Bạn đã sẵn sàng!", không khung, không nút Bỏ qua / Vào sảnh.
            Assert.IsTrue(overlay.FinaleVisible);
            Assert.AreEqual("tut.step.complete.title", overlay.FinaleTitleKey);
            Assert.AreEqual("Bạn đã sẵn sàng!", Localization.Get("tut.step.complete.title"));
            Assert.IsFalse(overlay.PanelVisible, "Không còn thẻ \"Tuyệt vời!\" đè lên platform.");
            Assert.IsFalse(overlay.SkipVisible, "Màn kết không có nút Bỏ qua.");
            Assert.IsFalse(overlay.ConfirmVisible, "Màn kết không có nút Vào sảnh.");
            director.RequestSkip(); // Esc/Back cũng không mở hộp Bỏ qua
            Assert.IsFalse(director.SkipPromptOpen);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted, "Chưa kết thúc thì chưa ghi.");

            yield return RealSeconds(director.Flow.Current.minShowSeconds + 0.1f);
            director.Confirm(); // chạm màn kết
            yield return WaitForScene(SceneId.Hub);
            Assert.IsTrue(SaveSystem.Instance.Data.ftueCompleted, "Kết thúc phải tự lưu ftueCompleted.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator ReadyFinale_AutoAdvancesAfterAboutTwoSeconds()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            director.Flow.Begin((int)TutorialStepId.Complete, TutorialSteps.StepCount - 1);
            Assert.IsTrue(director.Overlay.FinaleVisible);
            yield return RealSeconds(1f);
            Assert.IsFalse(director.Finished, "Chưa đủ ~2s.");
            yield return RealSeconds(GameContext.Balance.tutorialReadySeconds);
            yield return WaitForScene(SceneId.Hub);
            Assert.IsTrue(SaveSystem.Instance.Data.ftueCompleted);
            AssertNoErrors();
        }

        /// <summary>Đầu bước Bẫy game gần như đứng hình ~1s thật (viền + cảnh báo trên từng bẫy), chạm bỏ qua sớm, hết giờ tự trả tốc độ.</summary>
        [UnityTest]
        public IEnumerator HazardWarnFreeze_SlowsBriefly_ShowsWarnings_TapSkips_AndExpires()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var balance = GameContext.Balance;
            var fx = Object.FindObjectOfType<TutorialWorldFx>();
            Assert.IsNotNull(fx, "Tutorial thiếu TutorialWorldFx – chạy Poinpy/Build/Rebuild All UI.");
            Assert.IsFalse(director.HazardWarnActive, "Chưa tới bước Bẫy: không có khung dừng.");

            director.Flow.Begin((int)TutorialStepId.Hazard, TutorialSteps.StepCount - 1);
            yield return null;
            Assert.IsTrue(director.HazardWarnActive, "Đầu bước Bẫy phải có khung dừng.");
            Assert.AreEqual(balance.tutorialPromptTimeScale, Time.timeScale, 0.001f, "Game gần như đứng hình.");
            var hazards = Object.FindObjectsOfType<Hazard>().Length;
            Assert.Greater(hazards, 0, "Khu bẫy phải có bẫy.");
            Assert.AreEqual(hazards, fx.WarningCount, "Mỗi bẫy một hình TUT_Hazard_Warning.");

            var warn = fx.GetComponentInChildren<SpriteRenderer>();
            var first = warn.sprite;
            var changed = false;
            var until = Time.unscaledTime + 0.6f;
            while (Time.unscaledTime < until)
            {
                changed |= warn.sprite != first;
                yield return null;
            }
            Assert.IsTrue(changed, "Cảnh báo nhấp (đổi frame) kể cả khi timeScale ≈ 0.");

            director.DismissHazardWarn(); // chạm để bỏ qua
            Assert.IsFalse(director.HazardWarnActive);
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Chạm bỏ qua: trả tốc độ ngay.");

            director.Flow.Begin((int)TutorialStepId.Hazard, TutorialSteps.StepCount - 1);
            yield return null;
            Assert.IsTrue(director.HazardWarnActive);
            yield return RealSeconds(balance.tutorialHazardWarnSeconds + 0.4f);
            Assert.IsFalse(director.HazardWarnActive, "Hết giờ tự tắt.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Hết giờ: tốc độ bình thường.");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        /// <summary>TUT_Fruit_Collect khi ăn quả, TUT_Stage_Clear khi chạm Cổng; bước khác không có cảnh báo bẫy.</summary>
        [UnityTest]
        public IEnumerator WorldFx_FruitAndPortal_SpawnStrips_NoWarningOutsideHazardStep()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var fx = Object.FindObjectOfType<TutorialWorldFx>();
            Assert.IsNotNull(fx);
            Assert.AreEqual(0, fx.WarningCount, "Ngoài bước Bẫy không có cảnh báo.");

            var at = director.Life.transform.position + Vector3.up * 2f;
            GameEvents.RaiseFruitCollected(FruitType.Strawberry, at);
            Assert.AreEqual(1, fx.FruitFxCount);
            Assert.GreaterOrEqual(fx.ActiveCount, 1);
            yield return RealSeconds(FeelConfig.Current.tutorialFxSeconds + 0.4f);
            Assert.AreEqual(0, fx.ActiveCount, "Hiệu ứng ăn quả tự biến mất.");

            GameEvents.RaisePortalReached();
            Assert.AreEqual(1, fx.ClearFxCount, "Chạm Cổng: TUT_Stage_Clear.");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator DivePrompt_OnlyWhileAirborne_WithGentleSlowMo()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var balance = GameContext.Balance;
            director.Flow.Begin((int)TutorialStepId.Dive, TutorialSteps.StepCount - 1);
            var overlay = director.Overlay;
            var life = director.Life;
            var sensor = life.GetComponent<PlayerGroundSensor>();
            var rb = life.GetComponent<Rigidbody2D>();
            StringAssert.Contains("dậm xuống", Localization.Get("tut.step.dive.body"));
            StringAssert.Contains("phím S", Localization.Get("tut.step.dive.body"));

            yield return RealSeconds(0.5f);
            Assert.IsTrue(sensor.IsGrounded);
            Assert.IsFalse(director.DivePromptActive, "Đứng trên đất: không có gợi ý.");
            Assert.IsFalse(overlay.Gesture.IsShown);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, balance.maxDragDistance)));
            yield return WaitUntil(() => !sensor.IsGrounded && rb.velocity.y <= balance.tutorialDiveHintMaxRiseSpeed,
                "Không bay lên tới gần đỉnh.");
            yield return null;
            Assert.IsTrue(director.DivePromptActive, "Đang bay gần đỉnh: hiện gợi ý.");
            Assert.IsTrue(overlay.Gesture.IsTap, "Gợi ý là vòng chạm (Tap).");
            Assert.AreEqual(balance.tutorialDiveSlowMoScale, Time.timeScale, 0.01f, "Slow-mo nhẹ để kịp chạm.");

            Assert.IsTrue(life.GetComponent<PlayerDive>().TryDive());
            yield return null;
            yield return null;
            Assert.IsFalse(director.DivePromptActive, "Đã dậm: tắt gợi ý ngay.");
            Assert.IsFalse(overlay.Gesture.IsShown);
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Trả tốc độ bình thường.");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }
    }
}
