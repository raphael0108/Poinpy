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
    public partial class TutorialFlowPlayTests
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
            RestoreScreen();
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
            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.AreEqual(0, director.Safety.BlockedCount, "Đầu Tutorial: bị đặt lại oan." + director.Safety.LastCause);
            foreach (var zone in TutorialZone.All)
            {
                var blocked = director.Safety.BlockedCount;
                life.RespawnAt(zone.RespawnPoint, 1f);
                yield return WaitForFrames(30);
                Assert.IsFalse(life.IsDead, $"zone '{zone.name}': chết oan sau hồi sinh ({life.LastCause}).");
                Assert.AreEqual(blocked, director.Safety.BlockedCount, $"zone '{zone.name}': bị đặt lại oan sau hồi sinh ({director.Safety.LastCause}).");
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
            var probe = new TutorialResetProbe(director);
            yield return bot.Run(BotTimeoutSeconds);
            probe.Poll();
            probe.Stop();
            Debug.Log("[Ftue_FullRun_ByBot]" + probe.Report());

            Assert.IsNull(bot.Failure, bot.Failure + probe.Report());
            Assert.GreaterOrEqual(director.AirFreeze.FreezeCount, 1, "Bước 2: game đứng hình chờ kéo lần nữa.");
            Assert.AreEqual(director.AirFreeze.FreezeCount, bot.FreezeFollowed, "Mỗi lần đứng hình, bot kéo theo bàn tay.");
            Assert.AreEqual(0, director.Safety.ResetCount, "Đi đúng hướng dẫn thì không bị đặt lại lần nào." + probe.Report());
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
        public IEnumerator OneWayLedge_ApexJustUnderTheSurface_IsNotALanding_ClearingItIs()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            director.enabled = false;
            var life = director.Life;
            var rb = life.GetComponent<Rigidbody2D>();
            var body = life.GetComponent<Collider2D>();
            var sensor = life.GetComponent<PlayerGroundSensor>();
            var baseY = TutorialZone.Find(TutorialChunkLibrary.ZoneStart).transform.position.y;
            var surface = baseY + TutorialChunkLibrary.Z9.S;
            var tolerance = GameContext.Balance.landingSurfaceTolerance;
            var g = Mathf.Abs(Physics2D.gravity.y * rb.gravityScale);
            const float startFeet = 38.5f;
            const float vx = 1.98f;

            var falseLandings = new List<string>();
            var report = new List<string>();
            var fellThrough = 0;
            var stoodOnZ9 = 0;
            var landedFeet = float.NaN;
            System.Action onLanded = () => landedFeet = body.bounds.min.y;
            sensor.Landed += onLanded;
            try
            {
                for (var offset = -0.40f; offset <= 0.401f; offset += 0.02f)
                {
                    var feetToPivot = life.transform.position.y - body.bounds.min.y;
                    var pos = new Vector2(-2.6f, baseY + startFeet + feetToPivot);
                    rb.velocity = Vector2.zero;
                    rb.position = pos;
                    life.transform.position = pos;
                    Physics2D.SyncTransforms();
                    rb.velocity = new Vector2(vx, Mathf.Sqrt(2f * g * (TutorialChunkLibrary.Z9.S + offset - startFeet)));
                    yield return new WaitForFixedUpdate();
                    landedFeet = float.NaN;
                    var apex = float.NegativeInfinity;
                    var outcome = "?";
                    for (var frame = 0; frame < 240; frame++)
                    {
                        yield return new WaitForFixedUpdate();
                        var feet = body.bounds.min.y;
                        apex = Mathf.Max(apex, feet);
                        if (!float.IsNaN(landedFeet) && landedFeet < surface - tolerance)
                            falseLandings.Add($"offset {offset:+0.00;-0.00}: báo đáp khi chân ở {landedFeet - surface:+0.000;-0.000} so với mặt Z9 (đỉnh {apex - surface:+0.000;-0.000}).");
                        landedFeet = float.NaN;
                        if (rb.velocity.y < 0f && feet < surface - 0.5f) { outcome = "rơi xuyên"; fellThrough++; break; }
                        if (sensor.IsGrounded && feet >= surface - tolerance && Mathf.Abs(rb.velocity.y) < 0.05f) { outcome = "đứng trên Z9"; stoodOnZ9++; break; }
                    }
                    report.Add($"{offset:+0.00;-0.00}: đỉnh {apex - surface:+0.000;-0.000} → {outcome}");
                }
            }
            finally
            {
                sensor.Landed -= onLanded;
            }
            Debug.Log("[OneWayLedge] " + string.Join(" | ", report));
            Assert.IsEmpty(falseLandings, "Cảm biến báo đáp khi mèo chưa lên tới mặt bục một chiều:\n" + string.Join("\n", falseLandings));
            Assert.Greater(fellThrough, 0, "Quét phải có cú nhảy hụt mép (rơi xuyên) thì mới thử được lỗi.\n" + string.Join("\n", report));
            Assert.Greater(stoodOnZ9, 0, "Nhảy vượt mặt Z9 phải đáp và đứng được trên Z9.\n" + string.Join("\n", report));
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
            var diedEvents = 0;
            System.Action<DeathCause> onDied = _ => diedEvents++;
            GameEvents.PlayerDied += onDied;
            Assert.IsFalse(life.Die(DeathCause.Fall), "Tutorial: rơi không được tính là chết.");
            Assert.IsFalse(life.IsDead);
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
            GameEvents.PlayerDied -= onDied;
            Assert.AreEqual(0, diedEvents, "Tutorial không phát PlayerDied (không hiệu ứng/âm thanh chết).");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Tutorial_HazardAndEnemyAndFall_NeverKill_NoClock_NoReviveOrGameOver()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.IsNull(Object.FindObjectOfType<SpeedRushClock>(true), "Tutorial không có đồng hồ.");
            Assert.IsNull(Object.FindObjectOfType<GameFlowController>(true), "Tutorial không có luồng thua/hồi sinh.");
            Assert.IsNull(Object.FindObjectOfType<Poinpy.UI.RevivePanel>(true));
            Assert.IsNull(Object.FindObjectOfType<Poinpy.UI.GameOverPanel>(true));
            Assert.IsFalse(StageTimerRules.HasTimer(StageType.SpeedRush, GameContext.Balance), "Loại ải tutorial phát ra không được có đồng hồ.");

            var timerShown = false;
            System.Action<float, bool> onTimer = (remaining, _) => timerShown |= remaining >= 0f;
            var diedEvents = 0;
            System.Action<DeathCause> onDied = _ => diedEvents++;
            GameEvents.StageTimerChanged += onTimer;
            GameEvents.PlayerDied += onDied;
            try
            {
                var bot = new TutorialBot(director) { StopAt = TutorialStepId.Hazard };
                yield return bot.Run(BotTimeoutSeconds);
                Assert.IsNull(bot.Failure, bot.Failure);
                var life = director.Life;
                foreach (var cause in new[] { DeathCause.Hazard, DeathCause.Enemy, DeathCause.Fall })
                {
                    yield return WaitUntil(() => !director.Respawning && !life.IsInvulnerable, "Chưa hết đặt lại / bất tử.");
                    var before = director.RespawnCount;
                    Assert.IsFalse(life.Die(cause), $"{cause}: Tutorial không bao giờ chết.");
                    Assert.IsFalse(life.IsDead);
                    yield return WaitUntil(() => director.RespawnCount > before && !director.Respawning, $"{cause}: không đặt lại.");
                    Assert.AreEqual(TutorialStepId.Hazard, director.Flow.Current.id, $"{cause}: đặt lại không được đổi bước.");
                    var zone = TutorialZone.Find(director.Flow.Current.respawnZoneId);
                    Assert.Less(Vector2.Distance(life.transform.position, zone.RespawnPoint), 0.6f, $"{cause}: phải về đầu bước.");
                }
            }
            finally
            {
                GameEvents.StageTimerChanged -= onTimer;
                GameEvents.PlayerDied -= onDied;
            }
            Assert.AreEqual(0, diedEvents, "Không phát PlayerDied.");
            Assert.IsFalse(timerShown, "Tutorial không được hiện đồng hồ.");
            Assert.AreEqual(1f, Time.timeScale, "Đặt lại xong phải trả timeScale.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Tutorial_FallToLowerLedge_ResetsToStepStart()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var bot = new TutorialBot(director) { StopAt = TutorialStepId.Dive, StopOn = TutorialChunkLibrary.Z4 };
            yield return bot.Run(BotTimeoutSeconds);
            Assert.IsNull(bot.Failure, bot.Failure);
            Assert.AreEqual(TutorialStepId.Dive, director.Flow.Current.id);

            var life = director.Life;
            var rb = life.GetComponent<Rigidbody2D>();
            var lower = TutorialZone.Find(TutorialChunkLibrary.ZoneCharges);
            var before = director.RespawnCount;
            var drop = lower.RespawnPoint + Vector3.up * 0.6f;
            rb.velocity = Vector2.zero;
            rb.position = drop;
            life.transform.position = drop;
            Physics2D.SyncTransforms();

            yield return WaitUntil(() => director.RespawnCount > before && !director.Respawning,
                "Rơi xuống bục thấp hơn đầu bước (Z3 < Z4) mà không đặt lại.");
            Assert.IsFalse(life.IsDead);
            Assert.AreEqual(TutorialStepId.Dive, director.Flow.Current.id);
            var start = TutorialZone.Find(director.Flow.Current.respawnZoneId);
            Assert.Less(Vector2.Distance(life.transform.position, start.RespawnPoint), 0.6f, "Phải về đầu bước Dậm xuống (Z4).");
            Assert.AreEqual(DeathCause.Fall, director.Safety.LastCause);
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
            Assert.IsFalse(Overlaps(panel, skip), "Nút Bỏ qua tách khỏi dải chữ.");
            Assert.IsFalse(hud.PauseVisible, "Tutorial không có nút Tạm dừng.");
            var pause = ViewportRect((RectTransform)hud.transform.Find("SafeArea/TopRow/PauseButton"));
            Assert.AreEqual(pause.xMax, skip.xMax, 0.002f, "Nút Bỏ qua ở chỗ nút Tạm dừng (mép phải).");
            Assert.AreEqual(pause.yMax, skip.yMax, 0.002f, "Nút Bỏ qua ở chỗ nút Tạm dừng (mép trên).");
            foreach (var name in new[] { "TopRow/CoinBox", "TopRow/ScorePlate", "StagePlate", "StageLabel" })
            {
                var rt = (RectTransform)hud.transform.Find("SafeArea/" + name);
                if (rt == null || !rt.gameObject.activeInHierarchy) continue;
                Assert.IsFalse(Overlaps(skip, ViewportRect(rt)), $"Nút Bỏ qua đè {name}: skip={skip} {name}={ViewportRect(rt)}");
            }

            if (Screen.height > Screen.width * 1.6f)
            {
                foreach (var name in new[] { "TopRow", "StagePlate", "StageLabel", "ComboPlate" })
                {
                    var rt = (RectTransform)hud.transform.Find("SafeArea/" + name);
                    if (rt == null || !rt.gameObject.activeInHierarchy) continue;
                    Assert.IsFalse(Overlaps(panel, ViewportRect(rt)), $"Khung hướng dẫn che {name}: panel={panel} {name}={ViewportRect(rt)}");
                }
            }
            Assert.Less(panel.yMax, 0.5f, "Dải chữ nằm sát đáy màn.");
            Assert.AreEqual(overlay.StripTopPixels - Poinpy.UI.TutorialPanelPlacement.MaxPanelHeight * overlay.Panel.lossyScale.y,
                panel.yMin * Screen.height, 1f, "Dải chữ cách mép dưới vùng an toàn 30px (canvas).");
            Assert.IsTrue(overlay.SkipVisible);
            var skipRt = (RectTransform)overlay.SkipButton.transform;
            Assert.GreaterOrEqual(skipRt.rect.height, 48f, "Nút Bỏ qua cao tối thiểu 48 px ở màn 1080x1920.");
            var skipLabel = overlay.SkipButton.GetComponentInChildren<TMPro.TMP_Text>();
            var bodyLabel = overlay.BodyRect.GetComponent<TMPro.TMP_Text>();
            Assert.AreEqual(bodyLabel.fontSize, skipLabel.fontSize, 0.5f, "Chữ nút Bỏ qua to bằng chữ nội dung.");
            Assert.IsFalse(overlay.TitleRect.gameObject.activeSelf, "Khung một dòng: không còn tiêu đề.");
            Assert.LessOrEqual(overlay.Panel.rect.height, Poinpy.UI.TutorialPanelPlacement.MaxPanelHeight + 0.5f,
                "Khung hướng dẫn chỉ là dải mỏng (≤ 130 px của canvas 1920 = ≤ 7% màn dọc).");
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
            yield return WaitUntil(() => overlay.TextSettled, "Chữ trong dải chưa đổi xong.");
            yield return null;
            yield return null;
        }

        private static void AssertPanelHugsContent(Poinpy.UI.TutorialOverlay overlay, string what)
        {
            var panel = overlay.Panel;
            var p = Local(panel, panel);
            var lineRt = overlay.HintLineKey != null ? overlay.HintLineRect : overlay.BodyRect;
            var line = Local(panel, lineRt);
            var lineText = lineRt.GetComponent<TMPro.TMP_Text>();
            var skip = Local(panel, (RectTransform)overlay.SkipButton.transform);
            var inset = Poinpy.UI.TutorialPanelPlacement.PanelInset;

            Assert.IsFalse(overlay.TitleRect.gameObject.activeSelf, $"{what}: khung một dòng không có tiêu đề");
            Assert.AreEqual(2f * inset, line.xMin - p.xMin, 1.5f, $"{what}: lề trái");
            Assert.AreEqual(inset, p.xMax - line.xMax, 1.5f, $"{what}: lề phải");
            Assert.AreEqual(inset, p.yMax - line.yMax, 1.5f, $"{what}: lề trên");
            Assert.AreEqual(inset, line.yMin - p.yMin, 1.5f, $"{what}: lề dưới (không còn khoảng trống thừa)");
            Assert.IsFalse(Overlaps(p, skip), $"{what}: nút Bỏ qua phải tách khỏi dải chữ");
            lineText.ForceMeshUpdate();
            Assert.AreEqual(1, lineText.textInfo.lineCount, $"{what}: phải đúng 1 dòng");
            Assert.IsFalse(lineText.isTextOverflowing, $"{what}: chữ bị cắt");
            Assert.LessOrEqual(panel.rect.height, Poinpy.UI.TutorialPanelPlacement.MaxPanelHeight + 0.5f, $"{what}: khung cao quá khe cho phép");
        }

        [UnityTest]
        public IEnumerator Overlay_StripIsOneLine_EveryStep_BothLanguages_AndNeverCoversTheCat()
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
            checks.Add((charges, TutorialDirector.AirFreezeKey));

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
                    var panelView = ViewportRect(overlay.Panel);
                    Assert.Less(panelView.yMax, 0.5f, $"{what}: dải chữ phải ở sát đáy");
                    Assert.LessOrEqual(panelView.yMax * Screen.height, overlay.StripTopPixels + 0.5f, $"{what}: dải chữ phải ở sát đáy");
                    Assert.IsTrue(!Overlaps(panelView, catRect) || overlay.PanelFaded, $"{what}: dải chữ che mèo mà không mờ đi");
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
        public IEnumerator PressOutsideSpotlight_StillAims_SpotlightIsOnlyAHint()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            var launcher = director.Launcher;
            var source = new ScriptedPointerSource();
            launcher.PointerSource = source;
            Assert.IsTrue(director.Overlay.Mask.IsShown, "Bước Launch có lớp tối + lỗ sáng ở nửa dưới.");
            AssertNoUiBlocksTheGame("Launch (lớp tối)");

            foreach (var y in new[] { 0.85f, 0.35f })
            {
                var start = new Vector2(Screen.width * 0.5f, Screen.height * y);
                source.Press(start);
                source.MoveTo(start + Vector2.down * (Screen.height * 0.08f));
                yield return RealSeconds(0.6f);
                Assert.IsTrue(launcher.IsAiming, $"Nhấn ở y={y} (trong hay ngoài vùng sáng) đều phải ngắm được.");
                source.Cancel();
                yield return null;
            }
            AssertNoErrors();
        }

        private static IEnumerator QuickDragRelease(ScriptedPointerSource source, float y)
        {
            source.Press(DragStart(y));
            source.MoveTo(DragEnd(y));
            yield return null;
            source.Release();
            yield return null;
            yield return null;
        }

        private static Vector2 DragStart(float y) => new Vector2(Screen.width * 0.5f, Screen.height * y);

        private static Vector2 DragEnd(float y)
        {
            var ppu = Screen.height / (2f * Camera.main.orthographicSize);
            return DragStart(y) + Vector2.down * (1.5f * GameContext.Balance.minDragDistance * ppu);
        }

        private static void AssertNoUiBlocksTheGame(string what)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            Assert.IsNotNull(es, "Thiếu EventSystem.");
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            var blockers = new HashSet<string>();
            for (var x = 0.05f; x < 1f; x += 0.1f)
            for (var y = 0.03f; y < 1f; y += 0.05f)
            {
                hits.Clear();
                var data = new UnityEngine.EventSystems.PointerEventData(es) { position = new Vector2(x * Screen.width, y * Screen.height) };
                es.RaycastAll(data, hits);
                foreach (var hit in hits)
                    if (hit.gameObject.GetComponentInParent<UnityEngine.UI.Selectable>() == null) blockers.Add(hit.gameObject.name);
            }
            Assert.IsEmpty(blockers, $"{what}: UI không phải nút đang chặn chạm: {string.Join(", ", blockers)}");
        }

        [UnityTest]
        public IEnumerator FirstFrameOfTutorial_DragRelease_LaunchesTheCat_NoWaitForTextOrHand()
        {
            yield return Reboot();
            TutorialDirector director = null;
            yield return WaitUntil(() => (director = Object.FindObjectOfType<TutorialDirector>()) != null && director.Flow.IsRunning,
                "Tutorial chưa bắt đầu bước đầu.");
            var source = new ScriptedPointerSource();
            director.Launcher.PointerSource = source;
            var launches = 0;
            System.Action<bool> count = _ => launches++;
            GameEvents.PlayerLaunched += count;
            try
            {
                Assert.IsTrue(director.Ready, "Bước đầu đã bắt đầu thì phải nhận thao tác ngay.");
                Assert.IsTrue(director.Launcher.InputEnabled, "Không khoá input chờ màn mở.");
                Assert.AreEqual(TutorialStepId.Welcome, director.Flow.Current.id);
                Assert.IsFalse(director.Overlay.Gesture.IsShown, "Bàn tay chưa hiện – vẫn phải phóng được.");
                AssertNoUiBlocksTheGame("khung hình đầu");
                yield return QuickDragRelease(source, 0.6f);
                Assert.AreEqual(1, launches, "Kéo-thả ngay khung hình đầu của tutorial phải phóng mèo.");
                Assert.AreEqual(TutorialStepId.Welcome, director.Flow.Current.id, "Phóng trong lúc thẻ Chào mừng: vẫn phóng bình thường.");
            }
            finally
            {
                GameEvents.PlayerLaunched -= count;
            }
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator StepTransition_DragInProgressOrStartedOnTheSameFrame_StillLaunches()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            var launcher = director.Launcher;
            var source = new ScriptedPointerSource();
            launcher.PointerSource = source;
            var launches = 0;
            System.Action<bool> count = _ => launches++;
            GameEvents.PlayerLaunched += count;
            try
            {
                yield return RealSeconds(1.2f);
                source.Press(DragStart(0.45f));
                source.MoveTo(DragEnd(0.45f));
                yield return WaitUntil(() => launcher.IsAiming, "Không ngắm được ở bước Launch.");

                director.Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneCharges));
                Assert.AreEqual(TutorialStepId.Charges, director.Flow.Current.id);
                Assert.IsTrue(launcher.IsAiming, "Chuyển bước không được huỷ cú kéo đang dở.");
                yield return null;
                Assert.IsTrue(launcher.IsAiming);
                source.Release();
                yield return null;
                yield return null;
                Assert.AreEqual(1, launches, "Thả tay sau khi chuyển bước phải phóng.");

                var sensor = director.Life.GetComponent<PlayerGroundSensor>();
                yield return WaitUntil(() => sensor.IsGrounded && launcher.CanLaunch && !director.Respawning, "Mèo chưa đáp lại.");

                var pressedOnStepStart = false;
                System.Action<TutorialStepSpec> onStart = _ =>
                {
                    if (pressedOnStepStart) return;
                    pressedOnStepStart = true;
                    source.Press(DragStart(0.45f));
                    source.MoveTo(DragEnd(0.45f));
                };
                director.Flow.StepStarted += onStart;
                director.Flow.Begin((int)TutorialStepId.Fruit, TutorialSteps.StepCount - 1);
                director.Flow.StepStarted -= onStart;
                Assert.IsTrue(pressedOnStepStart);
                Assert.AreEqual(TutorialStepId.Fruit, director.Flow.Current.id);
                yield return null;
                source.Release();
                yield return null;
                yield return null;
                Assert.AreEqual(2, launches, "Kéo-thả ngay khung hình chuyển sang thẻ ghi chú phải phóng.");
                Assert.AreEqual(TutorialStepId.Fruit, director.Flow.Current.id, "Phóng trong lúc thẻ: thẻ vẫn chạy bình thường.");
                AssertNoUiBlocksTheGame("thẻ Trái cây");
            }
            finally
            {
                GameEvents.PlayerLaunched -= count;
            }
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Strip_AtTheBottom_SkipTopRight_ForEveryCatPosition_FadeWhenCatIsUnderIt()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            var overlay = director.Overlay;
            var cam = Camera.main;
            var brain = cam.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null) brain.enabled = false;
            var rb = director.Life.GetComponent<Rigidbody2D>();
            var cat = director.Life.transform;
            var stripY = ViewportRect(overlay.Panel).center.y;
            var settle = GameContext.Balance.tutorialPanelSwitchSeconds + 0.3f;
            var sawFaded = false;
            var sawSolid = false;
            var sawHandFade = false;
            rb.simulated = false;
            // Mèo bị dời giữa không trung nên bàn tay thường đã ẩn; bật như lúc đứng hình để vẫn kiểm được bàn tay chạm dải chữ.
            overlay.SetDragPrompt(director.Flow.Current.demoDrag, true, ignoreGate: true);
            foreach (var vy in new[] { 0.08f, 0.25f, 0.45f, 0.6f, stripY, 0.85f, 0.3f })
            foreach (var vx in new[] { 0.2f, 0.5f, 0.8f })
            {
                var world = cam.ViewportToWorldPoint(new Vector3(vx, vy, -cam.transform.position.z));
                cat.position = new Vector3(world.x, world.y, cat.position.z);
                yield return RealSeconds(settle);
                var view = cam.WorldToViewportPoint(cat.position);
                var panel = ViewportRect(overlay.Panel);
                var skip = ViewportRect((RectTransform)overlay.SkipButton.transform);
                var what = $"mèo ở ({view.x:0.00},{view.y:0.00})";
                Assert.IsTrue(overlay.PanelVisible && overlay.SkipVisible, what);
                Assert.Less(panel.yMax, 0.5f, $"{what}: dải chữ rời đáy màn ({panel})");
                Assert.LessOrEqual(panel.yMax * Screen.height, overlay.StripTopPixels + 0.5f, $"{what}: dải chữ rời đáy màn ({panel})");
                Assert.GreaterOrEqual(skip.yMin, 0.5f, $"{what}: nút Bỏ qua phải ở góc trên ({skip})");
                Assert.Greater(skip.xMin, 0.5f, $"{what}: nút Bỏ qua phải ở góc phải ({skip})");
                Assert.IsTrue(overlay.SkipButton.interactable, $"{what}: nút Bỏ qua vẫn bấm được");
                if (Mathf.Abs(view.y - panel.center.y) < 0.02f && view.x > panel.xMin && view.x < panel.xMax)
                {
                    Assert.IsTrue(overlay.PanelFaded, $"{what}: mèo nằm dưới dải chữ thì dải phải mờ");
                    Assert.Less(overlay.PanelAlpha, 0.6f, $"{what}: dải chưa mờ");
                    sawFaded = true;
                }
                if (overlay.HandOverStrip)
                {
                    Assert.IsTrue(overlay.PanelFaded, $"{what}: bàn tay chạm dải chữ thì dải phải mờ");
                    sawHandFade = true;
                }
                else if (view.y - 0.07f > panel.yMax + 0.01f)
                {
                    Assert.IsFalse(overlay.PanelFaded, $"{what}: mèo và bàn tay ở trên dải chữ thì dải chữ rõ");
                    Assert.Greater(overlay.PanelAlpha, 0.9f, $"{what}: dải chữ phải rõ lại");
                    sawSolid = true;
                }
            }
            Assert.IsTrue(sawFaded, "Phải kiểm được trường hợp mèo sát mép dưới.");
            Assert.IsTrue(sawSolid, "Phải kiểm được trường hợp dải chữ rõ.");
            Assert.IsTrue(sawHandFade, "Phải kiểm được trường hợp bàn tay chạm dải chữ.");
            rb.simulated = true;
            if (brain != null) brain.enabled = true;
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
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
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Charges), overlay.BodyKey);
            Assert.IsFalse(overlay.Mask.IsShown, "Lớp tối của bước cũ không được sót lại.");
            Assert.IsTrue(overlay.Gesture.IsDrag, "Bước 2 có bàn tay riêng chỉ cú phóng đầu.");
            Assert.IsNull(overlay.HintLineKey);

            director.Flow.Begin((int)TutorialStepId.Fruit, TutorialSteps.StepCount - 1);
            Assert.IsFalse(overlay.Gesture.IsShown, "Bước không có gợi ý: bàn tay của bước trước không được sót lại.");
            Assert.IsFalse(overlay.Mask.IsShown);
            Assert.IsNull(overlay.HintLineKey);

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Energy_BarHiddenUntilFruitStep_NoEmptyHint_StepsStartAboveFloor()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            Assert.IsNotNull(hud.EnergyBar, "Tutorial chưa có thanh năng lượng – dựng lại Tutorial Scene.");
            var bar = hud.EnergyBar;
            Assert.IsFalse(bar.IsVisible, "Thanh năng lượng chỉ hiện từ bước Trái cây.");
            Assert.IsFalse(bar.ShowEmptyHint, "Tutorial không hiện dòng \"Hết năng lượng\".");

            director.Flow.Begin((int)TutorialStepId.Fruit, TutorialSteps.StepCount - 1);
            Assert.IsTrue(bar.IsVisible, "Bước Trái cây: hiện thanh năng lượng.");
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Fruit), director.Overlay.BodyKey);

            director.Launcher.Energy.Spend(director.Launcher.Energy.Current);
            yield return null;
            Assert.IsFalse(bar.IsHintShowing);

            director.Flow.Begin((int)TutorialStepId.Combo, TutorialSteps.StepCount - 1);
            Assert.GreaterOrEqual(director.Launcher.Energy.Current, EnergyRules.RespawnFloor(GameContext.Balance),
                "Mỗi bước bắt đầu với đủ năng lượng để cú phóng luôn đủ sức.");
            Assert.IsTrue(bar.IsVisible);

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
        public IEnumerator PortalShop_TwoCoins_AllCardsCostTwo_BuySpendsBoth()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var buffPanel = Object.FindObjectOfType<Poinpy.UI.BuffChoicePanel>(true);
            var price = Bootstrap.Balance.tutorialBuffPrice;
            Assert.AreEqual(2, price, "Q9: buff tutorial giá 2 coin.");
            director.Flow.Begin((int)TutorialStepId.Portal, TutorialSteps.StepCount - 1);
            for (var i = 0; i < price; i++) GameEvents.RaiseCoinCollected(Vector3.zero);
            Assert.AreEqual(price, director.Session.RunCoins);

            GameEvents.RaisePortalReached();
            yield return WaitUntil(() => buffPanel.gameObject.activeSelf, "Chạm Cổng phải mở cửa hàng.");
            Assert.AreEqual(price, buffPanel.Coins);
            Assert.IsTrue(buffPanel.SkipInteractable, "Tutorial cũng có nút Bỏ qua bấm được.");
            for (var i = 0; i < buffPanel.Shown.Count; i++)
            {
                Assert.AreEqual(price, buffPanel.Prices[i].Amount);
                Assert.IsFalse(buffPanel.Prices[i].Free, "Đủ coin thì không có thẻ miễn phí.");
                Assert.IsTrue(buffPanel.CanPick(i));
                StringAssert.Contains(price.ToString(), buffPanel.PriceText(i), "Thẻ phải ghi rõ giá.");
            }
            buffPanel.Pick(1);
            yield return WaitUntil(() => director.Flow.Current != null && director.Flow.Current.id == TutorialStepId.Complete,
                "Mua buff xong phải sang màn kết.");
            Assert.AreEqual(0, director.Session.RunCoins, "Mua buff giá 2 phải trừ hết 2 coin.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator PortalShop_NotEnoughCoins_FirstCardFree_OthersLocked_StillPasses()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var buffPanel = Object.FindObjectOfType<Poinpy.UI.BuffChoicePanel>(true);
            director.Flow.Begin((int)TutorialStepId.Portal, TutorialSteps.StepCount - 1);
            GameEvents.RaiseCoinCollected(Vector3.zero);
            Assert.AreEqual(1, director.Session.RunCoins);

            GameEvents.RaisePortalReached();
            yield return WaitUntil(() => buffPanel.gameObject.activeSelf, "Chạm Cổng phải mở cửa hàng.");
            Assert.IsTrue(buffPanel.Prices[0].Free, "Thiếu coin: thẻ đầu miễn phí để luôn qua được.");
            StringAssert.Contains(Localization.Get("buff.shop.free"), buffPanel.PriceText(0));
            Assert.IsTrue(buffPanel.CanPick(0));
            for (var i = 1; i < buffPanel.Shown.Count; i++)
            {
                Assert.IsFalse(buffPanel.CanPick(i), "Thẻ còn lại thiếu coin phải khoá.");
                Assert.AreEqual(FeelConfig.Current.buffLockedAlpha, buffPanel.CardAlpha(i), 0.01f, "Thẻ thiếu coin phải mờ.");
            }
            buffPanel.Pick(1);
            Assert.AreEqual(-1, buffPanel.PickedIndex, "Thẻ thiếu coin không mua được.");
            buffPanel.Pick(0);
            yield return WaitUntil(() => director.Flow.Current != null && director.Flow.Current.id == TutorialStepId.Complete,
                "Lấy thẻ miễn phí xong phải sang màn kết.");
            Assert.AreEqual(1, director.Session.RunCoins, "Thẻ miễn phí không trừ coin.");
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
            var shipped = balance.tutorialHazardWarnSeconds;
            balance.tutorialHazardWarnSeconds = 1f;
            try
            {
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
            }
            finally
            {
                balance.tutorialHazardWarnSeconds = shipped;
            }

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
            Assert.IsFalse(director.DivePromptActive, "Đứng trên đất: không có vòng chạm.");
            Assert.IsTrue(director.DiveLaunchPromptActive, "Đứng trên đất: nhắc phóng lên trước.");
            Assert.IsTrue(overlay.Gesture.IsDrag, "Đứng trên đất: bàn tay kéo, không phải vòng chạm.");
            Assert.Greater(director.DiveLaunchDrag.sqrMagnitude, 0.01f, "có cú kéo mẫu");
            Assert.AreEqual(TutorialDirector.DiveLaunchFirstKey, overlay.BodyKey);
            Assert.AreEqual("Phóng lên trước đã!", Localization.Get(TutorialDirector.DiveLaunchFirstKey));
            Localization.SetLanguage("en");
            Assert.AreEqual("Launch up first!", Localization.Get(TutorialDirector.DiveLaunchFirstKey));
            Localization.SetLanguage("vi");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, balance.maxDragDistance)));
            yield return WaitUntil(() => !sensor.IsGrounded && rb.velocity.y <= balance.tutorialDiveHintMaxRiseSpeed,
                "Không bay lên tới gần đỉnh.");
            yield return null;
            Assert.IsTrue(director.DivePromptActive, "Đang bay gần đỉnh: hiện gợi ý.");
            Assert.IsFalse(director.DiveLaunchPromptActive, "Đã bay: tắt nhắc phóng.");
            Assert.IsTrue(overlay.Gesture.IsTap, "Gợi ý là vòng chạm (Tap).");
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Dive), overlay.BodyKey, "Đang bay: \"Chạm nhanh để dậm xuống\".");
            Assert.AreEqual("Chạm nhanh để dậm xuống", Localization.Get(overlay.BodyKey));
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

        private static IEnumerator LaunchAndWaitForFreeze(TutorialDirector director)
        {
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            yield return WaitUntil(() => sensor.IsGrounded && director.Launcher.CanLaunch, "Chưa đứng vững để phóng.");
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, GameContext.Balance.maxDragDistance)));
            yield return WaitUntil(() => director.AirFreezeActive, "Gần đỉnh cú phóng đầu: game phải đứng hình chờ kéo.");
        }

        private static IEnumerator DragLikeAPlayer(TutorialDirector director, ScriptedPointerSource source, Vector2 drag, System.Action<bool> aimedWhileFrozen)
        {
            var ppu = Screen.height / (2f * Camera.main.orthographicSize);
            var start = new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);
            source.Press(start);
            source.MoveTo(start + Vector2.down * (0.8f * ppu));
            yield return RealSeconds(0.3f);
            aimedWhileFrozen(director.Launcher.IsAiming && director.AirFreezeActive && Time.timeScale == 0f);
            source.MoveTo(start - drag * ppu);
            yield return null;
            yield return null;
            source.Release();
            yield return null;
        }

        private static Vector2 HandError(Vector2 drag, float degrees, float length)
        {
            var a = (Mathf.Atan2(drag.y, drag.x) * Mathf.Rad2Deg + degrees) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Min(drag.magnitude * (1f + length), GameContext.Balance.maxDragDistance);
        }

        [UnityTest]
        public IEnumerator Charges_FollowingTheHand_WithHandError_StillReachesZ3([Values(0, 1, 2, 3, 4)] int corner)
        {
            var errors = new[] { (0f, 0f, 0f, 0f), (8f, -0.15f, -8f, 0.15f), (-8f, 0.15f, 8f, -0.15f), (8f, 0.15f, 8f, 0.15f), (-8f, -0.15f, -8f, -0.15f) };
            var (hopDeg, hopLen, airDeg, airLen) = errors[corner];
            TutorialDirector director = null;
            yield return EnterChargesOnZ2(d => director = d);
            var hop = director.Steps[(int)TutorialStepId.Charges].demoDrag;
            Assert.Greater(hop.sqrMagnitude, 0.01f);
            Assert.Less(hop.x, 0f, "cú mẫu đầu nghiêng về phía Z3 (bên trái)");
            Assert.IsTrue(director.Launcher.TryLaunch(HandError(hop, hopDeg, hopLen)));
            yield return WaitUntil(() => director.AirFreezeActive, $"cú đầu lệch ({hopDeg}°, {hopLen:P0}) không đứng hình.");
            var air = director.AirFreezeDrag;
            var body = director.Life.GetComponent<Collider2D>();
            var frozen = new Vector2(body.bounds.center.x, body.bounds.min.y);
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            var rb = director.Life.GetComponent<Rigidbody2D>();
            Assert.IsTrue(director.Launcher.TryLaunch(HandError(air, airDeg, airLen)));
            var v0 = rb.velocity;
            var apex = frozen.y;
            var landed = Vector2.zero;
            var resets = director.Safety.ResetCount;
            yield return WaitUntil(() =>
            {
                apex = Mathf.Max(apex, body.bounds.min.y);
                if (landed == Vector2.zero && sensor.IsGrounded && rb.velocity.y <= 0.01f) landed = new Vector2(body.bounds.center.x, body.bounds.min.y);
                return landed != Vector2.zero || director.Safety.ResetCount > resets;
            }, $"lệch tay (cú đầu {hopDeg}°/{hopLen:P0}, cú hai {airDeg}°/{airLen:P0}): không đáp xuống đâu cả.");
            yield return RealSeconds(0.5f);
            Assert.AreNotEqual(TutorialStepId.Charges, director.Flow.Current.id,
                $"lệch tay (cú đầu {hopDeg}°/{hopLen:P0}, cú hai {airDeg}°/{airLen:P0}): hop {hop}, đứng hình ở {frozen} (gốc Z2={TutorialZone.Find(TutorialChunkLibrary.ZoneLaunch).transform.position.y}), " +
                $"cú hai mẫu {air} → v {v0}, đỉnh chân {apex:0.00}, đáp {landed}");
            Assert.AreEqual(TutorialStepId.WallBounce, director.Flow.Current.id);
            Assert.AreEqual(0, director.Safety.ResetCount, "Không bị đặt lại.");
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Charges_ReplanOnANewSpot_SpreadsOverFrames_HidesHandUntilReady_DragStillLaunches()
        {
            TutorialDirector director = null;
            yield return EnterChargesOnZ2(d => director = d);
            var overlay = director.Overlay;
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            var step = director.Steps[(int)TutorialStepId.Charges];
            var source = new ScriptedPointerSource();
            director.Launcher.PointerSource = source;
            Assert.IsFalse(director.ChargesHopPending, "Đứng đúng chỗ đã tính sẵn: dùng lại kết quả, không tính lại.");
            Assert.IsTrue(overlay.Gesture.IsDrag);
            var start = TutorialZone.Find(TutorialChunkLibrary.ZoneLaunch).RespawnPoint;

            director.Life.RespawnAt(start + Vector3.right * 0.8f, 1f);
            yield return WaitUntil(() => director.ChargesHopPending, "Đứng chỗ mới trên Z2: phải tính lại cú mẫu.");
            var frames = 0;
            var t0 = Time.realtimeSinceStartup;
            while (director.ChargesHopPending)
            {
                Assert.IsFalse(overlay.Gesture.IsDrag, "Đang tính cú mẫu: chưa hiện bàn tay.");
                Assert.Less(Time.realtimeSinceStartup - t0, 30f, "Tính cú mẫu quá lâu.");
                frames++;
                yield return null;
            }
            Debug.Log($"[ChargesHopJob] {director.ChargesHopSlices} khung, khung lâu nhất {director.ChargesHopMaxSliceMs:0.00} ms");
            Assert.Greater(director.ChargesHopSlices, 1, "Việc tính được chia ra nhiều khung hình.");
            Assert.Greater(frames, 1);
            Assert.IsTrue(sensor.IsGrounded);
            Assert.Greater(step.demoDrag.sqrMagnitude, 0.01f);
            Assert.IsTrue(overlay.Gesture.IsDrag, "Tính xong: hiện bàn tay.");

            director.Life.RespawnAt(start + Vector3.left * 0.8f, 1f);
            yield return WaitUntil(() => director.ChargesHopPending, "Đứng chỗ mới khác: tính lại.");
            yield return WaitUntil(() => sensor.IsGrounded && director.Launcher.CanLaunch, "Chưa đứng vững để phóng.");
            Assert.IsTrue(director.ChargesHopPending, "Vẫn đang tính khi người chơi bắt đầu kéo.");
            Assert.IsFalse(overlay.Gesture.IsDrag);
            var launches = 0;
            System.Action<bool> onLaunch = _ => launches++;
            GameEvents.PlayerLaunched += onLaunch;
            var aimed = false;
            try
            {
                var ppu = Screen.height / (2f * Camera.main.orthographicSize);
                var from = new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);
                source.Press(from);
                source.MoveTo(from + Vector2.down * (0.8f * ppu));
                yield return RealSeconds(0.1f);
                aimed = director.Launcher.IsAiming;
                source.MoveTo(from - new Vector2(0f, GameContext.Balance.maxDragDistance) * ppu);
                yield return null;
                yield return null;
                source.Release();
                yield return null;
            }
            finally
            {
                GameEvents.PlayerLaunched -= onLaunch;
            }
            Assert.IsTrue(aimed, "Đang tính cú mẫu vẫn ngắm được.");
            Assert.AreEqual(1, launches, "Đang tính cú mẫu vẫn kéo phóng được.");
            Assert.IsFalse(director.ChargesHopPending, "Phóng rồi: bỏ việc tính cú mẫu.");
            Assert.IsFalse(overlay.Gesture.IsDrag);
            yield return WaitUntil(() => director.AirFreezeActive, "Cú phóng trong lúc chờ vẫn tới điểm đứng hình như thường.");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Charges_FreezesNearApex_TimeScaleZero_ShowsHandAndOneLine_DragResumes()
        {
            TutorialDirector director = null;
            yield return EnterChargesOnZ2(d => director = d);
            var balance = GameContext.Balance;
            var overlay = director.Overlay;
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            var rb = director.Life.GetComponent<Rigidbody2D>();
            var source = new ScriptedPointerSource();
            director.Launcher.PointerSource = source;

            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Charges), overlay.BodyKey);
            Assert.AreEqual("Phóng lên bục cao", Localization.Get(overlay.BodyKey));
            Assert.IsTrue(overlay.PanelVisible, "Vào bước: hiện dải chữ.");
            Assert.Greater(director.Steps[(int)TutorialStepId.Charges].demoDrag.sqrMagnitude, 0.01f, "Bước 2 có bàn tay chỉ cú phóng đầu.");
            Assert.IsTrue(overlay.Gesture.IsDrag, "Bàn tay chỉ cú phóng đầu.");
            Assert.IsNull(overlay.HintLineKey);
            yield return RealSeconds(1.0f);
            yield return Capture("tut_charges_start.png");

            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, balance.maxDragDistance)));
            yield return null;
            Assert.IsTrue(overlay.PanelVisible, "Phóng cú đầu: dải chữ vẫn hiện.");
            Assert.IsTrue(overlay.SkipVisible, "Phóng cú đầu: nút Bỏ qua vẫn hiện.");
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Charges), overlay.BodyKey, "Phóng cú đầu: giữ nguyên chữ của bước.");
            Assert.IsFalse(overlay.Gesture.IsShown, "Phóng cú đầu: tắt bàn tay.");
            Assert.IsFalse(director.AirFreezeActive, "Vừa rời bục: chưa đứng hình.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            yield return WaitUntil(() => director.AirFreezeActive, "Gần đỉnh: game phải đứng hình chờ kéo.");
            Assert.IsFalse(sensor.IsGrounded);
            Assert.LessOrEqual(rb.velocity.y, balance.tutorialAirFreezeRiseSpeed + 0.01f, "Chỉ đứng hình khi gần đỉnh.");
            Assert.AreEqual(0f, Time.timeScale, 0.0001f, "DỪNG HẲN game (timeScale 0), không chỉ làm chậm.");
            Assert.IsTrue(TimeScaleService.Held);
            Assert.IsFalse(TimeScaleService.Paused, "Đứng hình không phải Tạm dừng – vẫn kéo được.");
            Assert.IsTrue(overlay.PanelVisible, "Hiện 1 dòng.");
            Assert.AreEqual(TutorialDirector.AirFreezeKey, overlay.HintLineKey);
            Assert.AreEqual("Kéo thêm lần nữa!", Localization.Get(TutorialDirector.AirFreezeKey));
            Assert.LessOrEqual(overlay.Panel.rect.height, Poinpy.UI.TutorialPanelPlacement.MaxPanelHeight + 0.5f, "Chỉ 1 dải chữ mỏng.");
            Assert.IsTrue(overlay.Gesture.IsDrag, "Hiện bàn tay kéo.");
            Assert.AreEqual(1, director.AirFreeze.FreezeCount);
            yield return Capture("tut_charges_freeze_vi.png");
            Localization.SetLanguage("en");
            yield return null;
            Assert.AreEqual("Drag once more!", Localization.Get(TutorialDirector.AirFreezeKey));
            yield return Capture("tut_charges_freeze_en.png");
            Localization.SetLanguage("vi");

            var frozenAt = director.Life.transform.position;
            yield return RealSeconds(1.2f);
            Assert.IsTrue(director.AirFreezeActive, "Không tự hết giờ: chờ tới khi người chơi kéo.");
            Assert.Less(Vector3.Distance(frozenAt, director.Life.transform.position), 0.001f, "Mèo đứng yên giữa không trung.");

            var aimed = false;
            yield return DragLikeAPlayer(director, source, director.AirFreezeDrag, a => aimed = a);
            Assert.IsTrue(aimed, "Phải ngắm được trong lúc đứng hình.");
            yield return null;
            Assert.IsFalse(director.AirFreezeActive, "Kéo xong: chạy tiếp.");
            Assert.IsFalse(TimeScaleService.Held);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsNull(overlay.HintLineKey, "Tắt dòng chữ.");
            Assert.IsFalse(overlay.Gesture.IsShown, "Tắt bàn tay.");

            yield return WaitUntil(() => director.Flow.Current != null && director.Flow.Current.id != TutorialStepId.Charges,
                "Kéo theo bàn tay phải lên được bục Z3.");
            Assert.AreEqual(TutorialStepId.WallBounce, director.Flow.Current.id);
            Assert.AreEqual(1, director.AirFreeze.FreezeCount);
            Assert.AreEqual(0, director.Safety.ResetCount, "Không bị đặt lại lần nào.");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Charges_WeakFirstLaunch_NoFreeze_LandsBackOnZ2_HandShownAgain_NoApology()
        {
            TutorialDirector director = null;
            yield return EnterChargesOnZ2(d => director = d);
            var overlay = director.Overlay;
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();

            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, 0.4f)), "Cú phóng yếu: từ đỉnh không còn tới được Z3.");
            var minScale = 1f;
            yield return WaitUntil(() =>
            {
                minScale = Mathf.Min(minScale, Time.timeScale);
                return !sensor.IsGrounded;
            }, "Không rời bục.");
            yield return WaitUntil(() =>
            {
                minScale = Mathf.Min(minScale, Time.timeScale);
                return sensor.IsGrounded;
            }, "Không đáp lại.");
            yield return null;

            Assert.AreEqual(0, director.AirFreeze.FreezeCount, "Từ đỉnh không tới được Z3 thì không đứng hình (tránh kẹt).");
            Assert.AreEqual(1f, minScale, 0.001f, "Không làm chậm/đứng hình.");
            Assert.AreEqual(TutorialStepId.Charges, director.Flow.Current.id);
            Assert.IsTrue(overlay.PanelVisible, "Đáp lại Z2: hiện lại dải chữ.");
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Charges), overlay.BodyKey, "Không có câu xin lỗi.");
            Assert.AreNotEqual("tut.step.charges.oops", overlay.BodyKey);
            yield return WaitUntil(() => overlay.Gesture.IsDrag, "Bàn tay demo không hiện lại sau khi đáp.");
            Assert.GreaterOrEqual(director.HandGroundSeconds, FeelConfig.Current.tutorialHandLandDelaySeconds,
                "Bàn tay chỉ hiện lại khi mèo đã đứng trên bục đủ lâu.");
            Assert.AreEqual(0, director.Safety.ResetCount, "Đáp lại Z2 không phải là rơi.");

            yield return LaunchAndWaitForFreeze(director);
            Assert.AreEqual(1, director.AirFreeze.FreezeCount, "Thử lại cú mạnh: lần này đứng hình.");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Charges_FallToFloor_ResetsToZ2_ShowsStepAgain_NoApology()
        {
            TutorialDirector director = null;
            yield return EnterChargesOnZ2(d => director = d);
            var overlay = director.Overlay;
            var respawns = director.RespawnCount;
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, GameContext.Balance.maxDragDistance)));
            yield return null;
            Assert.IsTrue(overlay.PanelVisible && overlay.SkipVisible, "Đang bay ở bước Charges: dải chữ và nút Bỏ qua vẫn hiện.");
            Assert.IsFalse(director.Life.Die(DeathCause.Fall), "Tutorial không chết.");
            yield return WaitUntil(() => director.RespawnCount > respawns && !director.Respawning, "Không đặt lại.");
            yield return null;
            Assert.AreEqual(TutorialStepId.Charges, director.Flow.Current.id);
            Assert.Less(Vector2.Distance(director.Life.transform.position, TutorialZone.Find(TutorialChunkLibrary.ZoneLaunch).RespawnPoint), 0.6f,
                "Đặt lại về đầu bước (Z2).");
            Assert.IsTrue(overlay.PanelVisible, "Đặt lại: hiện lại dải chữ của bước.");
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Charges), overlay.BodyKey, "Không có câu xin lỗi.");
            Assert.AreEqual(AirFreezeState.Idle, director.AirFreeze.State);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Charges_FreezeNeverSticks_SkipPrompt_Reset_AndLeavingTheStep()
        {
            TutorialDirector director = null;
            yield return EnterChargesOnZ2(d => director = d);
            var life = director.Life;

            yield return LaunchAndWaitForFreeze(director);
            director.RequestSkip();
            yield return null;
            Assert.IsTrue(director.SkipPromptOpen);
            Assert.AreEqual(0f, Time.timeScale, 0.0001f);
            director.RequestSkip();
            yield return null;
            Assert.IsFalse(director.SkipPromptOpen);
            Assert.IsTrue(director.AirFreezeActive, "Đóng bảng Bỏ qua: vẫn đứng hình chờ kéo.");
            Assert.AreEqual(0f, Time.timeScale, 0.0001f);

            var respawns = director.RespawnCount;
            Assert.IsFalse(life.Die(DeathCause.Fall));
            Assert.IsFalse(director.AirFreezeActive, "Đặt lại: thả đứng hình.");
            Assert.IsFalse(TimeScaleService.Held);
            yield return WaitUntil(() => director.RespawnCount > respawns && !director.Respawning, "Không đặt lại.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Đặt lại xong: thời gian chạy bình thường.");
            Assert.AreEqual(TutorialStepId.Charges, director.Flow.Current.id);

            yield return RealSeconds(0.3f);
            yield return LaunchAndWaitForFreeze(director);
            director.Flow.Begin((int)TutorialStepId.WallBounce, TutorialSteps.StepCount - 1);
            Assert.IsFalse(director.AirFreezeActive, "Rời bước: thả đứng hình.");
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Sang WallBounce: thời gian không bị kẹt.");
            Assert.IsFalse(TimeScaleService.Held);
            yield return RealSeconds(0.8f);
            Assert.IsFalse(director.AirFreezeActive, "Đang bay ở bước WallBounce: không đứng hình.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            director.Flow.Begin((int)TutorialStepId.Charges, TutorialSteps.StepCount - 1);
            Assert.AreEqual(AirFreezeState.Idle, director.AirFreeze.State, "Vào lại bước: bắt đầu lại.");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(TimeScaleService.Held, "Rời tutorial: không còn giữ.");
            AssertNoErrors();
        }
    

        private static IEnumerator EnterWallBounceOnZ3(float x, System.Action<TutorialDirector> got)
        {
            yield return Reboot();
            yield return WaitForScene(SceneId.Tutorial);
            TutorialDirector director = null;
            yield return WaitUntil(() => (director = Object.FindObjectOfType<TutorialDirector>()) != null && director.Ready, "Intro Stage chưa sẵn sàng.");
            yield return PlaceOnWallStep(director, x, TutorialChunkLibrary.ZoneCharges);
            got(director);
        }

        private static IEnumerator PlaceOnWallStep(TutorialDirector director, float x, int zoneId)
        {
            director.Flow.Begin((int)TutorialStepId.WallBounce, TutorialSteps.StepCount - 1);
            var zone = TutorialZone.Find(zoneId);
            director.Life.RespawnAt(new Vector3(x, zone.RespawnPoint.y, 0f), 0f);
            yield return WaitStanding(director);
            Assert.AreEqual(TutorialStepId.WallBounce, director.Flow.Current.id);
        }

        private static IEnumerator WaitStanding(TutorialDirector director)
        {
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            var rb = director.Life.GetComponent<Rigidbody2D>();
            yield return WaitUntil(() => sensor.IsGrounded && rb.velocity.sqrMagnitude < 0.02f && !director.Respawning, "Mèo chưa đứng yên.");
            yield return RealSeconds(0.3f);
        }

        private static Vector2 CatViewport(TutorialDirector director)
        {
            var body = director.Life.GetComponent<Collider2D>();
            var p = Camera.main.WorldToViewportPoint(body.bounds.center);
            return new Vector2(p.x, p.y);
        }

        private static void AssertHandOnCat(TutorialDirector director, string what, float tolerance = 0.03f)
        {
            var gesture = director.Overlay.Gesture;
            Assert.IsTrue(gesture.IsShown, $"{what}: không có bàn tay.");
            var cat = CatViewport(director);
            Assert.Less(Vector2.Distance(gesture.From, cat), tolerance,
                $"{what}: bàn tay bắt đầu ở {gesture.From}, mèo ở {cat} – phải bắt đầu ngay trên mèo.");
        }

        private static float FeetY(TutorialDirector director) =>
            director.Life.GetComponent<Collider2D>().bounds.min.y - TutorialZone.Find(TutorialChunkLibrary.ZoneStart).transform.position.y;

        [UnityTest]
        public IEnumerator WallBounce_FollowingTheDemoHand_PassesOnTheFirstTry_FromAnywhereOnZ3()
        {
            TutorialDirector director = null;
            var xs = new[] { -4.1f, -3.2f, -2.3f, -1.4f, -0.6f };
            yield return EnterWallBounceOnZ3(xs[0], d => director = d);
            var launches = 0;
            var bounces = 0;
            System.Action<bool> onLaunch = _ => launches++;
            System.Action onBounce = () => bounces++;
            GameEvents.PlayerLaunched += onLaunch;
            GameEvents.WallBounced += onBounce;
            try
            {
                foreach (var x in xs)
                {
                    if (x != xs[0]) yield return PlaceOnWallStep(director, x, TutorialChunkLibrary.ZoneCharges);
                    var bot = new TutorialBot(director);
                    Assert.IsTrue(director.Overlay.Gesture.IsDrag, $"x={x}: bước Nảy tường có bàn tay demo.");
                    AssertHandOnCat(director, $"x={x}");
                    var resets = director.RespawnCount;
                    launches = bounces = 0;
                    yield return bot.FollowDemoHand();
                    yield return WaitUntil(() => director.Flow.Current == null || director.Flow.Current.id != TutorialStepId.WallBounce,
                        () => $"x={x}: làm đúng bàn tay demo mà chưa qua bước (nảy {bounces}, chân y={FeetY(director):0.00}).");
                    Assert.AreEqual(TutorialStepId.Dive, director.Flow.Current.id, $"x={x}");
                    Assert.AreEqual(1, launches, $"x={x}: qua ngay cú kéo đầu tiên.");
                    Assert.GreaterOrEqual(bounces, 1, $"x={x}: cú demo phải nảy tường.");
                    Assert.AreEqual(resets, director.RespawnCount, $"x={x}: không bị đặt lại.");
                }
            }
            finally
            {
                GameEvents.PlayerLaunched -= onLaunch;
                GameEvents.WallBounced -= onBounce;
            }
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator WallBounce_FullBotRun_FollowsTheHand_PassesWallBounceInOneAttempt()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var bot = new TutorialBot(director) { StopAt = TutorialStepId.Dive, StopOn = TutorialChunkLibrary.Z4 };
            yield return bot.Run(BotTimeoutSeconds);
            Assert.IsNull(bot.Failure, bot.Failure);
            Assert.AreEqual(1, bot.AttemptsAt(TutorialStepId.WallBounce), "kéo đúng bàn tay demo thì qua Nảy tường ngay lần đầu.");
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator WallBounce_FlushAgainstTheWall_HandStepsAwayFirst_ThenBounces_NoReset()
        {
            TutorialDirector director = null;
            yield return EnterWallBounceOnZ3(-4.56f, d => director = d);
            var bot = new TutorialBot(director);
            var resets = director.RespawnCount;
            var trace = new System.Text.StringBuilder();
            System.Action onLand = () => trace.Append($" land({director.Life.GetComponent<Collider2D>().bounds.center.x:0.00},{FeetY(director):0.00})");
            System.Action onB = () => trace.Append(" bounce");
            GameEvents.PlayerLanded += onLand;
            GameEvents.WallBounced += onB;
            for (var i = 0; i < 2 && director.Flow.Current.id == TutorialStepId.WallBounce; i++)
            {
                trace.Append($" [demo {director.Flow.Current.demoDrag} from {director.Life.GetComponent<Collider2D>().bounds.center.x:0.00}]");
                AssertHandOnCat(director, $"lần {i + 1}");
                yield return bot.FollowDemoHand();
                yield return WaitUntil(() => director.Flow.Current.id != TutorialStepId.WallBounce || director.Life.GetComponent<PlayerGroundSensor>().IsGrounded
                                             && director.Life.GetComponent<Rigidbody2D>().velocity.sqrMagnitude < 0.02f, "Mèo chưa đáp.");
                if (director.Flow.Current.id == TutorialStepId.WallBounce) yield return WaitStanding(director);
            }
            GameEvents.PlayerLanded -= onLand;
            GameEvents.WallBounced -= onB;
            Assert.AreEqual(TutorialStepId.Dive, director.Flow.Current.id, "đứng sát tường: tối đa 2 cú theo bàn tay (bước ra + nảy)." + trace);
            Assert.AreEqual(resets, director.RespawnCount, "không đặt lại." + trace);
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator WallBounce_LandOnGoalWithoutBouncing_StaysThere_ShowsOneLine_RetryFromTheGoalWorks()
        {
            TutorialDirector director = null;
            yield return EnterWallBounceOnZ3(-2.3f, d => director = d);
            var bot = new TutorialBot(director);
            var resets = director.RespawnCount;
            var bounces = 0;
            System.Action onBounce = () => bounces++;
            GameEvents.WallBounced += onBounce;
            try
            {
                yield return bot.LaunchWithoutBounce(TutorialChunkLibrary.Z4);
                yield return WaitStanding(director);
                Assert.AreEqual(0, bounces, "cú thử này không được chạm tường");
                Assert.AreEqual(TutorialChunkLibrary.Z4.S, FeetY(director), 0.3f, "mèo đứng trên bục đích Z4");
                Assert.AreEqual(resets, director.RespawnCount, "đáp lên bục đích khi chưa nảy tường: KHÔNG đặt lại.");
                Assert.AreEqual(TutorialStepId.WallBounce, director.Flow.Current.id);
                Assert.AreEqual(TutorialSteps.WallBounceFirstKey, director.Overlay.HintLineKey, "hiện 1 dòng nhắc chạm tường trước.");
                Assert.IsTrue(director.Overlay.PanelVisible);
                Assert.IsTrue(director.Overlay.Gesture.IsDrag, "bàn tay demo tính lại từ bục đích.");
                AssertHandOnCat(director, "trên Z4");

                yield return RealSeconds(2f);
                Assert.AreEqual(resets, director.RespawnCount, "đứng trên bục đích một lúc cũng không bị đặt lại.");
                Assert.AreEqual(TutorialChunkLibrary.Z4.S, FeetY(director), 0.3f);

                yield return bot.FollowDemoHand();
                yield return WaitUntil(() => director.Flow.Current.id != TutorialStepId.WallBounce,
                    () => $"thử lại từ bục đích theo bàn tay mà không qua (nảy {bounces}).");
                Assert.AreEqual(TutorialStepId.Dive, director.Flow.Current.id);
                Assert.AreEqual(resets, director.RespawnCount);
                Assert.IsNull(director.Overlay.HintLineKey, "qua bước thì dòng nhắc tắt.");
            }
            finally
            {
                GameEvents.WallBounced -= onBounce;
            }
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator WallBounce_FallBelowTheStartLedge_StillResets()
        {
            TutorialDirector director = null;
            yield return EnterWallBounceOnZ3(-2.3f, d => director = d);
            var before = director.RespawnCount;
            var z2 = TutorialZone.Find(TutorialChunkLibrary.ZoneLaunch);
            var rb = director.Life.GetComponent<Rigidbody2D>();
            var drop = z2.RespawnPoint + Vector3.up * 0.6f;
            rb.velocity = Vector2.zero;
            rb.position = drop;
            director.Life.transform.position = drop;
            Physics2D.SyncTransforms();
            yield return WaitUntil(() => director.RespawnCount > before && !director.Respawning, "rơi xuống Z2 (thấp hơn Z3) mà không đặt lại.");
            Assert.AreEqual(TutorialStepId.WallBounce, director.Flow.Current.id);
            var start = TutorialZone.Find(TutorialChunkLibrary.ZoneCharges);
            Assert.Less(Vector2.Distance(director.Life.transform.position, start.RespawnPoint), 0.6f, "về đầu bước (Z3).");
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator AfterAReset_DragOnTheVeryFirstFrame_Launches()
        {
            TutorialDirector director = null;
            yield return EnterWallBounceOnZ3(-2.3f, d => director = d);
            var source = new ScriptedPointerSource();
            director.Launcher.PointerSource = source;
            var life = director.Life;
            var respawned = false;
            System.Action onRespawn = () => respawned = true;
            var launches = 0;
            System.Action<bool> onLaunch = _ => launches++;
            life.Respawned += onRespawn;
            GameEvents.PlayerLaunched += onLaunch;
            try
            {
                var before = director.RespawnCount;
                var rb = life.GetComponent<Rigidbody2D>();
                var drop = TutorialZone.Find(TutorialChunkLibrary.ZoneLaunch).RespawnPoint + Vector3.up * 0.6f;
                rb.velocity = Vector2.zero;
                rb.position = drop;
                life.transform.position = drop;
                Physics2D.SyncTransforms();
                yield return WaitUntil(() => respawned, "không đặt lại.");
                Assert.AreEqual(before + 1, director.RespawnCount);
                yield return null;
                Assert.IsTrue(director.Launcher.InputEnabled, "khung hình đầu sau khi đặt lại: nhận thao tác ngay (không chờ rèm mở xong).");
                Assert.IsFalse(director.Respawning);
                yield return QuickDragRelease(source, 0.45f);
                Assert.AreEqual(1, launches, "cú kéo đầu tiên ngay sau khi đặt lại phải phóng mèo.");
            }
            finally
            {
                life.Respawned -= onRespawn;
                GameEvents.PlayerLaunched -= onLaunch;
            }
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator DemoHand_StartsOnTheCat_InEveryStepWithAHand()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            yield return RealSeconds(0.3f);
            Assert.IsTrue(director.Overlay.Gesture.IsDrag);
            AssertHandOnCat(director, "Launch");

            director.Flow.Begin((int)TutorialStepId.Charges, TutorialSteps.StepCount - 1);
            director.Life.RespawnAt(TutorialZone.Find(TutorialChunkLibrary.ZoneLaunch).RespawnPoint + Vector3.right * 1.5f, 0f);
            yield return WaitStanding(director);
            yield return WaitUntil(() => !director.ChargesHopPending, "Charges: tính cú mẫu không xong.");
            Assert.IsTrue(director.Overlay.Gesture.IsDrag);
            AssertHandOnCat(director, "Charges");

            yield return PlaceOnWallStep(director, -1.4f, TutorialChunkLibrary.ZoneCharges);
            Assert.IsTrue(director.Overlay.Gesture.IsDrag);
            AssertHandOnCat(director, "WallBounce");

            director.Flow.Begin((int)TutorialStepId.Dive, TutorialSteps.StepCount - 1);
            director.Life.RespawnAt(TutorialZone.Find(TutorialChunkLibrary.ZoneWall).RespawnPoint, 0f);
            yield return WaitStanding(director);
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, GameContext.Balance.maxDragDistance)));
            yield return WaitUntil(() => director.DivePromptActive, "không hiện gợi ý chạm để dậm.");
            yield return null;
            Assert.IsTrue(director.Overlay.Gesture.IsTap);
            AssertHandOnCat(director, "Dive (đang bay)", 0.06f);

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }


        [UnityTest]
        public IEnumerator Strip_DragAndTapStartingOnIt_StillLaunchAndDive()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            var overlay = director.Overlay;
            var source = new ScriptedPointerSource();
            director.Launcher.PointerSource = source;
            var launches = 0;
            var dives = 0;
            System.Action<bool> onLaunch = _ => launches++;
            System.Action onDive = () => dives++;
            GameEvents.PlayerLaunched += onLaunch;
            GameEvents.DiveStarted += onDive;
            try
            {
                Assert.IsTrue(overlay.PanelVisible, "Bước Launch có dải chữ.");
                var onStrip = StripCenterScreen(overlay);
                AssertNothingCatchesTouch(onStrip, "dải chữ (Launch)");
                var ppu = Screen.height / (2f * Camera.main.orthographicSize);
                var pull = Mathf.Min(1.5f * GameContext.Balance.minDragDistance * ppu, onStrip.y - 1f);
                Assert.Greater(pull / ppu, GameContext.Balance.minDragDistance, "khe dưới dải chữ đủ để kéo.");
                source.Press(onStrip);
                source.MoveTo(onStrip + Vector2.down * pull);
                yield return RealSeconds(0.3f);
                Assert.IsTrue(director.Launcher.IsAiming, "Kéo bắt đầu trên dải chữ phải ngắm được.");
                source.Release();
                yield return null;
                yield return null;
                Assert.AreEqual(1, launches, "Kéo bắt đầu trên dải chữ phải phóng mèo.");

                director.Flow.Begin((int)TutorialStepId.Dive, TutorialSteps.StepCount - 1);
                director.Life.RespawnAt(TutorialZone.Find(TutorialChunkLibrary.ZoneWall).RespawnPoint, 0f);
                yield return WaitStanding(director);
                Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, GameContext.Balance.maxDragDistance)));
                yield return WaitUntil(() => director.DivePromptActive, "không hiện gợi ý chạm để dậm.");
                yield return null;
                Assert.IsTrue(overlay.PanelVisible, "Lúc chờ dậm vẫn có dải chữ.");
                onStrip = StripCenterScreen(overlay);
                AssertNothingCatchesTouch(onStrip, "dải chữ (Dive)");
                Assert.AreEqual(0, dives);
                source.Press(onStrip);
                yield return null;
                source.Release();
                yield return WaitUntil(() => dives > 0, "Chạm bắt đầu trên dải chữ phải dậm.");
            }
            finally
            {
                GameEvents.PlayerLaunched -= onLaunch;
                GameEvents.DiveStarted -= onDive;
            }
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        private static Vector2 StripCenterScreen(Poinpy.UI.TutorialOverlay overlay) => ScreenRect(overlay.Panel).center;

        private static void AssertNothingCatchesTouch(Vector2 screen, string what)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            Assert.IsNotNull(es, "Thiếu EventSystem.");
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = screen }, hits);
            var names = new List<string>();
            foreach (var hit in hits) names.Add(hit.gameObject.name);
            Assert.IsEmpty(names, $"{what}: có UI nhận chạm ở {screen}: {string.Join(", ", names)}");
        }

        private static Rect ScreenRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            var min = Vector2.Min(Vector2.Min(c[0], c[1]), Vector2.Min(c[2], c[3]));
            var max = Vector2.Max(Vector2.Max(c[0], c[1]), Vector2.Max(c[2], c[3]));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Rect MaxStripScreen(Poinpy.UI.TutorialOverlay overlay)
        {
            var strip = ScreenRect(overlay.Panel);
            strip.yMax = Mathf.Max(strip.yMax, overlay.StripTopPixels);
            return strip;
        }

        private static bool AssertStripClearOfHandAndHud(TutorialDirector director, string what)
        {
            var overlay = director.Overlay;
            var gesture = overlay.Gesture;
            var strip = MaxStripScreen(overlay);
            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            foreach (var n in new[] { "SafeArea/EnergyBar", "SafeArea/BuffRow", "SafeArea/EnergyEmptyHint" })
            {
                var t = (RectTransform)hud.transform.Find(n);
                Assert.IsNotNull(t, $"Thiếu {n}.");
                Assert.IsFalse(Overlaps(strip, ScreenRect(t)), $"{what}: dải chữ chồng {n} ({strip} vs {ScreenRect(t)})");
            }
            Assert.IsFalse(Overlaps(strip, ScreenRect((RectTransform)overlay.SkipButton.transform)), $"{what}: dải chữ chồng nút Bỏ qua");
            if (!overlay.PanelVisible || !gesture.IsShown) return false;

            var finger = ScreenRect(gesture.FingerRect);
            var parts = new List<(string name, Rect rect)> { ("ngón tay", finger) };
            if (gesture.IsDrag)
            {
                var half = Vector2.one * gesture.HalfExtentPixels(false);
                parts.Add(("đầu kéo", new Rect(gesture.ScreenFrom - half, half * 2f)));
                parts.Add(("cuối kéo", new Rect(gesture.ScreenTo - half, half * 2f)));
                parts.Add(("đường kéo", ScreenRect(gesture.TrailRect)));
                if (gesture.EndMarkerVisible) parts.Add(("vòng cuối", ScreenRect(gesture.EndMarkerRect)));
            }
            else
            {
                var half = Vector2.one * gesture.HalfExtentPixels(true);
                parts.Add(("vòng chạm lúc to nhất", new Rect(gesture.FingerScreen - half, half * 2f)));
                if (gesture.OutlineVisible) parts.Add(("viền vòng chạm", ScreenRect(gesture.OutlineRect)));
            }
            foreach (var (name, rect) in parts)
                Assert.IsFalse(Overlaps(strip, rect), $"{what}: dải chữ che {name} (dải {strip}, {name} {rect})");
            return true;
        }

        private static IEnumerator CheckStripBothLanguages(TutorialDirector director, string what, List<string> seen)
        {
            foreach (var lang in new[] { "vi", "en" })
            {
                Localization.SetLanguage(lang);
                director.Overlay.RebuildPanelLayout();
                yield return null;
                yield return null;
                if (AssertStripClearOfHandAndHud(director, $"{what}/{lang} @{Screen.width}x{Screen.height}")) seen.Add($"{what}/{lang}");
            }
            Localization.SetLanguage("vi");
        }

        public static readonly Vector2Int[] StripResolutions =
        {
            new Vector2Int(1080, 1920), new Vector2Int(1080, 2400), new Vector2Int(450, 800),
        };

        [UnityTest]
        public IEnumerator Strip_NeverCoversTheHand_EnergyBuffsOrSkip_EveryHandStep_BothLanguages([ValueSource(nameof(StripResolutions))] Vector2Int res)
        {
            yield return SetScreen(res.x, res.y);
            TutorialDirector.AspectOverride = null;
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            var seen = new List<string>();
            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            Assert.IsFalse(hud.PauseVisible, "Tutorial không có nút Tạm dừng.");
            Assert.IsTrue(director.Overlay.SkipVisible, "Có nút Bỏ qua.");

            yield return RealSeconds(0.3f);
            Assert.IsTrue(director.Overlay.Gesture.IsDrag);
            yield return CheckStripBothLanguages(director, "Launch", seen);

            director.Flow.Begin((int)TutorialStepId.Charges, TutorialSteps.StepCount - 1);
            director.Life.RespawnAt(TutorialZone.Find(TutorialChunkLibrary.ZoneLaunch).RespawnPoint + Vector3.right * 1.5f, 0f);
            yield return WaitStanding(director);
            yield return WaitUntil(() => !director.ChargesHopPending, "Charges: tính cú mẫu không xong.");
            Assert.IsTrue(director.Overlay.Gesture.IsDrag);
            yield return CheckStripBothLanguages(director, "Charges", seen);

            yield return PlaceOnWallStep(director, -1.4f, TutorialChunkLibrary.ZoneCharges);
            Assert.IsTrue(director.Overlay.Gesture.IsDrag);
            yield return CheckStripBothLanguages(director, "WallBounce", seen);

            director.Flow.Begin((int)TutorialStepId.Dive, TutorialSteps.StepCount - 1);
            director.Life.RespawnAt(TutorialZone.Find(TutorialChunkLibrary.ZoneWall).RespawnPoint, 0f);
            yield return WaitStanding(director);
            yield return WaitUntil(() => director.DiveLaunchPromptActive && director.Overlay.Gesture.IsDrag, "Dive: đứng trên bục không có bàn tay.");
            Assert.AreEqual(TutorialDirector.DiveLaunchFirstKey, director.Overlay.BodyKey, "Dòng \"Phóng lên trước đã!\" nằm trong dải chữ.");
            yield return CheckStripBothLanguages(director, "Dive (phóng lên trước)", seen);
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, GameContext.Balance.maxDragDistance)));
            yield return WaitUntil(() => director.DivePromptActive, "không hiện gợi ý chạm để dậm.");
            yield return null;
            Assert.IsTrue(director.Overlay.Gesture.IsTap);
            yield return CheckStripBothLanguages(director, "Dive (chạm dậm)", seen);

            director.Flow.Begin((int)TutorialStepId.Charges, TutorialSteps.StepCount - 1);
            director.Life.RespawnAt(TutorialZone.Find(TutorialChunkLibrary.ZoneLaunch).RespawnPoint + Vector3.right * 1.5f, 0f);
            yield return WaitStanding(director);
            yield return WaitUntil(() => !director.ChargesHopPending, "Charges: tính cú mẫu không xong.");
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, GameContext.Balance.maxDragDistance)));
            yield return WaitUntil(() => director.AirFreezeActive, "Gần đỉnh: game phải đứng hình chờ kéo.");
            yield return WaitUntil(() => director.Overlay.Gesture.IsDrag && director.Overlay.PanelVisible, "Đứng hình: không có bàn tay kéo.");
            Assert.AreEqual(TutorialDirector.AirFreezeKey, director.Overlay.HintLineKey, "Dòng \"Kéo thêm lần nữa!\" nằm trong dải chữ.");
            yield return CheckStripBothLanguages(director, "Charges (kéo thêm)", seen);

            Assert.AreEqual(12, seen.Count, "Phải kiểm đủ 6 trạng thái có bàn tay × 2 ngôn ngữ: " + string.Join(", ", seen));
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        public static readonly Vector2Int[] HandResolutions =
        {
            new Vector2Int(450, 800), new Vector2Int(1080, 1920), new Vector2Int(720, 1280), new Vector2Int(1920, 1080),
        };

        private static uint savedWidth;
        private static uint savedHeight;

        private static void RestoreScreen()
        {
#if UNITY_EDITOR
            if (savedWidth == 0) return;
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(savedWidth, savedHeight, "restore");
#endif
        }

        private static IEnumerator SetScreen(int width, int height)
        {
#if UNITY_EDITOR
            if (savedWidth == 0) UnityEditor.PlayModeWindow.GetRenderingResolution(out savedWidth, out savedHeight);
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, $"{width}x{height}");
#endif
            var end = Time.realtimeSinceStartup + 5f;
            while ((Screen.width != width || Screen.height != height) && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(width, Screen.width, "Không đặt được độ phân giải test (rộng).");
            Assert.AreEqual(height, Screen.height, "Không đặt được độ phân giải test (cao).");
            yield return WaitForFrames(3);
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = ab.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        private static IEnumerator DragAlongTheHand(TutorialDirector director, ITestFinger source, string what, System.Func<Vector2> expectedDrag)
        {
            var gesture = director.Overlay.Gesture;
            yield return WaitUntil(() => gesture.IsDrag, $"{what}: không có bàn tay kéo.");
            yield return RealSeconds(0.1f);
            var start = gesture.ScreenFrom;
            var end = gesture.ScreenTo;
            var size = new Vector2(Screen.width, Screen.height);
            var tag = $"{what} @{Screen.width}x{Screen.height}";

            Assert.IsTrue(start.x >= 0f && start.y >= 0f && start.x <= size.x && start.y <= size.y, $"{tag}: điểm đầu {start} ngoài màn hình.");
            Assert.IsTrue(end.x >= 0f && end.y >= 0f && end.x <= size.x && end.y <= size.y, $"{tag}: điểm cuối {end} ngoài màn hình.");
            Assert.AreEqual((end - start).magnitude, gesture.TrailLengthPixels, 1.5f, $"{tag}: đường kẻ bàn tay phải dài đúng đoạn đầu→cuối.");
            Assert.Less(DistanceToSegment(gesture.FingerScreen, start, end), 1.5f, $"{tag}: vòng ngón tay phải nằm trên đoạn đầu→cuối.");
            var ppu = Screen.height / (2f * Camera.main.orthographicSize);
            var drag = (start - end) / ppu;
            var want = expectedDrag();
            Assert.AreEqual(want.magnitude, drag.magnitude, 0.02f * want.magnitude + 0.01f,
                $"{tag}: độ dài kéo theo bàn tay {drag.magnitude:0.000} ≠ cú kéo cần {want.magnitude:0.000} (đơn vị thế giới).");
            Assert.Greater(Vector2.Dot(drag.normalized, want.normalized), 0.9995f, $"{tag}: hướng kéo theo bàn tay {drag} lệch cú kéo cần {want}.");
            Assert.Less(Vector2.Distance(start / size, CatViewport(director)), 0.04f, $"{tag}: điểm đầu bàn tay không nằm trên mèo.");

            source.Press(start);
            source.MoveTo(Vector2.Lerp(start, end, 0.5f));
            yield return RealSeconds(0.3f);
            source.MoveTo(end);
            yield return null;
            yield return null;
            source.Release();
            yield return null;
        }

        [UnityTest]
        public IEnumerator DemoHand_FollowedOnScreenPixels_PassesLaunchChargesFreezeAndWallBounce_FirstTry(
            [ValueSource(nameof(HandResolutions))] Vector2Int res)
        {
            yield return SetScreen(res.x, res.y);
            TutorialDirector.AspectOverride = null;
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var source = new ScriptedPointerSource();
            director.Launcher.PointerSource = source;
            yield return FollowHandThroughFirstSteps(director, source, $"{res.x}x{res.y}");
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        private static IEnumerator FollowHandThroughFirstSteps(TutorialDirector director, ITestFinger source, string tag)
        {
            var launches = 0;
            System.Action<bool> onLaunch = _ => launches++;
            GameEvents.PlayerLaunched += onLaunch;
            try
            {
                yield return RealSeconds(1.2f);
                director.Confirm();
                yield return WaitUntil(() => director.Flow.Current != null && director.Flow.Current.id == TutorialStepId.Launch, $"{tag}: không sang được bước Launch.");
                yield return WaitStanding(director);

                yield return DragAlongTheHand(director, source, "Launch", () => director.Flow.Current.demoDrag);
                yield return WaitUntil(() => director.Flow.Current != null && director.Flow.Current.id == TutorialStepId.Charges,
                    $"{tag}: kéo theo bàn tay mà không qua bước Phóng ngay lần đầu.");
                Assert.AreEqual(1, launches, $"{tag}: bước Phóng phải qua ngay cú đầu.");

                yield return WaitStanding(director);
                yield return DragAlongTheHand(director, source, "Charges-1", () => director.Flow.Current.demoDrag);
                yield return WaitUntil(() => director.AirFreezeActive, $"{tag}: cú đầu theo bàn tay không lên tới đỉnh để đứng hình.");
                yield return DragAlongTheHand(director, source, "Charges-freeze", () => director.AirFreezeDrag);
                yield return WaitUntil(() => director.Flow.Current != null && director.Flow.Current.id == TutorialStepId.WallBounce,
                    $"{tag}: kéo theo bàn tay lúc đứng hình mà không tới Z3 ngay lần đầu.");
                Assert.AreEqual(3, launches, $"{tag}: bước Charges phải đúng 2 cú kéo.");
                Assert.AreEqual(1, director.AirFreeze.FreezeCount, $"{tag}: chỉ đứng hình 1 lần.");

                yield return WaitStanding(director);
                yield return DragAlongTheHand(director, source, "WallBounce", () => director.Flow.Current.demoDrag);
                yield return WaitUntil(() => director.Flow.Current != null && director.Flow.Current.id == TutorialStepId.Dive,
                    $"{tag}: kéo theo bàn tay mà không nảy tường lên Z4 ngay lần đầu.");
                Assert.AreEqual(4, launches, $"{tag}: bước Nảy tường phải qua ngay cú đầu.");
                Assert.AreEqual(0, director.RespawnCount, $"{tag}: bị hồi sinh/đặt lại.");
                Assert.AreEqual(0, director.Safety.ResetCount, $"{tag}: bị đặt lại.");
            }
            finally
            {
                GameEvents.PlayerLaunched -= onLaunch;
            }
        }

        public static readonly int[] DevicePixelRatios = { 1, 2, 3 };
        private static readonly Vector2 DprCss = new Vector2(360f, 640f);

        [UnityTest]
        public IEnumerator DemoHand_FollowedInCssPixels_ThroughWebGLPointer_PassesFirstTry_AtEveryDpr(
            [ValueSource(nameof(DevicePixelRatios))] int dpr)
        {
            yield return SetScreen((int)DprCss.x * dpr, (int)DprCss.y * dpr);
            TutorialDirector.AspectOverride = null;
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var feed = new QueuedWebPointerFeed();
            director.Launcher.PointerSource = new WebGLPointerSource(feed);
            yield return FollowHandThroughFirstSteps(director, new CssFinger(feed, DprCss), $"DPR {dpr} ({Screen.width}x{Screen.height})");
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator DivePrompt_TapRing_IsBigVisibleAndOnTheCat_AtEveryResolution([ValueSource(nameof(HandResolutions))] Vector2Int res)
        {
            yield return SetScreen(res.x, res.y);
            TutorialDirector.AspectOverride = null;
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            director.Flow.Begin((int)TutorialStepId.Dive, TutorialSteps.StepCount - 1);
            director.Life.RespawnAt(TutorialZone.Find(TutorialChunkLibrary.ZoneWall).RespawnPoint, 0f);
            yield return WaitStanding(director);
            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, GameContext.Balance.maxDragDistance)));
            yield return WaitUntil(() => director.DivePromptActive, "không hiện gợi ý chạm để dậm.");
            yield return RealSeconds(0.2f);

            var gesture = director.Overlay.Gesture;
            var tag = $"{res.x}x{res.y}";
            var size = new Vector2(Screen.width, Screen.height);
            Assert.IsTrue(gesture.IsTap, $"{tag}: gợi ý dậm phải là vòng chạm.");
            Assert.IsTrue(gesture.FingerVisible, $"{tag}: vòng chạm không hiển thị.");
            var at = gesture.FingerScreen;
            Assert.IsTrue(at.x > 0f && at.y > 0f && at.x < size.x && at.y < size.y, $"{tag}: vòng chạm {at} ngoài màn hình.");
            Assert.Less(Vector2.Distance(at / size, CatViewport(director)), 0.04f, $"{tag}: vòng chạm không nằm trên mèo.");
            Assert.GreaterOrEqual(gesture.FingerDiameterPixels, 0.2f * Mathf.Min(size.x, size.y), $"{tag}: vòng chạm quá nhỏ ({gesture.FingerDiameterPixels:0}px).");
            Assert.IsTrue(gesture.OutlineVisible, $"{tag}: thiếu viền tối cho vòng chạm.");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        private static IEnumerator TapScreen(ScriptedPointerSource source)
        {
            source.Press(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f));
            yield return null;
            source.Release();
            yield return null;
        }

        private IEnumerator EnterDiveStep(System.Action<TutorialDirector, ScriptedPointerSource> got, float? bodyX = null)
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var source = new ScriptedPointerSource();
            director.Launcher.PointerSource = source;
            director.Flow.Begin((int)TutorialStepId.Dive, TutorialSteps.StepCount - 1);
            var start = TutorialZone.Find(TutorialChunkLibrary.ZoneWall).RespawnPoint;
            if (bodyX.HasValue)
            {
                var offset = director.Life.GetComponent<Collider2D>().bounds.center.x - director.Life.transform.position.x;
                start.x = bodyX.Value - offset;
            }
            director.Life.RespawnAt(start, 0f);
            yield return WaitStanding(director);
            yield return WaitUntil(() => director.DiveLaunchPromptActive, "Đứng trên Z4: không có bàn tay nhắc phóng lên.");
            got(director, source);
        }

        private static IEnumerator WaitForDiveRing(TutorialDirector director, string tag)
        {
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            yield return WaitUntil(() => !sensor.IsGrounded, $"{tag}: không bay lên.");
            yield return WaitUntil(() => director.DivePromptActive || sensor.IsGrounded, $"{tag}: không thấy vòng chạm cũng không đáp.");
        }

        private static float DiveGoodX(TutorialDirector director) => (director.DiveCourse.StepX0 + director.DiveCourse.StepX1) * 0.5f;

        [UnityTest]
        public IEnumerator Dive_FollowTheDemoShot_WithHandError_TapWhenTheRingShows_PassesTheStep([Values(0, 1, 2, 3, 4)] int corner)
        {
            var errors = new[] { (0f, 0f), (8f, 0.15f), (8f, -0.15f), (-8f, 0.15f), (-8f, -0.15f) };
            var (deg, len) = errors[corner];
            var tag = $"lệch tay {deg}°/{len:P0}";
            TutorialDirector director = null;
            ScriptedPointerSource source = null;
            var balance = GameContext.Balance;
            yield return EnterDiveStep((d, s) => { director = d; source = s; });
            var goodX = DiveGoodX(director);
            var offset = director.Life.GetComponent<Collider2D>().bounds.center.x - director.Life.transform.position.x;
            var start = TutorialZone.Find(TutorialChunkLibrary.ZoneWall).RespawnPoint;
            director.Life.RespawnAt(new Vector3(goodX - offset, start.y, start.z), 0f);
            yield return WaitStanding(director);
            yield return WaitUntil(() => director.DiveLaunchPromptActive, "Đứng trên Z4: không có bàn tay nhắc phóng lên.");

            Assert.AreEqual(DiveLaunchKind.Shot, director.DiveLaunchKind, $"đứng ở x={goodX:0.00}: bàn tay phải chỉ cú bay lên Z5.");
            var demo = director.DiveLaunchDrag;
            AssertHandOnCat(director, "Dive (trên Z4)");
            Assert.IsTrue(director.Launcher.TryLaunch(HandError(demo, deg, len)));
            yield return WaitForDiveRing(director, tag);
            Assert.IsTrue(director.DivePromptActive, $"{tag}: chưa thấy vòng chạm thì mèo đã đáp.");
            Assert.IsTrue(director.DiveGoalActive, $"{tag}: vòng chạm phải hiện lúc mèo ở phía trên Z5.");
            Assert.LessOrEqual(Time.timeScale, balance.tutorialDiveGoalSlowMoScale + 0.001f, $"{tag}: phía trên bục phải chậm hơn.");
            yield return TapScreen(source);
            yield return WaitUntil(() => director.Flow.Current == null || director.Flow.Current.id != TutorialStepId.Dive,
                () => $"{tag}: dậm lúc vòng chạm hiện mà không qua bước (chân y={FeetY(director):0.00}).");
            Assert.AreEqual(TutorialStepId.Fruit, director.Flow.Current.id, tag);
            Assert.AreEqual(0, director.RespawnCount, $"{tag}: bị đặt lại.");
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Dive_FollowTheHandFromTheRespawn_RingAboveTheGoalLasts08RealSeconds_ThenOnTheGoalTheHandPullsStraightDown()
        {
            TutorialDirector director = null;
            ScriptedPointerSource source = null;
            var balance = GameContext.Balance;
            yield return EnterDiveStep((d, s) => { director = d; source = s; });
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            var gesture = director.Overlay.Gesture;

            for (var launch = 1; ; launch++)
            {
                Assert.LessOrEqual(launch, 3, "theo đúng bàn tay: tối đa 2 cú trước khi tới phía trên Z5.");
                var kind = director.DiveLaunchKind;
                yield return DragAlongTheHand(director, source, $"Dive cú {launch} ({kind})", () => director.DiveLaunchDrag);
                yield return WaitForDiveRing(director, $"cú {launch}");
                if (director.DivePromptActive) break;
                Assert.AreEqual(DiveLaunchKind.Step, kind, $"cú {launch}: cú bay theo bàn tay không có lúc hiện vòng chạm.");
                yield return WaitStanding(director);
                yield return WaitUntil(() => director.DiveLaunchPromptActive, "không có bàn tay sau cú bước.");
            }

            Assert.IsTrue(director.DiveGoalActive, "vòng chạm chỉ hiện khi mèo ở phía trên Z5.");
            var ringStart = Time.unscaledTime;
            var slowest = 1f;
            var shown = true;
            while (director.DiveGoalActive && !sensor.IsGrounded)
            {
                shown &= gesture.IsTap && gesture.FingerVisible;
                slowest = Mathf.Min(slowest, Time.timeScale);
                yield return null;
            }
            var ringSeconds = Time.unscaledTime - ringStart;
            Assert.IsTrue(shown, "vòng chạm phải hiện suốt lúc ở phía trên bục.");
            Assert.GreaterOrEqual(ringSeconds, balance.tutorialDiveGoalRingRealSeconds, $"vòng chạm phía trên bục chỉ hiện {ringSeconds:0.00}s thực.");
            Assert.LessOrEqual(slowest, balance.tutorialDiveGoalSlowMoScale + 0.001f, "phía trên bục phải slow-mo mạnh hơn.");

            yield return WaitStanding(director);
            Assert.AreEqual(TutorialChunkLibrary.Z5.S, FeetY(director), 0.3f, "không dậm thì mèo vẫn đáp lên bục đích Z5.");
            Assert.AreEqual(TutorialStepId.Dive, director.Flow.Current.id, "chưa dậm thì chưa qua bước.");
            yield return WaitUntil(() => director.DiveLaunchPromptActive, "đứng trên Z5: không có bàn tay.");
            Assert.AreEqual(DiveLaunchKind.StraightUp, director.DiveLaunchKind);
            Assert.AreEqual(new Vector2(0f, balance.maxDragDistance), director.DiveLaunchDrag, "đứng trên bục đích: kéo thẳng xuống hết cỡ.");
            yield return RealSeconds(0.1f);
            Assert.IsTrue(gesture.IsDrag, "đứng trên bục đích: bàn tay phải kéo, không đứng yên.");
            AssertHandOnCat(director, "trên Z5");
            var pull = gesture.ScreenTo - gesture.ScreenFrom;
            Assert.Less(Mathf.Abs(pull.x), 1.5f, $"bàn tay phải kéo thẳng xuống ({pull}).");
            Assert.Less(pull.y, -0.1f * Screen.height, $"bàn tay phải kéo xuống đủ dài ({pull}).");

            yield return DragAlongTheHand(director, source, "Dive trên Z5", () => director.DiveLaunchDrag);
            yield return WaitForDiveRing(director, "trên Z5");
            Assert.IsTrue(director.DivePromptActive && director.DiveGoalActive, "phóng thẳng từ Z5: vòng chạm hiện phía trên bục.");
            yield return TapScreen(source);
            yield return WaitUntil(() => director.Flow.Current == null || director.Flow.Current.id != TutorialStepId.Dive,
                () => $"dậm từ cú kéo thẳng trên Z5 mà không qua bước (chân y={FeetY(director):0.00}).");
            Assert.AreEqual(TutorialStepId.Fruit, director.Flow.Current.id);
            Assert.AreEqual(0, director.RespawnCount);
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Dive_AlreadyStandingOnTheGoal_HandPullsStraightDown_LaunchThenTapPasses()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var source = new ScriptedPointerSource();
            director.Launcher.PointerSource = source;
            director.Flow.Begin((int)TutorialStepId.Dive, TutorialSteps.StepCount - 1);
            director.Life.RespawnAt(TutorialZone.Find(TutorialChunkLibrary.ZoneDive).RespawnPoint, 0f);
            yield return WaitStanding(director);
            yield return WaitUntil(() => director.DiveLaunchPromptActive, "đứng trên Z5: không có bàn tay.");
            Assert.AreEqual(TutorialStepId.Dive, director.Flow.Current.id, "đứng sẵn trên bục đích mà chưa dậm: chưa qua bước.");
            Assert.AreEqual(DiveLaunchKind.StraightUp, director.DiveLaunchKind);
            Assert.AreEqual(0f, director.DiveLaunchDrag.x, 1e-5f);
            Assert.AreEqual(GameContext.Balance.maxDragDistance, director.DiveLaunchDrag.y, 1e-5f);
            yield return RealSeconds(0.1f);
            var gesture = director.Overlay.Gesture;
            Assert.IsTrue(gesture.IsDrag, "bàn tay phải chỉ cú kéo, không đứng yên trên mèo.");
            Assert.Greater((gesture.ScreenTo - gesture.ScreenFrom).magnitude, 0.1f * Screen.height, "cú kéo mẫu quá ngắn – nhìn như bàn tay đứng yên.");
            AssertHandOnCat(director, "đứng sẵn trên Z5");

            Assert.IsTrue(director.Launcher.TryLaunch(director.DiveLaunchDrag));
            yield return WaitForDiveRing(director, "trên Z5");
            Assert.IsTrue(director.DivePromptActive && director.DiveGoalActive, "phóng thẳng từ Z5: vòng chạm hiện phía trên bục.");
            yield return TapScreen(source);
            yield return WaitUntil(() => director.Flow.Current == null || director.Flow.Current.id != TutorialStepId.Dive,
                () => $"dậm mà không qua bước (chân y={FeetY(director):0.00}).");
            Assert.AreEqual(TutorialStepId.Fruit, director.Flow.Current.id);
            Assert.AreEqual(0, director.RespawnCount);
            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }
    }
}
