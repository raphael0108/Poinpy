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
    /// Smoke test đường đi thật: Boot → Hub → (RunLauncher) → Game. Fail nếu có bất kỳ LogType.Error/Exception/Assert.
    /// Bắt lỗi thứ tự khởi tạo (Awake/Start) mà EditMode test không thấy.
    /// </summary>
    public partial class RunSmokeTests
    {
        private const float RunSeconds = 3f;
        private const float PortraitAspect = 1080f / 1920f;

        private readonly List<string> errors = new List<string>();
        private string realSavePath;
        private byte[] realSaveSnapshot;

        /// <summary>
        /// Test KHÔNG sao lưu/khôi phục save thật nữa (cách cũ để lọt coin test vào save thật): SaveSystem tự dùng thư mục
        /// test (<see cref="SavePaths"/>). Ở đây chỉ chụp save thật để cuối fixture kiểm tra không byte nào đổi.
        /// </summary>
        [OneTimeSetUp]
        public void SnapshotRealSave()
        {
            realSavePath = Path.Combine(SavePaths.RealDirectory, SaveStore.FileName);
            realSaveSnapshot = File.Exists(realSavePath) ? File.ReadAllBytes(realSavePath) : null;
        }

        [OneTimeTearDown]
        public void RealSaveUntouched() => AssertRealSaveUntouched();

        private void AssertRealSaveUntouched()
        {
            var exists = File.Exists(realSavePath);
            Assert.AreEqual(realSaveSnapshot != null, exists, $"Test đã tạo/xoá save thật {realSavePath}.");
            if (!exists) return;
            // Không so mtime: editor (thoát Play Mode, mất focus…) có thể ghi lại đúng nội dung cũ; ý định là dữ liệu không đổi.
            CollectionAssert.AreEqual(realSaveSnapshot, File.ReadAllBytes(realSavePath), $"Nội dung save thật bị đổi: {realSavePath}.");
        }

        private Poinpy.Core.MockAdMode savedAdMode;

        [SetUp]
        public void SetUp()
        {
            // MockAdService.Mode nằm trong EditorPrefs (menu Poinpy/Debug/Ad Mode): test tay để CloseEarly/NotReady sẽ làm hỏng test → ghim AlwaysSucceed, trả lại sau test.
            savedAdMode = Poinpy.Core.MockAdService.Mode;
            Poinpy.Core.MockAdService.Mode = Poinpy.Core.MockAdMode.AlwaysSucceed;
            errors.Clear();
            DeathProbe.Start();
            FtueRouter.TestOverride = SceneId.Hub; // save test mới có ftueCompleted = false → Boot sẽ vào Tutorial
            LogAssert.ignoreFailingMessages = true; // tự gom lỗi bên dưới để báo gộp, đủ nội dung
            Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            // Hook "Play From Boot" của editor ghi scene đang mở (InitTestScene) làm scene quay lại → Bootstrap sẽ bỏ qua Hub.
            UnityEditor.SessionState.EraseString(Bootstrap.EditorReturnSceneKey);
#endif
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            DeathProbe.Stop();
            Poinpy.Core.MockAdService.Mode = savedAdMode;
            FtueRouter.TestOverride = null;
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            RunLauncher.Clear();
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}\n{stackTrace}");
        }

        private void AssertNoErrors() =>
            Assert.IsEmpty(errors, "Log lỗi trong lúc chạy:\n" + string.Join("\n---\n", errors));

        // Giới hạn chờ KHÔNG dựa riêng thời gian thật (máy/batch chậm → chập chờn): fail chỉ khi vượt CẢ số frame lẫn
        // thời gian tối thiểu. Máy chậm (ít fps) → số frame quyết định; máy nhanh → thời gian tối thiểu đủ cho fade/quảng cáo.
        private const int MaxWaitFrames = 1800;
        private const float MinWaitSeconds = 5f;

        /// <summary>Scene Game đã dựng ải đầu (do <see cref="EnterGameReady"/> gán).</summary>
        private RunDirector Director;

        private static IEnumerator WaitForScene(string name)
        {
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == name,
                $"chưa vào scene {name} (đang ở {SceneManager.GetActiveScene().name}).");
            // Scene active trước khi op.completed của SceneLoader chạy (Hub nhiều UI hơn): chờ hết "đang load", kẻo Load tiếp theo bị từ chối.
            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader vẫn báo đang load.");
            yield return null; // để Start của scene chạy xong
        }
        /// <summary>Boot → Hub → Game đúng như nút Play ở Hub (RunLauncher.Begin rồi SceneLoader.Load).</summary>
        private static IEnumerator EnterGameFromHub()
        {
            // Hook "Play From Boot" của editor đã chạy Boot trước khi test bắt đầu (Bootstrap sống qua DontDestroyOnLoad,
            // nạp lại Boot chỉ tạo bản trùng tự huỷ). Chưa có Bootstrap (chạy ngoài editor) thì tự đi từ Boot.
            if (Bootstrap.Instance == null)
                SceneManager.LoadScene(SceneId.Boot.ToString());
            else
                Assert.IsTrue(SceneLoader.Load(SceneId.Hub), "SceneLoader.Load(Hub) trả về false.");
            yield return WaitForScene(SceneId.Hub.ToString());

            RunLauncher.Begin(Bootstrap.Balance);
            Assert.IsTrue(SceneLoader.Load(SceneId.Game), "SceneLoader.Load(Game) trả về false.");
            yield return WaitForScene(SceneId.Game.ToString());
        }

        /// <summary>Hết lượt quảng cáo: không đếm ngầm – quá thời gian đếm ngược mà popup vẫn đứng yên, vòng/số ẩn, chưa sang Game Over.</summary>
        private static IEnumerator AssertPopupWaitsForPlayer(GameFlowController flow, Poinpy.UI.RevivePanel revive)
        {
            var ring = revive.transform.Find("Card/CountdownRoot");
            Assert.IsNotNull(ring);
            Assert.IsFalse(ring.gameObject.activeSelf, "Hết lượt quảng cáo: không hiện vòng/số đếm.");
            var wait = Bootstrap.Balance.reviveCountdownSeconds + 2f;
            var end = Time.unscaledTime + wait;
            while (Time.unscaledTime < end) yield return null;
            Assert.AreEqual(GameFlowState.Reviving, flow.State, "Hết lượt quảng cáo: popup phải chờ người chơi bấm, không tự sang Game Over.");
            Assert.IsTrue(revive.gameObject.activeSelf);
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, string what) =>
            WaitUntil(condition, () => what);

        private static IEnumerator WaitUntil(System.Func<bool> condition, System.Func<string> what)
        {
            var frames = 0;
            var t = 0f;
            while (!condition())
            {
                frames++;
                t += Time.unscaledDeltaTime;
                Assert.IsFalse(frames >= MaxWaitFrames && t >= MinWaitSeconds, $"Quá {frames} frame / {t:0.0}s: {what()}");
                yield return null;
            }
        }

        /// <summary>Chờ đúng <paramref name="frames"/> frame (thay WaitForSeconds thời gian thật).</summary>
        private static IEnumerator WaitFrames(int frames)
        {
            for (var i = 0; i < frames; i++) yield return null;
        }

        /// <summary>Vào Game từ Hub, rút ngắn quảng cáo giả (1.5s thời gian thật → 0.05s) và chờ ải đầu dựng xong.</summary>
        private IEnumerator EnterGameReady()
        {
            yield return EnterGameFromHub();
            Director = Object.FindObjectOfType<RunDirector>();
            Assert.IsNotNull(Director, "Scene Game không có RunDirector.");
            // Cửa sổ test batch nằm ngang (640x480) làm giới hạn đẩy camera ở ải Boss không giữ nổi khoảng cách đáy boss ↔ đầu player
            // (thân boss chạm mèo). Game là dọc → ép khung 9:16 (1080x1920) như máy thật, trước khi ải đầu dựng xong.
            Object.FindObjectOfType<GameCameraRig>()?.SetAspectOverride(PortraitAspect);
            var ad = Object.FindObjectOfType<MockAdService>();
            if (ad != null)
                typeof(MockAdService).GetField("watchSeconds", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.SetValue(ad, 0.05f);
            var director = Director;
            yield return WaitUntil(() => director.Stage != null && !director.Transitioning, "ải đầu chưa sẵn sàng.");
        }
        /// <summary>Sau Portal ải 1–3 game dừng ở màn chọn buff: chờ panel hiện rồi chạm thẻ <paramref name="index"/>.</summary>
        private static IEnumerator PickBuff(int index = 0)
        {
            var panel = Object.FindObjectOfType<Poinpy.UI.BuffChoicePanel>(true);
            Assert.IsNotNull(panel, "Scene Game không có BuffChoicePanel – chạy Poinpy/Build/Game UI.");
            yield return WaitUntil(() => panel.gameObject.activeSelf, "màn chọn buff không hiện sau Portal.");
            // Buff được rút ngẫu nhiên theo seed run: tránh ExtraLife (tự hồi sinh) kẻo test chết-ở-ải-sau chập chờn.
            for (var i = 0; i < panel.Shown.Count && panel.Shown[index].effect == BuffEffect.ExtraLife; i++) index = (index + 1) % panel.Shown.Count;
            panel.Pick(index);
        }

        [UnityTest]
        public IEnumerator BootHubGame_RunsThreeSeconds_NoErrors()
        {
            yield return EnterGameFromHub();

            var director = Object.FindObjectOfType<RunDirector>();
            Assert.IsNotNull(director, "Scene Game không có RunDirector.");

            var t = 0f;
            while (t < RunSeconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsNotNull(director.Stage, "Ải đầu chưa được dựng.");
            Assert.IsFalse(director.Transitioning, "Ải đầu vẫn đang chuyển cảnh sau 3 giây.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator StageGoalBanner_ShowsAfterFadeIn_DoesNotBlockInput_FadesOut_AndCanBeTurnedOff()
        {
            yield return EnterGameReady();
            var director = Director;
            var banner = Object.FindObjectOfType<Poinpy.UI.StageGoalBanner>(true);
            Assert.IsNotNull(banner, "Scene Game không có StageGoalBanner – chạy Poinpy/Build/Game UI.");

            Assert.IsTrue(banner.IsShowing, "Banner phải hiện ngay sau fade vào.");
            Assert.AreEqual(StageGoal.KeyFor(director.Run.CurrentStageType), banner.CurrentKey);
            var group = banner.GetComponent<CanvasGroup>();
            Assert.IsFalse(group.blocksRaycasts, "Banner không được chặn input.");
            Assert.IsFalse(group.interactable);
            Assert.IsTrue(Object.FindObjectOfType<PlayerLauncher>().InputEnabled, "Input mở khi banner đang hiện.");

            // Không đè HUD (chỉ có nghĩa trên canvas dọc – cửa sổ test có thể là ngang).
            if (Screen.height > Screen.width * 1.6f)
            {
                var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
                var bannerRect = ScreenRect((RectTransform)banner.transform);
                foreach (var name in new[] { "TopRow", "StagePlate", "StageLabel", "ComboPlate", "LaunchBox" })
                {
                    var rt = hud.transform.Find("SafeArea/" + name) as RectTransform;
                    if (rt == null || !rt.gameObject.activeInHierarchy) continue;
                    Assert.IsFalse(bannerRect.Overlaps(ScreenRect(rt)), $"Banner đè HUD ({name}).");
                }
            }

            yield return WaitUntil(() => !banner.IsShowing, "banner không tự mờ đi.");

            // Tắt trong Cài đặt → ải sau không hiện banner.
            SaveSystem.Instance.SetShowStageGoal(false);
            GameEvents.RaisePortalReached();
            yield return PickBuff();
            yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == 1, "chưa sang ải 2.");
            yield return WaitFrames(5);
            Assert.IsFalse(banner.IsShowing, "Tắt 'Hiện mục tiêu ải' thì không hiện banner.");
            AssertNoErrors();
        }

        /// <summary>Tạm dừng → Cài đặt (không có "Xem lại hướng dẫn") → đổi ngôn ngữ cập nhật HUD ngay → Back đóng Cài đặt trước → Tiếp tục.</summary>
        [UnityTest]
        public IEnumerator Pause_Settings_LanguageChangeUpdatesHud_BackClosesSettingsFirst_ResumeRestoresTime()
        {
            yield return EnterGameReady();
            var flow = Object.FindObjectOfType<GameFlowController>();
            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            var pause = Object.FindObjectOfType<Poinpy.UI.PausePanel>(true);
            var settings = Object.FindObjectOfType<Poinpy.UI.SettingsPopup>(true);
            Assert.IsNotNull(settings, "Scene Game thiếu SettingsPopup – chạy Poinpy/Build/Game UI.");
            Assert.IsNull(settings.ReplayButton, "Q4: 'Xem lại hướng dẫn' phải ẩn trong trận.");
            var stageLabel = hud.transform.Find("SafeArea/StageLabel").GetComponent<TMPro.TMP_Text>();

            var original = Localization.Language;
            try
            {
                Localization.SetLanguage(SaveSettings.LanguageVi);
                yield return null;
                var viLabel = stageLabel.text;
                Assert.IsNotEmpty(viLabel);

                hud.transform.Find("SafeArea/TopRow/PauseButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Assert.AreEqual(GameFlowState.Paused, flow.State);
                Assert.AreEqual(0f, Time.timeScale);
                Assert.IsFalse(settings.gameObject.activeSelf);

                pause.transform.Find("Card/SettingsButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Assert.IsTrue(settings.gameObject.activeSelf, "Nút Cài đặt phải mở popup.");
                Assert.IsTrue(pause.IsSettingsOpen);
                SettingsLayoutAssert.Check(settings.GetComponent<Poinpy.UI.ScrollablePopupFitter>(), "Tạm dừng, lần mở đầu");
                Assert.Greater(settings.transform.GetSiblingIndex(), pause.transform.GetSiblingIndex(), "Cài đặt phải vẽ trên bảng Tạm dừng.");
                Assert.AreEqual(0f, Time.timeScale, "Mở Cài đặt không được chạy lại game.");

                settings.SelectLanguage(SaveSettings.LanguageEn);
                yield return null;
                Assert.AreNotEqual(viLabel, stageLabel.text, "Đổi ngôn ngữ trong trận phải cập nhật nhãn ải ngay.");

                Assert.IsTrue(pause.CloseSettings(), "Back lần 1 đóng Cài đặt.");
                yield return null;
                Assert.IsFalse(settings.gameObject.activeSelf);
                Assert.AreEqual(GameFlowState.Paused, flow.State, "Đóng Cài đặt chưa được thoát Tạm dừng.");
                Assert.IsTrue(pause.gameObject.activeSelf);
                Assert.IsFalse(pause.CloseSettings(), "Back lần 2: không còn Cài đặt → Tiếp tục.");

                pause.transform.Find("Card/ResumeButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Assert.AreEqual(GameFlowState.Playing, flow.State);
                Assert.AreEqual(1f, Time.timeScale);
            }
            finally
            {
                Localization.SetLanguage(original);
            }
            AssertNoErrors();
        }

        private static Rect ScreenRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners); // canvas Overlay: world = pixel
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        [UnityTest]
        public IEnumerator ForcedPortals_FourTimes_ReachRunComplete_NoErrors()
        {
            yield return EnterGameReady();
            var director = Director;

            var stages = director.Run.StageCount;
            for (var i = 1; i <= stages; i++)
            {
                GameEvents.RaisePortalReached();
                if (i < stages)
                {
                    yield return PickBuff();
                    var expected = i;
                    yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == expected,
                        $"chưa sang ải {expected}.");
                    yield return null;
                }
                else
                {
                    yield return WaitUntil(() => director.Run.Finished, "run chưa kết thúc sau Portal cuối.");
                }
            }

            Assert.IsTrue(director.Run.Won, "Qua Portal ải cuối mà run không ở trạng thái thắng." + DeathProbe.Report());
            yield return null;
            yield return null;
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator BuffChoice_ThreeDistinctSoloBuffs_FreezesGame_PickAppliesAndShowsOnHud()
        {
            yield return EnterGameReady();
            var director = Director;
            var panel = Object.FindObjectOfType<Poinpy.UI.BuffChoicePanel>(true);
            Assert.IsNotNull(panel);
            Assert.IsFalse(panel.gameObject.activeSelf, "Panel chọn buff hiện khi chưa qua ải.");

            GameEvents.RaisePortalReached();
            yield return WaitUntil(() => panel.gameObject.activeSelf, "màn chọn buff không hiện sau Portal.");
            Assert.AreEqual(0f, Time.timeScale, "Game phải đứng yên khi chọn buff.");
            Assert.AreEqual(3, panel.Shown.Count);
            Assert.AreEqual(panel.transform.parent.childCount - 1, panel.transform.GetSiblingIndex(), "Panel buff phải vẽ trên cùng, che HUD (đồng hồ, nhãn ải).");
            Assert.GreaterOrEqual(panel.GetComponent<UnityEngine.UI.Image>().color.a, 0.95f, "Nền panel buff phải gần đặc để HUD không lộ ra.");
            CollectionAssert.AllItemsAreUnique(panel.Shown);
            foreach (var buff in panel.Shown)
                Assert.AreNotEqual(BuffEffect.RopeRange, buff.effect, "Solo không được rút RopeRange.");
            Assert.IsTrue(director.Transitioning, "Trong lúc chọn buff director phải khoá (không Pause/chết).");

            var chosen = panel.Shown[1].effect;
            panel.Pick(1);
            yield return WaitUntil(() => !director.Transitioning && director.Run.StageIndex == 1, "chưa sang ải 2 sau khi chọn buff.");
            Assert.AreEqual(1, director.Run.Buffs.Count(chosen));
            Assert.AreEqual(1, director.Run.Buffs.TotalPicked);
            Assert.AreEqual(1f, Time.timeScale);

            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            var row = hud.transform.Find("SafeArea/BuffRow");
            Assert.IsNotNull(row, "HUD thiếu BuffRow.");
            var chips = 0;
            foreach (Transform child in row) if (child.gameObject.activeSelf) chips++;
            Assert.AreEqual(1, chips, "HUD phải hiện đúng 1 icon buff.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator ExtraLife_AutoRevivesAtCheckpoint_NoPanel_SecondDeathOpensPanel()
        {
            yield return EnterGameReady();
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();
            var flow = Object.FindObjectOfType<GameFlowController>();
            director.Run.Buffs.Add(BuffEffect.ExtraLife);

            Assert.IsTrue(life.Die(DeathCause.Hazard));
            yield return WaitUntil(() => !life.IsDead, "mạng dự phòng không tự hồi sinh.");
            Assert.AreEqual(GameFlowState.Playing, flow.State, "Mạng dự phòng không được mở bảng hồi sinh.");
            Assert.IsTrue(life.IsInvulnerable, "Hồi sinh bằng mạng dự phòng phải bất tử vài giây.");
            Assert.AreEqual(0, director.Run.Buffs.ExtraLivesRemaining);

            life.SetInvulnerable(0f);
            Assert.IsTrue(life.Die(DeathCause.Hazard));
            yield return null;
            Assert.AreEqual(GameFlowState.Reviving, flow.State, "Hết mạng dự phòng thì lần chết sau phải mở bảng hồi sinh.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator BuffApplier_AppliesBalanceMagnitudes_AndMagnetPullsCoinIn()
        {
            yield return EnterGameReady();
            var director = Director;
            var launcher = Object.FindObjectOfType<PlayerLauncher>();
            var balance = Bootstrap.Balance;
            var buffs = new RunBuffs(BuffRules.FromBalance(balance));
            buffs.Add(BuffEffect.LaunchHeight);
            buffs.Add(BuffEffect.LaunchHeight);
            buffs.Add(BuffEffect.FruitMagnet);
            buffs.Add(BuffEffect.ExtraLaunch);

            new RunBuffApplier(launcher, balance).Apply(buffs);
            Assert.AreEqual(2f * balance.roguelikeLaunchHeightBonus, launcher.MaxLaunchHeightBonus, 1e-4f);
            Assert.AreEqual(balance.maxLaunches + balance.roguelikeExtraLaunches, launcher.Charges.Max);
            var magnet = launcher.GetComponent<FruitMagnet>();
            Assert.IsNotNull(magnet);
            Assert.AreEqual(balance.roguelikeFruitMagnetRadius, magnet.Radius, 1e-4f);

            // Fruit Coin trong trường hút (nhưng ngoài tầm chạm) phải bay tới và được nhặt.
            var collected = false;
            System.Action<Vector3> onCoin = _ => collected = true;
            GameEvents.CoinCollected += onCoin;
            var coin = new GameObject("TestCoin");
            var col = coin.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.2f;
            coin.AddComponent<CoinPickup>();
            var center = (Vector3)launcher.GetComponent<Collider2D>().bounds.center;
            coin.transform.position = center + Vector3.right * (balance.roguelikeFruitMagnetRadius - 0.3f);
            yield return WaitUntil(() => collected, "nam châm không hút Fruit Coin vào để nhặt.");
            GameEvents.CoinCollected -= onCoin;
            AssertNoErrors();
        }

        /// <summary>Cấp + mặc skin trong save test (SaveSystem đang trỏ thư mục test) trước khi vào Game.</summary>
        private static void EquipForTest(string skinId)
        {
            var save = SaveSystem.Instance;
            Assert.IsNotNull(save, "Boot chưa tạo SaveSystem.");
            Assert.IsTrue(save.Transact(d =>
            {
                Poinpy.Meta.SkinInventory.Grant(d, skinId);
                d.equippedSkin = skinId;
                return true;
            }));
        }

        [TearDown]
        public void RestoreDefaultSkin()
        {
            var save = SaveSystem.Instance;
            if (save != null && Bootstrap.Balance != null && save.Data.equippedSkin != Bootstrap.Balance.defaultSkinId)
                save.Transact(d => { d.equippedSkin = Bootstrap.Balance.defaultSkinId; return true; });
        }

        [UnityTest]
        public IEnumerator Skin_GoldenKing_OverridesController_AndAddsLaunches()
        {
            if (Bootstrap.Instance == null) SceneManager.LoadScene(SceneId.Boot.ToString());
            yield return WaitUntil(() => Bootstrap.Instance != null && SaveSystem.Instance != null, "Boot chưa xong.");
            EquipForTest("Golden_King");
            yield return EnterGameReady();

            var balance = Bootstrap.Balance;
            var launcher = Object.FindObjectOfType<PlayerLauncher>();
            var skin = GameContext.SkinCatalog.Find("Golden_King");
            Assert.AreEqual("Golden_King", Director.Run.Skin.SkinId);
            Assert.AreSame(skin.overrideController, launcher.GetComponentInChildren<Animator>().runtimeAnimatorController);
            StringAssert.Contains("Golden_King", launcher.GetComponentInChildren<SpriteRenderer>().sprite.name, "sprite đang hiển thị phải của skin đang mặc.");
            Assert.AreEqual(balance.maxLaunches + 1, launcher.Charges.Max, "Golden_King: +1 lượt phóng (3).");
            Assert.AreEqual(0.10f, Director.Run.Skin.CoinBonus, 1e-5f);

            var buffs = new RunBuffs(BuffRules.FromBalance(balance));
            buffs.Add(BuffEffect.ExtraLaunch);
            buffs.Add(BuffEffect.ExtraLaunch);
            new RunBuffApplier(launcher, balance, Director.Run.Skin).Apply(buffs);
            Assert.AreEqual(balance.maxLaunches + 1 + buffs.ExtraLaunches, launcher.Charges.Max, "skin + buff +lượt cộng dồn.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Skin_GalaxyCat_StraightUpApexIs735()
        {
            if (Bootstrap.Instance == null) SceneManager.LoadScene(SceneId.Boot.ToString());
            yield return WaitUntil(() => Bootstrap.Instance != null && SaveSystem.Instance != null, "Boot chưa xong.");
            EquipForTest("Galaxy_Cat");
            yield return EnterGameReady();

            var balance = Bootstrap.Balance;
            var launcher = Object.FindObjectOfType<PlayerLauncher>();
            Assert.AreEqual(0.05f, launcher.SkinLaunchHeightBonus, 1e-5f);
            Assert.AreEqual(balance.maxLaunches, launcher.Charges.Max, "Epic không có +lượt.");

            var method = typeof(PlayerLauncher).GetMethod("LaunchVelocity", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var v = (Vector2)method.Invoke(launcher, new object[] { Vector2.up * balance.maxDragDistance });
            var g = Mathf.Abs(Physics2D.gravity.y) * launcher.GetComponent<Rigidbody2D>().gravityScale;
            Assert.AreEqual(balance.maxLaunchHeight * 1.05f, v.y * v.y / (2f * g), 0.02f, "đỉnh phóng thẳng đứng của Galaxy_Cat.");
            AssertNoErrors();
        }

        /// <summary>Chữ của con "Count" (TMP_Text; asmdef test không tham chiếu TMPro nên đọc qua reflection).</summary>
        private static string ChipCount(Transform chip)
        {
            var text = chip.Find("Count").GetComponent("TMP_Text");
            return (string)text.GetType().GetProperty("text").GetValue(text);
        }

        private IEnumerator EnterGameWithSkin(string skinId)
        {
            if (Bootstrap.Instance == null) SceneManager.LoadScene(SceneId.Boot.ToString());
            yield return WaitUntil(() => Bootstrap.Instance != null && SaveSystem.Instance != null, "Boot chưa xong.");
            EquipForTest(skinId);
            yield return EnterGameReady();
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator Shield_GoldenKing_BlocksOneHit_BouncesAndBlinks_ThenSecondHitKills()
        {
            yield return EnterGameWithSkin("Golden_King");
            var balance = Bootstrap.Balance;
            var life = Object.FindObjectOfType<PlayerLife>();
            var rb = life.GetComponent<Rigidbody2D>();
            var flow = Object.FindObjectOfType<GameFlowController>();
            var shield = Director.Shield;
            Assert.AreEqual(1, shield.Charges.Remaining, "Golden_King: 1 khiên mỗi ải.");

            var broken = 0;
            System.Action<Vector3> onBroken = _ => broken++;
            GameEvents.ShieldBroken += onBroken;

            // Bẫy thật chồng lên player: khiên chặn, không chết, không mở bảng hồi sinh.
            var hazard = SpawnHazard("Garden", false, life.transform.position + Vector3.up * 0.3f);
            yield return WaitUntil(() => shield.Charges.Remaining == 0, "khiên không chặn bẫy.");
            Assert.AreEqual(1, broken);
            Assert.IsFalse(life.IsDead, "khiên chặn nhưng player vẫn chết.");
            Assert.IsTrue(life.IsInvulnerable, "sau khi khiên vỡ phải bất tử nhấp nháy.");
            Assert.AreEqual(GameFlowState.Playing, flow.State, "khiên chặn thì không được mở bảng hồi sinh.");
            Assert.AreEqual(balance.shieldBreakBounceVelocity, rb.velocity.y, 0.5f, "phải nảy lên khi khiên vỡ.");
            Object.Destroy(hazard);

            // Còn bất tử: đòn tiếp theo không trừ gì thêm.
            Assert.IsFalse(life.Die(DeathCause.Enemy));
            Assert.AreEqual(1, broken);

            // Hết bất tử, hết khiên: chết thật.
            life.SetInvulnerable(0f);
            Assert.IsTrue(life.Die(DeathCause.Enemy));
            GameEvents.ShieldBroken -= onBroken;
            AssertNoErrors();
        }

#endif

        [UnityTest]
        public IEnumerator Shield_BlocksEnemyAndBossProjectile_ButNotFallOrTimeUp()
        {
            yield return EnterGameWithSkin("Golden_King");
            var life = Object.FindObjectOfType<PlayerLife>();
            var shield = Director.Shield;

            Assert.IsFalse(life.Die(DeathCause.Enemy), "quái chạm khi còn khiên: không chết.");
            Assert.AreEqual(0, shield.Charges.Remaining);

            shield.ResetForStage(1);
            life.SetInvulnerable(0f);
            Assert.IsFalse(life.Die(DeathCause.BossProjectile), "skill boss: khiên chặn.");
            Assert.AreEqual(0, shield.Charges.Remaining);

            shield.ResetForStage(1);
            life.SetInvulnerable(0f);
            Assert.IsTrue(life.Die(DeathCause.TimeUp), "hết giờ: khiên không cứu.");
            Assert.AreEqual(1, shield.Charges.Remaining, "chết do hết giờ không được tốn khiên.");

            life.ResetForStage(life.transform.position);
            Assert.IsTrue(life.Die(DeathCause.Fall), "rơi vực: khiên không cứu (shieldBlocksFall = false).");
            Assert.AreEqual(1, shield.Charges.Remaining, "rơi vực không được tốn khiên.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Shield_Order_ShieldThenExtraLifeThenRevivePanel_NoRefillOnRevive()
        {
            yield return EnterGameWithSkin("Golden_King");
            var life = Object.FindObjectOfType<PlayerLife>();
            var flow = Object.FindObjectOfType<GameFlowController>();
            var shield = Director.Shield;
            Director.Run.Buffs.Add(BuffEffect.ExtraLife);

            // 1) khiên
            Assert.IsFalse(life.Die(DeathCause.Hazard));
            Assert.AreEqual(1, Director.Run.Buffs.ExtraLivesRemaining, "khiên dùng trước: mạng dự phòng còn nguyên.");

            // 2) mạng dự phòng
            life.SetInvulnerable(0f);
            Assert.IsTrue(life.Die(DeathCause.Hazard));
            yield return WaitUntil(() => !life.IsDead, "mạng dự phòng không tự hồi sinh.");
            Assert.AreEqual(0, Director.Run.Buffs.ExtraLivesRemaining);
            Assert.AreEqual(GameFlowState.Playing, flow.State);
            Assert.AreEqual(0, shield.Charges.Remaining, "hồi sinh trong cùng ải không hồi khiên.");

            // 3) bảng hồi sinh
            life.SetInvulnerable(0f);
            Assert.IsTrue(life.Die(DeathCause.Hazard));
            yield return null;
            Assert.AreEqual(GameFlowState.Reviving, flow.State);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Shield_RefillsNextStage_AndHudChipFollowsCount()
        {
            yield return EnterGameWithSkin("Golden_King");
            var life = Object.FindObjectOfType<PlayerLife>();
            var shield = Director.Shield;
            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            var chip = hud.transform.Find("SafeArea/BuffRow/ShieldChip");
            Assert.IsNotNull(chip, "HUD thiếu ShieldChip trong BuffRow – chạy Poinpy/Build/Game UI.");
            Assert.AreEqual(0, chip.GetSiblingIndex(), "khiên phải đứng đầu hàng buff.");
            Assert.IsTrue(chip.gameObject.activeSelf, "có khiên thì HUD phải hiện icon.");
            StringAssert.Contains("1", ChipCount(chip));

            Assert.IsFalse(life.Die(DeathCause.Hazard));
            Assert.AreEqual(0, shield.Charges.Remaining);
            Assert.IsFalse(chip.gameObject.activeSelf, "hết khiên (x0) phải ẩn hẳn.");

            GameEvents.RaisePortalReached();
            yield return PickBuff();
            yield return WaitUntil(() => !Director.Transitioning && Director.Run.StageIndex == 1, "chưa sang ải 2.");
            Assert.AreEqual(1, shield.Charges.Remaining, "sang ải mới phải hồi khiên.");
            Assert.IsTrue(chip.gameObject.activeSelf);
            StringAssert.Contains("1", ChipCount(chip));
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Shield_NonLegendarySkin_HasNoShield_AndHudChipHidden()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            Assert.AreEqual(0, Director.Shield.Charges.Max);
            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            var chip = hud.transform.Find("SafeArea/BuffRow/ShieldChip");
            Assert.IsNotNull(chip);
            Assert.IsFalse(chip.gameObject.activeSelf, "không có khiên thì ẩn icon.");
            Assert.IsTrue(life.Die(DeathCause.Hazard), "skin thường: trúng đòn là chết.");
            AssertNoErrors();
        }

        /// <summary>Lỗi coin 9,7 triệu: mọi lần ghi save trong lúc test phải vào thư mục test, save thật không đổi một byte.</summary>
        [UnityTest]
        public IEnumerator Save_DuringTests_WritesOnlyToTestFolder_RealSaveUntouched()
        {
            yield return EnterGameFromHub();
            var save = SaveSystem.Instance;
            Assert.IsNotNull(save, "Boot chưa tạo SaveSystem.");
            Assert.IsFalse(SavePaths.SamePath(Path.GetDirectoryName(save.FilePath), SavePaths.RealDirectory),
                $"SaveSystem khi chạy test đang trỏ vào save thật: {save.FilePath}");
            Assert.IsTrue(SavePaths.SamePath(Path.GetDirectoryName(save.FilePath), SavePaths.TestDirectory),
                $"SaveSystem khi chạy test không ở thư mục test: {save.FilePath}");

            // Thắng run thật (chốt thưởng + Huy hiệu) rồi cộng coin lớn: tất cả chỉ được rơi vào save test.
            var director = Object.FindObjectOfType<RunDirector>();
            yield return WaitUntil(() => director.Stage != null && !director.Transitioning, "ải đầu chưa sẵn sàng.");
            var badgesBefore = save.Data.badges;
            for (var i = 1; i <= director.Run.StageCount; i++)
            {
                GameEvents.RaisePortalReached();
                if (i < director.Run.StageCount) yield return PickBuff();
                var expected = i;
                yield return WaitUntil(() => director.Run.Finished || (!director.Transitioning && director.Run.StageIndex == expected),
                    $"chưa sang ải {expected}.");
                yield return null;
            }
            Assert.IsTrue(director.Run.Won, "Run không thắng sau Portal ải cuối." + DeathProbe.Report());
            // Portal hút player ~0.4s rồi mới chốt thắng run → chờ chốt thưởng.
            yield return WaitUntil(() => save.Data.badges != badgesBefore, "thắng run không chốt Huy hiệu.");
            Assert.AreEqual(badgesBefore + Bootstrap.Balance.badgesPerFullRun, save.Data.badges, "thắng run phải cộng Huy hiệu (vào save test).");
            save.AddCoins(9_700_000);

            var onDisk = JsonUtility.FromJson<SaveData>(File.ReadAllText(save.FilePath));
            Assert.AreEqual(save.Data.coins, onDisk.coins, "coin phải được ghi xuống file save test.");
            AssertRealSaveUntouched();
            AssertNoErrors();
        }

        /// <summary>
        /// Lỗi kẹt cứng: player nằm yên tựa hai mặt dốc đứng (pháp tuyến y < ngưỡng đáp) với 0 lượt.
        /// Phải được nhận là đáp (nằm yên) hoặc được cấp lượt cứu hộ, rồi phóng thoát ra khỏi khe.
        /// </summary>
        [UnityTest]
        public IEnumerator StuckInSteepWedge_ZeroCharges_RecoversAndEscapes()
        {
            yield return EnterGameReady();
            var director = Director;

            var launcher = Object.FindObjectOfType<PlayerLauncher>();
            var sensor = launcher.GetComponent<PlayerGroundSensor>();
            var rb = launcher.GetComponent<Rigidbody2D>();
            var body = launcher.GetComponent<Collider2D>();
            Assert.Less(body.bounds.size.x, 1.8f, "Collider player quá rộng để kẹt trong khe thử.");

            // Khe chữ V hẹp ngoài vùng chơi: đáy phẳng 0.2, miệng rộng 2 ở cao 4 → mặt dốc ≈ 73°, pháp tuyến y ≈ 0.3 < 0.5.
            var layer = 0;
            while (((1 << layer) & sensor.GroundMask.value) == 0) layer++;
            var origin = new Vector2(60f, rb.position.y + 20f);
            var pit = new GameObject("TestSteepWedge") { layer = layer };
            pit.transform.position = origin;
            var poly = pit.AddComponent<PolygonCollider2D>();
            poly.points = new[]
            {
                new Vector2(-3f, 4f), new Vector2(-1f, 4f), new Vector2(-0.1f, 0f), new Vector2(0.1f, 0f),
                new Vector2(1f, 4f), new Vector2(3f, 4f), new Vector2(3f, -1f), new Vector2(-3f, -1f),
            };

            rb.position = origin + new Vector2(0f, 6f);
            rb.velocity = Vector2.zero;
            while (launcher.Charges.TryConsume()) { }
            Assert.AreEqual(0, launcher.Charges.Remaining);

            yield return WaitUntil(() => launcher.Charges.Remaining > 0, "kẹt trong khe mà không được hồi/cấp lượt phóng.");
            var restY = rb.position.y;
            Assert.Less(restY, origin.y + 4f, "Player không nằm trong khe.");

            Assert.IsTrue(launcher.TryLaunch(new Vector2(0f, 3f)), "Có lượt nhưng không phóng được.");
            yield return WaitUntil(() => rb.position.y > restY + 1.5f, "phóng xong vẫn không thoát khỏi khe.");
            Assert.Greater(rb.position.y, restY + 1.5f, "Phóng xong vẫn không thoát khỏi khe.");

            Object.Destroy(pit);
            AssertNoErrors();
        }

#if UNITY_EDITOR
        private static GameObject SpawnHazard(string biome, bool moving, Vector3 position)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Gameplay/{(moving ? "MovingHazard" : "Hazard")}_{biome}.prefab");
            Assert.IsNotNull(prefab, "Thiếu prefab bẫy – chạy Poinpy/Build/Gameplay Prefabs.");
            var go = Object.Instantiate(prefab, position, Quaternion.identity);
            return go;
        }

        [UnityTest]
        public IEnumerator Hazard_KillsPlayer_WithHazardCause_ButNotWhileInvulnerable()
        {
            yield return EnterGameReady();
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();
            Assert.IsNotNull(life);

            // Bất tử: bẫy chồng lên player không giết.
            life.SetInvulnerable(0.6f);
            var hazard = SpawnHazard("Garden", false, life.transform.position + Vector3.up * 0.3f);
            for (var i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Assert.IsFalse(life.IsDead, "Bẫy giết player đang bất tử.");

            // Hết bất tử mà còn đứng trong bẫy → chết do Hazard.
            yield return WaitUntil(() => life.IsDead, "player không chết sau khi hết bất tử trong bẫy.");
            Assert.AreEqual(DeathCause.Hazard, life.LastCause);
            Object.Destroy(hazard);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator MovingHazard_MovesBetweenEnds_AndKillsOnTouch()
        {
            yield return EnterGameReady();
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();

            var far = life.transform.position + new Vector3(0f, 6f, 0f);
            var go = SpawnHazard("Ice", true, far);
            go.GetComponent<MovingHazard>().Configure(new Vector2(2f, 0f), 0f);
            float min = float.MaxValue, max = float.MinValue;
            for (var i = 0; i < 200; i++)
            {
                yield return new WaitForFixedUpdate();
                min = Mathf.Min(min, go.transform.position.x);
                max = Mathf.Max(max, go.transform.position.x);
            }
            Assert.Greater(max - min, 3f, "Chướng ngại di động không đi hết quãng.");
            Assert.Less(max - min, 4.1f);
            Assert.IsFalse(life.IsDead);

            go.transform.position = life.transform.position; // đặt sát người chơi: chạm = chết
            go.GetComponent<MovingHazard>().Configure(Vector2.zero, 0f);
            yield return WaitUntil(() => life.IsDead, "chướng ngại di động không giết player.");
            Assert.AreEqual(DeathCause.Hazard, life.LastCause);
            Object.Destroy(go);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator FallLine_UsesCameraBottomPlusMargin_AndCameraOnlyRises()
        {
            yield return EnterGameReady();
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();
            var cam = Camera.main;
            var margin = Bootstrap.Balance.cameraFallMargin;
            yield return WaitFrames(12);

            // Đưa player lên cao, đứng yên (tắt vật lý) để camera đi lên theo.
            var rb = life.GetComponent<Rigidbody2D>();
            rb.simulated = false;
            life.transform.position = new Vector3(life.transform.position.x, 30f, 0f);
            yield return WaitUntil(() => Mathf.Abs(cam.transform.position.y - 30f) < 0.3f, "camera không đi lên theo player.");
            // Chờ camera dừng hẳn (damping chạy theo thời gian thật; có giới hạn fps thì 10 frame dài hơn trước nhiều) rồi mới đo mép dưới.
            var lastY = float.NaN;
            var still = 0;
            yield return WaitUntil(() =>
            {
                var y = cam.transform.position.y;
                still = Mathf.Abs(y - lastY) < 0.001f ? still + 1 : 0;
                lastY = y;
                return still >= 5;
            }, "camera không dừng lại sau khi lên theo player.");
            var bottom = cam.transform.position.y - cam.orthographicSize;

            // Rơi xuống tầng dưới còn trong khung + lề: sống, và camera không đi xuống.
            life.transform.position = new Vector3(life.transform.position.x, bottom - margin + 0.5f, 0f);
            for (var i = 0; i < 10; i++) yield return null;
            Assert.IsFalse(life.IsDead, "Chết khi mới thấp hơn mép camera nhưng còn trong lề.");
            Assert.Greater(cam.transform.position.y, 29.5f, "Camera đi xuống theo player.");

            life.transform.position = new Vector3(life.transform.position.x, bottom - margin - 0.5f, 0f);
            yield return WaitUntil(() => life.IsDead, "Quá lề dưới camera mà không chết.");
            Assert.AreEqual(DeathCause.Fall, life.LastCause);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator SpeedRush_TimeUp_AdReviveExtendsInPlace_SecondTimeUpHasNoAd()
        {
            yield return EnterGameReady();
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();
            var clock = Object.FindObjectOfType<SpeedRushClock>();
            var flow = Object.FindObjectOfType<GameFlowController>();
            var revive = Object.FindObjectOfType<Poinpy.UI.RevivePanel>(true);
            Assert.IsTrue(clock.Active, "Ải 1 (Speed Rush) phải có đồng hồ.");
            var reviveButton = (UnityEngine.UI.Button)typeof(Poinpy.UI.RevivePanel)
                .GetField("reviveButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(revive);

            clock.DebugSetRemaining(0.3f);
            yield return WaitUntil(() => life.IsDead, "hết giờ mà player không chết.");
            Assert.AreEqual(DeathCause.TimeUp, life.LastCause);
            Assert.AreEqual(GameFlowState.Reviving, flow.State);
            Assert.IsTrue(reviveButton.gameObject.activeSelf, "Lần hết giờ đầu phải có nút quảng cáo.");
            var deathPos = life.transform.position;

            reviveButton.onClick.Invoke();
            yield return WaitUntil(() => !life.IsDead, "hồi sinh bằng quảng cáo không chạy.");
            Assert.AreEqual(15f, clock.Remaining, 1f, "Quảng cáo phải cho +15s.");
            Assert.Less(Vector3.Distance(deathPos, life.transform.position), 1f, "Hồi sinh sau hết giờ phải tại chỗ.");

            clock.DebugSetRemaining(0.3f);
            yield return WaitUntil(() => life.IsDead, "hết giờ lần 2 mà player không chết.");
            Assert.AreEqual(DeathCause.TimeUp, life.LastCause);
            Assert.IsFalse(reviveButton.gameObject.activeSelf, "Quảng cáo chỉ 1 lần cho cả run (#18/#23) – lần 2 không có nút.");
            yield return AssertPopupWaitsForPlayer(flow, revive);
            AssertNoErrors();
        }

        /// <summary>Đồng hồ ≤ 10s – chữ số đỏ, đập phóng to mỗi giây rồi thu về, khung nhấp nháy rõ, SFX tích tắc (khẩn cấp ≤ 3s riêng).</summary>
        [UnityTest]
        public IEnumerator SpeedRush_LastSeconds_RedDigitsPulseFrameBlinksAndTicks()
        {
            yield return EnterGameReady();
            var clock = Object.FindObjectOfType<SpeedRushClock>();
            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            var audio = Poinpy.Core.AudioManager.Instance;
            Assert.IsNotNull(audio, "Cần AudioManager (Bootstrap).");
            var text = hud.transform.Find("SafeArea/TimerPlate/TimerText").GetComponent<TMPro.TMP_Text>();
            var fill = hud.transform.Find("SafeArea/TimerPlate/WarnFill").GetComponent<UnityEngine.UI.Image>();
            var border = hud.transform.Find("SafeArea/TimerPlate").GetComponent<UnityEngine.UI.Outline>();
            Assert.IsNotNull(border, "Khung đồng hồ thiếu viền cảnh báo – chạy Poinpy/Build/Rebuild All UI.");
            var normal = text.color;
            var ticksBefore = audio.DebugSfxPlays(SfxId.TimerTick);
            var urgentBefore = audio.DebugSfxPlays(SfxId.TimerTickUrgent);

            clock.DebugSetRemaining(4.2f);
            var peak = 1f;
            var shrunk = false;
            var fillOn = false;
            var fillOff = false;
            var start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 3.0f)
            {
                yield return null;
                var s = text.rectTransform.localScale.x;
                if (s > peak) peak = s;
                if (peak > 1.2f && s < 1.05f) shrunk = true;
                if (fill.enabled) fillOn = true; else fillOff = true;
            }
            Assert.Greater(text.color.r, 0.8f, "Chữ số phải đỏ.");
            Assert.Less(text.color.g, 0.4f);
            Assert.AreNotEqual(normal, text.color);
            Assert.GreaterOrEqual(peak, 1.25f, "Mỗi giây chữ số phải đập phóng to ~1.3x.");
            Assert.IsTrue(shrunk, "Sau nhịp đập phải thu về cỡ thường.");
            Assert.IsTrue(fillOn && fillOff, "Nền đỏ của khung phải nhấp nháy (cả sáng lẫn tắt).");
            Assert.IsTrue(border.enabled, "Viền đỏ phải bật.");
            Assert.GreaterOrEqual(audio.DebugSfxPlays(SfxId.TimerTick) - ticksBefore, 1, "Phải có tiếng tích tắc mỗi giây trong 10s cuối.");
            Assert.GreaterOrEqual(audio.DebugSfxPlays(SfxId.TimerTickUrgent) - urgentBefore, 1, "≤ 3s dùng tiếng tích tắc khẩn cấp.");

            // Hết cảnh báo (ví dụ +15s sau quảng cáo) → trả về bình thường.
            clock.DebugSetRemaining(40f);
            yield return null;
            yield return null;
            Assert.AreEqual(normal, text.color, "Hết cảnh báo: chữ số về màu thường.");
            Assert.AreEqual(1f, text.rectTransform.localScale.x, 0.001f);
            Assert.IsFalse(fill.enabled);
            AssertNoErrors();
        }

        /// <summary>Nhạc gameplay phát một lần xuyên các ải; Tạm dừng hạ nhạc + dừng SFX gameplay (UI vẫn phát), Tiếp tục khôi phục.</summary>
        [UnityTest]
        public IEnumerator Audio_GameMusicContinuous_PauseDucksMusicAndStopsGameplaySfx()
        {
            yield return EnterGameReady();
            var audio = Poinpy.Core.AudioManager.Instance;
            Assert.IsNotNull(audio);
            Assert.AreEqual(1, Object.FindObjectsOfType<Poinpy.Core.AudioManager>().Length);
            Assert.AreEqual(MusicId.Gameplay, audio.CurrentMusic);
            var startsAtEntry = audio.DebugMusicStarts(MusicId.Gameplay); // bộ đếm cộng dồn qua các test dùng chung Bootstrap
            Assert.GreaterOrEqual(startsAtEntry, 1);

            var flow = Object.FindObjectOfType<GameFlowController>();
            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            hud.transform.Find("SafeArea/TopRow/PauseButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(GameFlowState.Paused, flow.State);
            Assert.IsTrue(audio.IsPaused);
            Assert.AreEqual(FeelConfig.Current.pausedMusicFactor, audio.DebugMusicDuck, 0.02f, "Pause: nhạc hạ xuống.");
            var before = audio.DebugSfxPlays(SfxId.Land);
            Assert.IsFalse(audio.PlaySfx(SfxId.Land), "SFX gameplay không phát khi Tạm dừng.");
            Assert.AreEqual(before, audio.DebugSfxPlays(SfxId.Land));
            Assert.IsTrue(audio.PlaySfx(SfxId.UiClick), "SFX UI vẫn phát khi Tạm dừng.");

            var pause = Object.FindObjectOfType<Poinpy.UI.PausePanel>(true);
            pause.transform.Find("Card/ResumeButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsFalse(audio.IsPaused);
            Assert.AreEqual(1f, audio.DebugMusicDuck, 0.02f, "Tiếp tục: nhạc về mức thường.");

            GameEvents.RaisePortalReached();
            yield return PickBuff();
            yield return WaitUntil(() => !Director.Transitioning && Director.Run.StageIndex == 1, "chưa sang ải 2.");
            Assert.AreEqual(startsAtEntry, audio.DebugMusicStarts(MusicId.Gameplay), "Chuyển ải: nhạc không bị phát lại / đứt.");
            AssertNoErrors();
        }

        /// <summary>Run Băng Tuyết / Dung Nham dựng đúng màu nền, tint tile, quái + boss của biome đó.</summary>
        [UnityTest]
        public IEnumerator IceAndLavaRuns_BuildBiomeColorsEnemiesAndBoss([NUnit.Framework.Values(1, 2)] int biomeIndex)
        {
            if (Bootstrap.Instance == null) SceneManager.LoadScene(SceneId.Boot.ToString());
            else Assert.IsTrue(SceneLoader.Load(SceneId.Hub));
            yield return WaitForScene(SceneId.Hub.ToString());
            RunLauncher.Begin(Bootstrap.Balance, biomeIndex: biomeIndex);
            Assert.IsTrue(SceneLoader.Load(SceneId.Game));
            yield return WaitForScene(SceneId.Game.ToString());

            var director = Object.FindObjectOfType<RunDirector>();
            yield return WaitUntil(() => director.Stage != null && !director.Transitioning, "ải đầu chưa sẵn sàng.");
            Assert.AreEqual(biomeIndex, director.Run.BiomeIndex);
            Assert.AreEqual(biomeIndex, SaveSystem.Instance.Data.lastBiomeIndex, "lastBiomeIndex phải được ghi ngay khi bắt đầu run.");
            var biome = director.Biome;
            Assert.AreEqual(biome.skyColor, Camera.main.backgroundColor, "màu trời theo biome.");
            var ground = GameObject.Find("Ground");
            Assert.IsNotNull(ground);
            Assert.AreEqual(biome.tiles.tint, ground.GetComponent<UnityEngine.Tilemaps.Tilemap>().color, "tint tile theo biome.");
            Assert.IsTrue(biome.tiles.tint != Color.white || biome.tiles.gradientMap, "biome phải khác Khu Vườn: tint hoặc palette swap.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator AdRevive_UsedInStage1_NotOfferedAgainInStage2OfSameRun()
        {
            yield return EnterGameReady();
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();
            var flow = Object.FindObjectOfType<GameFlowController>();
            var revive = Object.FindObjectOfType<Poinpy.UI.RevivePanel>(true);
            var reviveButton = (UnityEngine.UI.Button)typeof(Poinpy.UI.RevivePanel)
                .GetField("reviveButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(revive);

            Assert.IsTrue(life.Die(DeathCause.Hazard));
            yield return WaitUntil(() => flow.State == GameFlowState.Reviving, "bảng hồi sinh không mở.");
            Assert.IsTrue(reviveButton.gameObject.activeSelf, "Lần chết đầu của run phải có nút quảng cáo.");
            reviveButton.onClick.Invoke();
            yield return WaitUntil(() => !life.IsDead, "hồi sinh bằng quảng cáo không chạy.");

            GameEvents.RaisePortalReached();
            yield return PickBuff();
            yield return WaitUntil(() => director.Stage != null && !director.Transitioning && director.Run.StageIndex == 1, "chưa sang ải 2.");

            Assert.IsTrue(life.Die(DeathCause.Hazard));
            yield return WaitUntil(() => flow.State == GameFlowState.Reviving, () => $"bảng hồi sinh không mở ở ải 2. state={flow.State} dead={life.IsDead} invuln={life.IsInvulnerable} transitioning={director.Transitioning} stage={director.Run.StageIndex} timeScale={Time.timeScale} adUsed={reviveButton.gameObject.activeSelf}");
            Assert.IsFalse(reviveButton.gameObject.activeSelf, "Đã dùng quảng cáo ở ải 1 → ải 2 không còn nút quảng cáo (#23).");
            yield return AssertPopupWaitsForPlayer(flow, revive);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator FlyingEnemy_PatrolsAndWaves_AndTouchKillsPlayer()
        {
            yield return EnterGameReady();
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();

            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Gameplay/Bat.prefab");
            Assert.IsNotNull(prefab, "Thiếu prefab Bat – chạy Poinpy/Build/Gameplay Prefabs.");
            var bat = Object.Instantiate(prefab, life.transform.position + new Vector3(0f, 8f, 0f), Quaternion.identity);
            var flyer = bat.GetComponent<FlyingEnemy>();
            Assert.IsNotNull(flyer);
            yield return null;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (var i = 0; i < 150; i++)
            {
                yield return new WaitForFixedUpdate();
                var p = bat.transform.position;
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            }
            Assert.Greater(maxX - minX, 1f, "Quái bay không bay ngang.");
            Assert.Greater(maxY - minY, 0.3f, "Quái bay không lượn.");
            Assert.IsFalse(life.IsDead);

            // Chạm cạnh (đặt đè lên player) = chết do quái.
            bat.transform.position = life.transform.position + Vector3.up * 0.8f;
            yield return WaitUntil(() => life.IsDead, "quái bay chạm player mà player không chết.");
            Assert.AreEqual(DeathCause.Enemy, life.LastCause);
            Object.Destroy(bat);
            AssertNoErrors();
        }

        // ---------- Boss bất tử (thiết kế lại) ----------

        /// <summary>Dựng boss thật; <paramref name="onlySkill"/> != null → bản sao BossDefinition chỉ có đúng skill đó (test từng skill).</summary>
        private BossController SpawnBoss(PlayerLife life, string bossId, BossSkillKind? onlySkill)
        {
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<BossDefinition>($"Assets/_Project/Data/Bosses/Boss_{bossId}.asset");
            Assert.IsNotNull(def, $"Thiếu Boss_{bossId}.asset – chạy Poinpy/Build/Run Data.");
            Assert.IsNotNull(def.prefab, "BossDefinition chưa có prefab – chạy Gameplay Prefabs rồi Run Data.");
            if (onlySkill.HasValue)
            {
                var clone = Object.Instantiate(def);
                clone.skills = new[] { onlySkill.Value };
                def = clone;
            }
            var go = Object.Instantiate(def.prefab, life.transform.position, Quaternion.identity);
            var boss = go.GetComponent<BossController>();
            boss.Initialize(def, Bootstrap.Balance.GetBoss(bossId), Bootstrap.Balance, life, Camera.main, life.transform.position.y, 150f);
            return boss;
        }

        private IEnumerator StartBossScene(System.Action<RunDirector, PlayerLife, BossController> onReady,
            string bossId = "King_Slime", BossSkillKind? onlySkill = null)
        {
            yield return EnterGameReady();
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();
            // Đóng băng camera: boss neo theo camera, nếu camera đi lên theo player thả trên đầu boss thì boss chạy mất.
            var brain = Camera.main.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null) brain.enabled = false;
            // Khung hình test batch có thể nằm ngang (ortho rất nhỏ): ép về tỉ lệ dọc 9:16 như máy thật.
            Camera.main.orthographicSize = Poinpy.Gameplay.CameraFraming.OrthoSize(
                Bootstrap.Balance.levelWidth, Bootstrap.Balance.cameraWidthMargin, 1080f / 1920f);
            var boss = SpawnBoss(life, bossId, onlySkill);
            yield return null;
            onReady(director, life, boss);
        }

        private IEnumerator SkillSpawnsStrikesThatKill(string bossId, BossSkillKind skill)
        {
            RunDirector director = null; PlayerLife life = null; BossController boss = null;
            yield return StartBossScene((d, l, b) => { director = d; life = l; boss = b; }, bossId, skill);

            float telegraphAt = -1f, attackAt = -1f;
            boss.Brain.PhaseChanged += (phase, kind) =>
            {
                if (phase == BossPhase.Telegraph && telegraphAt < 0f) telegraphAt = Time.time;
                if (phase == BossPhase.Attack && attackAt < 0f) attackAt = Time.time;
            };
            BossStrike strike = null;
            yield return WaitUntil(() => (strike = Object.FindObjectOfType<BossStrike>()) != null, $"skill {skill} không sinh BossStrike.");
            Assert.GreaterOrEqual(attackAt - telegraphAt, Bootstrap.Balance.GetBoss(bossId).telegraphSeconds - 0.1f,
                $"Telegraph của {skill} ngắn hơn telegraphSeconds.");

            // Đặt player vào đúng vật sát thương: phải chết với lý do boss.
            life.transform.position = strike.transform.position;
            Physics2D.SyncTransforms();
            yield return WaitUntil(() => life.IsDead, $"chạm vật sát thương của {skill} mà player không chết.");
            Assert.AreEqual(DeathCause.BossProjectile, life.LastCause);
            AssertNoErrors();
        }

        [UnityTest] public IEnumerator Boss_BatKing_DiveStrike() => SkillSpawnsStrikesThatKill("Bat_King", BossSkillKind.DiveStrike);
        [UnityTest] public IEnumerator Boss_BatKing_ProjectileRain() => SkillSpawnsStrikesThatKill("Bat_King", BossSkillKind.ProjectileRain);
        [UnityTest] public IEnumerator Boss_LavaGolem_MeteorRain() => SkillSpawnsStrikesThatKill("Lava_Golem", BossSkillKind.MeteorRain);
        [UnityTest] public IEnumerator Boss_LavaGolem_FireColumn() => SkillSpawnsStrikesThatKill("Lava_Golem", BossSkillKind.FireColumn);

        [UnityTest]
        public IEnumerator Boss_TelegraphLastsOneSecond_ThenShockwaveKillsWithBossCause()
        {
            RunDirector director = null; PlayerLife life = null; BossController boss = null;
            yield return StartBossScene((d, l, b) => { director = d; life = l; boss = b; });

            float telegraphAt = -1f, attackAt = -1f;
            boss.Brain.PhaseChanged += (phase, skill) =>
            {
                if (phase == BossPhase.Telegraph && telegraphAt < 0f) telegraphAt = Time.time;
                if (phase == BossPhase.Attack && attackAt < 0f) attackAt = Time.time;
            };
            Time.timeScale = 3f;
            yield return WaitUntil(() => life.IsDead, "sóng dậm không giết player đứng yên.");
            Assert.AreEqual(DeathCause.BossProjectile, life.LastCause);
            Assert.Greater(telegraphAt, 0f);
            Assert.GreaterOrEqual(attackAt - telegraphAt, Bootstrap.Balance.GetBoss("King_Slime").telegraphSeconds - 0.1f,
                "Telegraph ngắn hơn telegraphSeconds.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Boss_Geometry_WideBelowHudAndInsideWalls()
        {
            RunDirector director = null; PlayerLife life = null; BossController boss = null;
            yield return StartBossScene((d, l, b) => { director = d; life = l; boss = b; });
            var balance = Bootstrap.Balance;
            var cam = Camera.main;
            life.SetInvulnerable(120f);
            Time.timeScale = 3f;

            Assert.AreEqual(balance.levelWidth * balance.bossWidthRatio, boss.Width, 0.01f, "bề rộng boss = bossWidthRatio × bề ngang màn.");
            var viewHeight = cam.orthographicSize * 2f;
            var minX = float.MaxValue; var maxX = float.MinValue;
            for (var i = 0; i < 240; i++)
            {
                yield return new WaitForFixedUpdate();
                var bounds = boss.GetComponentInChildren<Collider2D>().bounds;
                var top = cam.transform.position.y + cam.orthographicSize;
                Assert.AreEqual(top - viewHeight * balance.bossHudReserveRatio, bounds.max.y, 0.05f, "đỉnh boss phải ngay dưới hàng HUD.");
                // Mép trong tường = ±chunkWidthCells/2; mép boss phải cách ≥ bossWallMargin.
                var wallLimit = balance.chunkWidthCells * 0.5f - balance.bossWallMargin + 0.02f;
                Assert.LessOrEqual(bounds.max.x, cam.transform.position.x + wallLimit, "boss sát/chạm tường phải.");
                Assert.GreaterOrEqual(bounds.min.x, cam.transform.position.x - wallLimit, "boss sát/chạm tường trái.");
                minX = Mathf.Min(minX, boss.transform.position.x); maxX = Mathf.Max(maxX, boss.transform.position.x);
            }
            Assert.Greater(maxX - minX, 0.5f, "boss không đung đưa ngang.");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Boss_TouchingBody_KillsPlayer_AndBossIsImmortal()
        {
            RunDirector director = null; PlayerLife life = null; BossController boss = null;
            yield return StartBossScene((d, l, b) => { director = d; life = l; boss = b; });
            var rb = life.GetComponent<Rigidbody2D>();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate(); // Collider2D.bounds chỉ đúng sau khi physics đồng bộ vị trí/scale mới
            // Boss luôn tự giữ cách đầu player ≥ bossMinPlayerGap (đẩy camera lên) nên bình thường không thể chạm thân:
            // tắt controller để boss đứng yên rồi đặt player đè lên, chỉ kiểm tra va chạm thân = chết + boss bất tử.
            boss.enabled = false;
            Assert.IsFalse(life.IsDead);
            // Chống chập chờn: đặt player ĐÈ đúng tâm thân boss (gốc prefab = tâm thân), đồng bộ physics rồi chờ vài khung vật lý;
            // thử lại tối đa 5 lần x 45 bước (đếm bước vật lý, không phụ thuộc thời gian thật).
            var bodyCollider = boss.GetComponentInChildren<Collider2D>();
            var bossRb = boss.GetComponent<Rigidbody2D>();
            for (var attempt = 0; attempt < 5 && !life.IsDead; attempt++)
            {
                bossRb.position = boss.transform.position;
                var p = boss.transform.position;
                life.transform.position = p;
                rb.position = p;
                rb.velocity = Vector2.zero;
                rb.WakeUp();
                Physics2D.SyncTransforms();
                for (var i = 0; i < 45 && !life.IsDead; i++) yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(life.IsDead,
                $"chạm thân boss mà không chết. playerPos={rb.position} simulated={rb.simulated} invulnerable={life.IsInvulnerable} " +
                $"bossPos={boss.transform.position} bodyBounds={bodyCollider.bounds} trigger={bodyCollider.isTrigger} enabled={bodyCollider.enabled} " +
                $"bossRbSim={bossRb.simulated} bossRbType={bossRb.bodyType} overlap={bodyCollider.OverlapPoint(rb.position)}");
            Assert.AreEqual(DeathCause.Enemy, life.LastCause);
            Assert.IsNotNull(boss, "boss phải còn nguyên sau khi bị dẫm (bất tử).");
            AssertNoErrors();
        }

        /// <summary>
        /// Ải Boss: player leo nhanh hơn camera (Cinemachine damping) tới ngang boss. Camera THẬT (brain bật):
        /// player bay lên liên tục + vài cú vọt lên 8u trong 1 frame; mỗi frame (sau LateUpdate) đáy boss phải cao hơn
        /// đầu player ≥ bossMinPlayerGap.
        /// </summary>
        [UnityTest]
        public IEnumerator Boss_PlayerRisingFasterThanCamera_StaysAtLeastMinGapBelowBoss()
        {
            yield return EnterGameReady();
            var director = Director;
            var life = Object.FindObjectOfType<PlayerLife>();
            Object.FindObjectOfType<GameCameraRig>().SetAspectOverride(1080f / 1920f); // batch có thể là cửa sổ ngang
            yield return null;
            life.SetInvulnerable(60f);
            var boss = SpawnBoss(life, "King_Slime", null);
            var balance = Bootstrap.Balance;

            Physics2D.SyncTransforms();
            var headOffset = life.GetComponent<Collider2D>().bounds.max.y - life.transform.position.y;
            life.GetComponent<Rigidbody2D>().simulated = false; // bay xuyên platform, không va chạm/rơi
            var startY = life.transform.position.y;
            var minGap = float.MaxValue;
            for (var i = 0; i < 240; i++)
            {
                var step = i % 40 == 39 ? 8f : 0.5f; // 30u/s ở 60fps, không phụ thuộc tốc độ frame của batch
                life.transform.position += Vector3.up * step;
                yield return null; // LateUpdate của frame trước đã chạy (WaitForEndOfFrame không chạy trong batch)
                var gap = boss.BottomY - (life.transform.position.y + headOffset);
                minGap = Mathf.Min(minGap, gap);
                Assert.GreaterOrEqual(gap, balance.bossMinPlayerGap - 0.01f,
                    $"frame {i}: đáy boss chỉ cao hơn đầu player {gap:0.00}u (< {balance.bossMinPlayerGap}).");
                Assert.IsFalse(life.IsDead, $"frame {i}: player chết ({life.LastCause}) khi đang bay lên.");
            }

            Assert.Greater(life.transform.position.y - startY, 60f, "player chưa bay đủ cao.");
            Assert.Less(minGap, balance.bossMinPlayerGap + 0.5f,
                "Camera luôn theo kịp nên chưa lần nào phải đẩy boss – test không kiểm được ca player nhanh hơn camera.");
            AssertNoErrors();
        }

#endif
    }
}
