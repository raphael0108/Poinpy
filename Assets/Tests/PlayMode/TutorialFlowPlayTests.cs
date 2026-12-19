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

        private IEnumerator EnterTutorial()
        {
            yield return Reboot();
            yield return WaitForScene(SceneId.Tutorial);
            TutorialDirector director = null;
            yield return WaitUntil(() => (director = Object.FindObjectOfType<TutorialDirector>()) != null, "Tutorial không có TutorialDirector.");
            yield return WaitUntil(() => director.Ready, "Intro Stage chưa sẵn sàng.");
        }

        [UnityTest]
        public IEnumerator FallLine_NoFalseDeath_AtTutorialStartAndEveryZoneRespawnPoint()
        {
            yield return EnterTutorial();
            var life = Object.FindObjectOfType<PlayerLife>();
            var cam = Camera.main;
            var body = life.GetComponent<Collider2D>();
            var report = new List<string>();

            yield return WaitForFrames(30);
            Assert.IsFalse(life.IsDead, "chết ngay đầu Tutorial." + life.LastCause);
            var clearance = body.bounds.min.y - (cam.transform.position.y - cam.orthographicSize);
            report.Add($"đầu: {clearance:0.00}");
            Assert.GreaterOrEqual(clearance, 0f, "chân dưới mép camera đầu Tutorial.");

            Assert.Greater(TutorialZone.All.Count, 0, "Tutorial không có TutorialZone nào để thử điểm hồi sinh.");
            foreach (var zone in TutorialZone.All)
            {
                life.RespawnAt(zone.RespawnPoint, 1f);
                yield return WaitForFrames(30);
                Assert.IsFalse(life.IsDead, $"zone '{zone.name}': chết oan sau hồi sinh ({life.LastCause}).");
                clearance = body.bounds.min.y - (cam.transform.position.y - cam.orthographicSize);
                report.Add($"{zone.name}: {clearance:0.00}");
                Assert.GreaterOrEqual(clearance, 0f, $"zone '{zone.name}': chân dưới mép camera sau hồi sinh.");
            }
            Debug.Log("[TutorialFall] chân cách mép dưới: " + string.Join(" | ", report));
            AssertNoErrors();
        }

        private static IEnumerator WaitForFrames(int frames)
        {
            for (var i = 0; i < frames; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Ftue_FullRun_ByBot()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.AreEqual(TutorialMode.Ftue, director.Mode);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted);
            var coinsBefore = SaveSystem.Instance.Data.coins;

            var started = new List<TutorialStepId> { director.Flow.Current.id };
            director.Flow.StepStarted += step => started.Add(step.id);
            var bot = new TutorialBot(director);
            yield return bot.Run(BotTimeoutSeconds);

            Assert.IsNull(bot.Failure, bot.Failure);
            Assert.AreEqual(0, director.AirCoach.Failures, "bot phóng trên không ngay lần đầu");
            Assert.AreEqual(0, director.AirLaunchPromptCount, "làm đúng ngay lần đầu: không hiện gợi ý");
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
            yield return WaitForScene(SceneId.Hub);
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

        private static Rect ViewportRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x / Screen.width, c[0].y / Screen.height, c[2].x / Screen.width, c[2].y / Screen.height);
        }

        private static bool Overlaps(Rect a, Rect b) => a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;

        private static IEnumerator RealSeconds(float seconds)
        {
            var end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }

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
            yield return RealSeconds(1.5f);

            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            var label = hud.transform.Find("SafeArea/StageLabel").GetComponent<TMPro.TMP_Text>();
            Assert.AreEqual(Localization.Get("tut.stage_label"), label.text, "Nhãn ải trong tutorial phải là 'Hướng dẫn'.");
            StringAssert.DoesNotContain("Ải", label.text);

            var overlay = director.Overlay;
            var panelRt = (RectTransform)overlay.transform.Find("Safe/InstructionPanel");
            var panel = ViewportRect(panelRt);
            var skip = ViewportRect((RectTransform)overlay.SkipButton.transform);
            Assert.IsTrue(panel.Contains(skip.min) && panel.Contains(skip.max), "Nút Bỏ qua nằm trong khung (không đè nhãn ải).");

            if (Screen.height > Screen.width * 1.6f)
            {
                foreach (var name in new[] { "TopRow", "StagePlate", "StageLabel", "ComboPlate" })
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
                var slot = Poinpy.UI.TutorialPanelPlacement.SlotRect(overlay.Slot, overlay.PanelHeightFraction);
                Assert.AreEqual(slot.center.y, panel.center.y, 0.03f, "Khung nằm ở khe đã chọn.");
            }
            Assert.IsTrue(overlay.SkipVisible);
            var skipRt = (RectTransform)overlay.SkipButton.transform;
            Assert.GreaterOrEqual(skipRt.rect.height, 48f, "Nút Bỏ qua cao tối thiểu 48 px ở màn 1080x1920.");
            var skipLabel = overlay.SkipButton.GetComponentInChildren<TMPro.TMP_Text>();
            var bodyLabel = overlay.BodyRect.GetComponent<TMPro.TMP_Text>();
            Assert.AreEqual(bodyLabel.fontSize, skipLabel.fontSize, 0.5f, "Chữ nút Bỏ qua to bằng chữ nội dung.");
            Assert.LessOrEqual(Local(overlay.Panel, overlay.TitleRect).xMax, Local(overlay.Panel, skipRt).xMin + 0.5f, "Tiêu đề không đè nút Bỏ qua.");
            AssertNoErrors();
        }

        private static Rect Local(RectTransform space, RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            var a = space.InverseTransformPoint(c[0]);
            var b = space.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        private static IEnumerator ShowAndSettle(TutorialDirector director, TutorialStepSpec step, string bodyKey)
        {
            var overlay = director.Overlay;
            overlay.ShowStep(step, step.IsConfirmOnly ? "tut.start" : null);
            if (bodyKey != null) overlay.SetBodyKey(bodyKey);
            yield return null;
            yield return null;
        }

        private static void AssertPanelHugsContent(Poinpy.UI.TutorialOverlay overlay, string what)
        {
            var panel = overlay.Panel;
            var p = Local(panel, panel);
            var title = Local(panel, overlay.TitleRect);
            var body = Local(panel, overlay.BodyRect);
            var bodyText = overlay.BodyRect.GetComponent<TMPro.TMP_Text>();
            var hintActive = overlay.HintLineRect.gameObject.activeSelf;
            var bottom = hintActive ? Local(panel, overlay.HintLineRect).yMin : body.yMin;
            var inset = Poinpy.UI.TutorialPanelPlacement.PanelInset;

            Assert.AreEqual(inset, body.xMin - p.xMin, 1.5f, $"{what}: lề trái");
            Assert.AreEqual(inset, p.xMax - body.xMax, 1.5f, $"{what}: lề phải");
            Assert.AreEqual(inset, p.yMax - title.yMax, 1.5f, $"{what}: lề trên");
            Assert.AreEqual(inset, bottom - p.yMin, 1.5f, $"{what}: lề dưới (không còn khoảng trống thừa)");
            Assert.AreEqual(bodyText.preferredHeight, body.height, 1.5f, $"{what}: ô chữ vừa khít số dòng");
            Assert.IsFalse(bodyText.isTextOverflowing, $"{what}: chữ tràn");
            Assert.LessOrEqual(overlay.PanelHeightFraction, Poinpy.UI.TutorialPanelPlacement.MaxHeightFraction + 1e-4f, $"{what}: khung cao quá khe cho phép");
            Assert.LessOrEqual(title.xMax, Local(panel, (RectTransform)overlay.SkipButton.transform).xMin + 0.5f, $"{what}: tiêu đề đè nút Bỏ qua");
        }

        [UnityTest]
        public IEnumerator Overlay_PanelHugsContent_EveryStep_BothLanguages_AndLongestEnglishWrapsInside()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var overlay = director.Overlay;
            Assert.AreEqual(TutorialStepId.Welcome, director.Flow.Current.id);
            yield return RealSeconds(0.8f);
            yield return Capture("tut_welcome.png");

            var cat = director.Life.GetComponent<Collider2D>();
            var charges = director.Steps[(int)TutorialStepId.Charges];
            var checks = new List<(TutorialStepSpec step, string body)>();
            foreach (var step in director.Steps)
                if (!step.isFinale) checks.Add((step, null));
            checks.Add((charges, TutorialSteps.ChargesApologyKey));
            checks.Add((charges, TutorialSteps.AirLaunchHintKey));

            var longest = 0;
            string longestWhat = null;
            foreach (var lang in new[] { "vi", "en" })
            {
                Localization.SetLanguage(lang);
                foreach (var (step, body) in checks)
                {
                    var what = $"{lang}/{step.id}/{body ?? step.bodyKey}";
                    yield return ShowAndSettle(director, step, body);
                    AssertPanelHugsContent(overlay, what);
                    var text = Localization.Get(body ?? step.bodyKey);
                    if (text.Length > longest) { longest = text.Length; longestWhat = what; }
                    if (step.IsConfirmOnly) continue;

                    yield return RealSeconds(1.6f);
                    var b = cat.bounds;
                    var a = Camera.main.WorldToViewportPoint(b.min);
                    var c = Camera.main.WorldToViewportPoint(b.max);
                    var catRect = Rect.MinMaxRect(a.x, a.y, c.x, c.y);
                    Assert.IsFalse(Overlaps(ViewportRect(overlay.Panel), catRect), $"{what}: khung che mèo");
                }
            }
            Localization.SetLanguage("vi");
            Debug.Log($"[Khung] câu dài nhất: {longestWhat} ({longest} ký tự)");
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

            Assert.IsTrue(overlay.FinaleVisible);
            Assert.AreEqual("tut.step.complete.title", overlay.FinaleTitleKey);
            Assert.AreEqual("Bạn đã sẵn sàng!", Localization.Get("tut.step.complete.title"));
            Assert.IsFalse(overlay.PanelVisible, "Không còn thẻ \"Tuyệt vời!\" đè lên platform.");
            Assert.IsFalse(overlay.SkipVisible, "Màn kết không có nút Bỏ qua.");
            Assert.IsFalse(overlay.ConfirmVisible, "Màn kết không có nút Vào sảnh.");
            director.RequestSkip();
            Assert.IsFalse(director.SkipPromptOpen);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted, "Chưa kết thúc thì chưa ghi.");

            yield return RealSeconds(director.Flow.Current.minShowSeconds + 0.1f);
            director.Confirm();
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

            director.DismissHazardWarn();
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

        public static string ScreenshotDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Screenshots"));

        public static IEnumerator Capture(string fileName)
        {
            if (Application.isBatchMode)
            {
                Debug.Log($"[Screenshot] bỏ qua {fileName}: batchmode không có WaitForEndOfFrame.");
                yield break;
            }
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            Directory.CreateDirectory(ScreenshotDir);
            var path = Path.Combine(ScreenshotDir, fileName);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            Debug.Log($"[Screenshot] {path}");
        }

        private IEnumerator EnterChargesOnZ2(System.Action<TutorialDirector> got)
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            director.Flow.Begin((int)TutorialStepId.Charges, TutorialSteps.StepCount - 1);
            director.Life.RespawnAt(TutorialZone.Find(TutorialChunkLibrary.ZoneLaunch).RespawnPoint, 1f);
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            yield return WaitUntil(() => sensor.IsGrounded, "Không đứng được trên Z2.");
            yield return RealSeconds(0.3f);
            got(director);
        }

        private static IEnumerator FailByHopping(TutorialDirector director, int expectedFailures)
        {
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            yield return WaitUntil(() => sensor.IsGrounded && director.Launcher.CanLaunch, "Chưa đứng vững để nhảy.");
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, 1f)));
            yield return WaitUntil(() => director.AirCoach.Failures == expectedFailures && sensor.IsGrounded,
                () => $"Nhảy tại chỗ rồi đáp lại Z2 phải tính {expectedFailures} lần thất bại (đang {director.AirCoach.Failures}).");
            yield return RealSeconds(0.2f);
        }

        private static IEnumerator LaunchAndWaitForAirPrompt(TutorialDirector director)
        {
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            yield return WaitUntil(() => sensor.IsGrounded && director.Launcher.CanLaunch, "Chưa đứng vững để phóng.");
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, GameContext.Balance.maxDragDistance)));
            yield return WaitUntil(() => director.AirLaunchPromptActive, "Gợi ý phóng trên không không hiện.");
        }

        [UnityTest]
        public IEnumerator Charges_PanelHidesOnFirstLaunch_ApologizesAfterFirstFailure_ThenHintNearApex()
        {
            TutorialDirector director = null;
            yield return EnterChargesOnZ2(d => director = d);
            var balance = GameContext.Balance;
            var overlay = director.Overlay;
            var coach = director.AirCoach;
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            var rb = director.Life.GetComponent<Rigidbody2D>();

            Assert.AreEqual("tut.step.charges.body", overlay.BodyKey);
            Assert.AreEqual("Lên bục phía trên!", Localization.Get("tut.step.charges.body"));
            Assert.IsTrue(overlay.PanelVisible, "Vào bước: hiện khung.");
            Assert.IsNull(overlay.HintLineKey);
            Assert.AreEqual(0, coach.Failures);
            yield return RealSeconds(1.0f);
            yield return Capture("tut_charges_panel.png");

            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, balance.maxDragDistance)));
            yield return null;
            Assert.IsFalse(overlay.PanelVisible, "Phóng cú đầu: khung tự ẩn.");
            Assert.AreEqual(TutorialStepId.Charges, director.Flow.Current.id, "Ẩn khung không hoàn thành bước.");
            yield return WaitUntil(() => !sensor.IsGrounded && rb.velocity.y <= 0f, "Không bay lên tới đỉnh.");
            Assert.IsFalse(director.AirLaunchPromptActive, "Lần thử đầu: để người chơi tự thử, không gợi ý.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(overlay.PanelVisible, "Đang bay: khung vẫn ẩn.");
            yield return Capture("tut_charges_hidden_in_flight.png");

            yield return WaitUntil(() => sensor.IsGrounded && coach.Failures == 1, "Đáp thấp hơn Z3 mà chưa phóng trên không phải là thất bại.");
            yield return null;
            Assert.IsTrue(overlay.PanelVisible, "Thất bại đầu: hiện lại khung.");
            Assert.AreEqual(TutorialSteps.ChargesApologyKey, overlay.BodyKey, "Thất bại đầu: câu xin lỗi.");
            Assert.AreEqual("Ôi, xin lỗi! Tôi quên nói: bạn phóng được 2 lần liên tục, lần thứ hai ngay trên không!", Localization.Get(TutorialSteps.ChargesApologyKey));
            Assert.IsNull(overlay.HintLineKey);
            yield return RealSeconds(0.6f);
            yield return Capture("tut_charges_oops_vi.png");

            Localization.SetLanguage("en");
            yield return RealSeconds(0.5f);
            Assert.AreEqual("Oops, sorry! I forgot to tell you: you can launch twice in a row, the second one in mid-air!", Localization.Get(TutorialSteps.ChargesApologyKey));
            Assert.IsTrue(overlay.PanelVisible);
            yield return Capture("tut_charges_oops_en.png");
            Localization.SetLanguage("vi");

            yield return RealSeconds(0.3f);
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, balance.maxDragDistance)));
            yield return null;
            Assert.IsFalse(overlay.PanelVisible, "Phóng tiếp: câu xin lỗi tự ẩn.");
            yield return WaitUntil(() => !sensor.IsGrounded, "Không rời đất.");
            yield return null;
            Assert.IsFalse(director.AirLaunchPromptActive, "1 lần thất bại: chờ gần đỉnh mới gợi ý.");
            yield return WaitUntil(() => director.AirLaunchPromptActive, "Gần đỉnh: phải hiện gợi ý.");
            Assert.LessOrEqual(rb.velocity.y, balance.tutorialDiveHintMaxRiseSpeed + 0.01f);
            Assert.IsTrue(overlay.Gesture.IsDrag, "Gợi ý là cử chỉ kéo (Drag).");
            Assert.AreEqual(balance.tutorialDiveSlowMoScale, Time.timeScale, 0.01f, "Làm chậm thời gian.");
            yield return Capture("tut_charges_apex_hint.png");

            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(-1.2f, 2.4f)), "Còn lượt để phóng trên không.");
            yield return null;
            yield return null;
            Assert.IsFalse(director.AirLaunchPromptActive, "Phóng trên không xong: tắt gợi ý.");
            Assert.IsFalse(overlay.Gesture.IsShown);
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Tắt làm chậm.");
            Assert.AreEqual(1, coach.Failures);

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Charges_DeathOnFirstAttempt_AlsoApologizes_AfterRespawn()
        {
            TutorialDirector director = null;
            yield return EnterChargesOnZ2(d => director = d);
            var overlay = director.Overlay;
            var respawns = director.RespawnCount;
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, GameContext.Balance.maxDragDistance)));
            yield return null;
            Assert.IsFalse(overlay.PanelVisible);
            director.Life.Die(DeathCause.Fall);
            yield return WaitUntil(() => director.RespawnCount > respawns && !director.Respawning, "Không hồi sinh.");
            yield return null;
            Assert.AreEqual(1, director.AirCoach.Failures);
            Assert.IsTrue(overlay.PanelVisible, "Hồi sinh sau thất bại đầu: hiện lại khung.");
            Assert.AreEqual(TutorialSteps.ChargesApologyKey, overlay.BodyKey);

            yield return RealSeconds(0.4f);
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, 1f)));
            yield return null;
            Assert.IsFalse(overlay.PanelVisible, "Phóng tiếp: khung xin lỗi tự ẩn.");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Charges_ThreeFailures_HintFromTheGroundLaunch_AndReminderShownAfterLanding()
        {
            TutorialDirector director = null;
            yield return EnterChargesOnZ2(d => director = d);
            for (var i = 1; i <= 3; i++) yield return FailByHopping(director, i);
            yield return null;
            Assert.IsTrue(director.Overlay.PanelVisible);
            Assert.AreEqual(TutorialSteps.AirLaunchHintKey, director.Overlay.BodyKey, "Từ lần thứ 2: nhắc ngắn thay cho câu xin lỗi.");

            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, GameContext.Balance.maxDragDistance)));
            yield return null;
            yield return null;
            Assert.IsFalse(director.Overlay.PanelVisible);
            var rb = director.Life.GetComponent<Rigidbody2D>();
            Assert.Greater(rb.velocity.y, GameContext.Balance.tutorialDiveHintMaxRiseSpeed, "Vẫn đang lao lên nhanh.");
            Assert.IsTrue(director.AirLaunchPromptActive, "Từ 3 lần: gợi ý ngay từ cú phóng đầu.");
            Assert.IsTrue(director.Overlay.Gesture.IsDrag);

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Charges_SlowMoNeverSticks_SkipPrompt_Death_AndLeavingTheStep()
        {
            TutorialDirector director = null;
            yield return EnterChargesOnZ2(d => director = d);
            var life = director.Life;
            yield return FailByHopping(director, 1);

            yield return LaunchAndWaitForAirPrompt(director);
            director.RequestSkip();
            yield return null;
            Assert.IsTrue(director.SkipPromptOpen);
            Assert.IsFalse(director.AirLaunchPromptActive, "Mở bảng bỏ qua: tắt gợi ý.");
            Assert.AreEqual(1f, TimeScaleService.SlowMo, 0.001f, "Mở bảng bỏ qua: tắt làm chậm.");
            Assert.IsFalse(director.Overlay.Gesture.IsShown);
            director.RequestSkip();
            yield return null;
            Assert.IsFalse(director.SkipPromptOpen);

            yield return WaitUntil(() => life.GetComponent<PlayerGroundSensor>().IsGrounded, "Chưa đáp.");
            yield return RealSeconds(0.3f);
            yield return LaunchAndWaitForAirPrompt(director);
            var failures = director.AirCoach.Failures;
            var respawns = director.RespawnCount;
            life.Die(DeathCause.Fall);
            Assert.IsFalse(director.AirLaunchPromptActive, "Chết: tắt gợi ý.");
            Assert.AreEqual(1f, TimeScaleService.SlowMo, 0.001f, "Chết: tắt làm chậm.");
            yield return WaitUntil(() => director.RespawnCount > respawns && !director.Respawning, "Không hồi sinh.");
            Assert.AreEqual(TutorialStepId.Charges, director.Flow.Current.id);
            Assert.AreEqual(failures + 1, director.AirCoach.Failures, "Chết là một lần thất bại, số đếm giữ qua hồi sinh.");
            yield return null;
            Assert.IsTrue(director.Overlay.PanelVisible);
            Assert.AreEqual(TutorialSteps.AirLaunchHintKey, director.Overlay.BodyKey);

            yield return RealSeconds(0.3f);
            yield return LaunchAndWaitForAirPrompt(director);
            director.Flow.Begin((int)TutorialStepId.WallBounce, TutorialSteps.StepCount - 1);
            Assert.IsFalse(director.AirLaunchPromptActive, "Rời bước: tắt gợi ý.");
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Sang WallBounce: thời gian không bị kẹt chậm.");
            Assert.AreEqual(1f, TimeScaleService.SlowMo, 0.001f);
            Assert.IsFalse(director.AirLaunchPromptActive, "Đang bay ở bước WallBounce: không bật lại gợi ý phóng trên không.");

            director.Flow.Begin((int)TutorialStepId.Charges, TutorialSteps.StepCount - 1);
            Assert.AreEqual(0, director.AirCoach.Failures, "Vào lại bước: đặt lại số lần thất bại.");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }
    }
}
