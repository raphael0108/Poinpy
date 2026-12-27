using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    public partial class TutorialFlowPlayTests
    {
        private const float TextSwapMaxAlpha = 0.05f;
        private const float HandGoneMaxSeconds = 0.25f;

        private struct StripFrame
        {
            public string Text;
            public string ShownKey;
            public float TextAlpha;
            public bool Panel;
            public bool Skip;
            public float GlowFade;
            public Rect GlowWorld;
            public float MaskAlpha;
            public bool MaskShown;
        }

        private static string VisibleStripText(Poinpy.UI.TutorialOverlay overlay)
        {
            var rt = overlay.HintLineRect != null && overlay.HintLineRect.gameObject.activeSelf ? overlay.HintLineRect : overlay.BodyRect;
            var label = rt != null ? rt.GetComponent<TMPro.TMP_Text>() : null;
            return label != null ? label.text : null;
        }

        private static StripFrame Sample(Poinpy.UI.TutorialOverlay overlay) => new StripFrame
        {
            Text = VisibleStripText(overlay),
            ShownKey = overlay.ShownHintKey ?? overlay.ShownBodyKey,
            TextAlpha = overlay.TextAlpha,
            Panel = overlay.PanelVisible,
            Skip = overlay.SkipVisible,
            GlowFade = overlay.GlowFade,
            GlowWorld = overlay.GlowShownWorld,
            MaskAlpha = overlay.Mask.Alpha,
            MaskShown = overlay.Mask.IsShown,
        };

        private static IEnumerator Record(Poinpy.UI.TutorialOverlay overlay, List<StripFrame> frames, float seconds)
        {
            var end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end)
            {
                yield return null;
                frames.Add(Sample(overlay));
            }
        }

        private static void AssertSmoothStrip(List<StripFrame> frames, string what)
        {
            Assert.Greater(frames.Count, 10, $"{what}: quá ít khung hình");
            var swaps = 0;
            for (var i = 1; i < frames.Count; i++)
            {
                var a = frames[i - 1];
                var b = frames[i];
                Assert.IsTrue(b.Panel, $"{what}: nền dải chữ tắt ở khung {i}");
                Assert.IsTrue(b.Skip, $"{what}: nút Bỏ qua tắt ở khung {i}");
                if (a.Text != b.Text || a.ShownKey != b.ShownKey)
                {
                    swaps++;
                    Assert.LessOrEqual(b.TextAlpha, TextSwapMaxAlpha,
                        $"{what}: chữ đổi \"{a.Text}\" → \"{b.Text}\" ở khung {i} khi alpha chữ = {b.TextAlpha:0.00}");
                }
                if (a.GlowWorld != b.GlowWorld && a.GlowFade > 0f)
                    Assert.LessOrEqual(a.GlowFade, TextSwapMaxAlpha, $"{what}: vệt sáng nhảy chỗ khi còn sáng (khung {i})");
            }
            Assert.Greater(swaps, 0, $"{what}: không thấy chữ đổi");
            Assert.AreEqual(1f, frames[frames.Count - 1].TextAlpha, 1e-4f, $"{what}: chữ phải rõ lại sau khi đổi");
        }

        [UnityTest]
        public IEnumerator StepChange_TextFadesOutSwapsAndFadesIn_StripAndSkipStayOn_MaskGlowFade()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var overlay = director.Overlay;
            var fade = FeelConfig.Current.tutorialSwitchSeconds;
            Assert.AreEqual(0.2f, fade, 1e-4f);
            var record = fade * 2f + 0.3f;
            yield return RealSeconds(1.2f);

            var frames = new List<StripFrame>();
            director.Confirm();
            Assert.AreEqual(TutorialStepId.Launch, director.Flow.Current.id);
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Launch), overlay.BodyKey, "BodyKey đổi ngay, không chờ hiệu ứng");
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Welcome), overlay.ShownBodyKey, "chữ cũ còn trên màn lúc đang mờ ra");
            Assert.IsTrue(overlay.Mask.IsShown);
            yield return Record(overlay, frames, record);
            AssertSmoothStrip(frames, "Welcome → Launch");
            Assert.IsTrue(frames.Exists(f => f.MaskAlpha > 0.05f && f.MaskAlpha < 0.95f), "nền tối phải mờ vào, không bật đột ngột");
            Assert.AreEqual(1f, overlay.Mask.Alpha, 1e-4f);
            Assert.Greater(overlay.GlowFade, 0.95f, "vệt sáng bục đích hiện rõ");
            var launchGlow = overlay.GlowShownWorld;

            frames.Clear();
            director.Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneCharges));
            Assert.AreEqual(TutorialStepId.Charges, director.Flow.Current.id);
            Assert.IsFalse(overlay.Mask.IsShown, "bước mới không có nền tối");
            Assert.IsTrue(overlay.Mask.gameObject.activeSelf, "nền tối mờ ra chứ không tắt ngay");
            Assert.IsFalse(overlay.Mask.GetComponentInChildren<UnityEngine.UI.Graphic>().raycastTarget, "nền tối đang mờ ra không chặn chạm");
            yield return Record(overlay, frames, record);
            AssertSmoothStrip(frames, "Launch → Charges");
            Assert.IsTrue(frames.Exists(f => !f.MaskShown && f.MaskAlpha > 0.05f && f.MaskAlpha < 0.95f), "nền tối phải mờ ra");
            Assert.IsTrue(frames.Exists(f => f.GlowFade > 0.05f && f.GlowFade < 0.95f && f.GlowWorld == launchGlow), "vệt sáng mờ ra tại bục cũ");
            Assert.IsFalse(overlay.Mask.gameObject.activeSelf);
            Assert.AreEqual(0f, overlay.GlowFade, 1e-4f);

            frames.Clear();
            director.Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneWall));
            Assert.AreEqual(TutorialStepId.WallBounce, director.Flow.Current.id);
            yield return Record(overlay, frames, record);
            AssertSmoothStrip(frames, "Charges → WallBounce");
            Assert.Greater(overlay.GlowFade, 0.95f);
            Assert.AreNotEqual(launchGlow, overlay.GlowShownWorld, "vệt sáng ở bục đích mới");

            frames.Clear();
            overlay.ShowHintLine(TutorialSteps.WallBounceFirstKey, 0.6f);
            Assert.AreEqual(TutorialSteps.WallBounceFirstKey, overlay.HintLineKey, "HintLineKey đổi ngay");
            yield return Record(overlay, frames, 0.6f + record);
            AssertSmoothStrip(frames, "ShowHintLine rồi tự HideHintLine");
            Assert.IsTrue(frames.Exists(f => f.ShownKey == TutorialSteps.WallBounceFirstKey), "dòng nhắc phải hiện");
            Assert.IsNull(overlay.HintLineKey);
            Assert.Greater(overlay.GlowFade, 0.95f, "đổi chữ trong cùng bước không làm tắt vệt sáng");

            frames.Clear();
            overlay.SetBodyKey(TutorialDirector.DiveLaunchFirstKey);
            Assert.AreEqual(TutorialDirector.DiveLaunchFirstKey, overlay.BodyKey);
            yield return null;
            overlay.SetBodyKey(TutorialSteps.ShortKey(TutorialStepId.Dive));
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Dive), overlay.BodyKey);
            yield return Record(overlay, frames, record);
            AssertSmoothStrip(frames, "SetBodyKey liên tiếp");
            Assert.IsFalse(frames.Exists(f => f.ShownKey == TutorialDirector.DiveLaunchFirstKey), "đổi liên tiếp: chỉ hiện nội dung mới nhất");
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Dive), overlay.ShownBodyKey);

            frames.Clear();
            overlay.SetBodyKey(TutorialSteps.ShortKey(TutorialStepId.Dive));
            yield return Record(overlay, frames, record);
            Assert.IsTrue(frames.TrueForAll(f => Mathf.Approximately(f.TextAlpha, 1f)), "khóa không đổi thì không chạy hiệu ứng");

            frames.Clear();
            director.Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneFruit));
            Assert.AreEqual(TutorialStepId.Fruit, director.Flow.Current.id);
            yield return Record(overlay, frames, record);
            AssertSmoothStrip(frames, "WallBounce → Dive → Fruit");
            Assert.AreEqual(TutorialSteps.ShortKey(TutorialStepId.Fruit), overlay.ShownBodyKey);
            Assert.AreEqual(0f, overlay.GlowFade, 1e-4f, "bước ghi chú không có vệt sáng");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        private static IEnumerator HopAndWatchHand(TutorialDirector director, string what)
        {
            var overlay = director.Overlay;
            var gesture = overlay.Gesture;
            var sensor = director.Life.GetComponent<PlayerGroundSensor>();
            var step = director.Flow.Current.id;
            yield return WaitUntil(() => gesture.IsDrag && gesture.Alpha >= 1f, $"{what}: chưa có bàn tay trước khi phóng.");

            Assert.IsTrue(director.Launcher.TryLaunch(new Vector2(0f, 0.4f)), $"{what}: không phóng được.");
            var launchedAt = Time.unscaledTime;
            Assert.IsFalse(gesture.IsShown, $"{what}: phóng xong bàn tay phải ẩn ngay");
            float? goneAfter = null;
            var leftGround = false;
            yield return WaitUntil(() =>
            {
                if (!goneAfter.HasValue && !gesture.gameObject.activeSelf) goneAfter = Time.unscaledTime - launchedAt;
                if (!sensor.IsGrounded) leftGround = true;
                if (leftGround && !sensor.IsGrounded)
                    Assert.IsFalse(gesture.IsShown, $"{what}: bàn tay hiện lại khi mèo còn đang bay");
                return leftGround && sensor.IsGrounded;
            }, $"{what}: cú nhảy nhỏ không đáp lại.");
            Assert.IsTrue(goneAfter.HasValue, $"{what}: bàn tay không biến mất");
            Assert.LessOrEqual(goneAfter.Value, HandGoneMaxSeconds, $"{what}: bàn tay biến mất sau {goneAfter.Value:0.00}s");

            yield return WaitUntil(() => gesture.IsDrag, $"{what}: đáp lại mà bàn tay không hiện lại.");
            Assert.AreEqual(step, director.Flow.Current.id, $"{what}: cú nhảy nhỏ không được qua bước");
            Assert.GreaterOrEqual(director.HandGroundSeconds, FeelConfig.Current.tutorialHandLandDelaySeconds,
                $"{what}: bàn tay chỉ hiện lại khi mèo đã đứng trên bục đủ lâu");
        }

        [UnityTest]
        public IEnumerator DragHand_HidesWithinQuarterSecondOfLaunch_ReturnsAfterLanding_LaunchChargesWallBounce()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            yield return HopAndWatchHand(director, "Launch");

            director.Flow.Begin((int)TutorialStepId.Charges, TutorialSteps.StepCount - 1);
            director.Life.RespawnAt(TutorialZone.Find(TutorialChunkLibrary.ZoneLaunch).RespawnPoint, 0f);
            yield return WaitStanding(director);
            yield return WaitUntil(() => !director.ChargesHopPending, "Charges: tính cú mẫu không xong.");
            yield return HopAndWatchHand(director, "Charges");
            Assert.AreEqual(0, director.AirFreeze.FreezeCount, "cú nhảy nhỏ không đứng hình");

            yield return PlaceOnWallStep(director, -2.3f, TutorialChunkLibrary.ZoneCharges);
            yield return HopAndWatchHand(director, "WallBounce");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator HazardStep_NoFreezeByDefault_WarningsStillBlink()
        {
            yield return EnterTutorial();
            var director = Object.FindObjectOfType<TutorialDirector>();
            var fx = Object.FindObjectOfType<TutorialWorldFx>();
            Assert.AreEqual(0f, GameContext.Balance.tutorialHazardWarnSeconds, "không đứng hình khi vào bước Né bẫy");

            director.Flow.Begin((int)TutorialStepId.Hazard, TutorialSteps.StepCount - 1);
            yield return null;
            Assert.IsFalse(director.HazardWarnActive);
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "game chạy bình thường");
            Assert.Greater(fx.WarningCount, 0, "vẫn có biểu tượng cảnh báo trên bẫy");
            var warn = fx.GetComponentInChildren<SpriteRenderer>();
            var first = warn.sprite;
            var changed = false;
            var until = Time.unscaledTime + 0.6f;
            while (Time.unscaledTime < until)
            {
                changed |= warn.sprite != first;
                yield return null;
            }
            Assert.IsTrue(changed, "biểu tượng cảnh báo vẫn nhấp nháy");

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
            AssertNoErrors();
        }

        [UnityTest]
        [Explicit("Chụp ảnh từng khung một lần chuyển bước (chạy riêng, không batchmode).")]
        public IEnumerator Filmstrip_LaunchToCharges()
        {
            TutorialDirector director = null;
            yield return EnterLaunchStep(d => director = d);
            yield return RealSeconds(1f);
            Assert.IsFalse(Application.isBatchMode, "Cần chạy không batchmode để chụp màn hình.");
            const int Count = 8;
            const int Every = 3;
            var shots = new List<Texture2D>();
            var overlay = director.Overlay;
            director.Flow.Notify(new TutorialSignal(TutorialSignalKind.Landed, TutorialChunkLibrary.ZoneCharges));
            for (var i = 0; i < Count; i++)
            {
                yield return new WaitForEndOfFrame();
                shots.Add(ScreenCapture.CaptureScreenshotAsTexture());
                Debug.Log($"[Filmstrip] {i}: t={i * Every / (float)BotFrameRate:0.00}s chữ=\"{VisibleStripText(overlay)}\" " +
                          $"alphaChữ={overlay.TextAlpha:0.00} nềnTối={overlay.Mask.Alpha:0.00} vệtSáng={overlay.GlowFade:0.00} " +
                          $"bànTay={overlay.Gesture.Alpha:0.00} dải={overlay.PanelVisible} bỏQua={overlay.SkipVisible}");
                for (var f = 0; f < Every; f++) yield return null;
            }

            const int Cols = 4;
            var cellW = shots[0].width / 3;
            var cellH = shots[0].height / 3;
            var sheet = new Texture2D(cellW * Cols, cellH * ((Count + Cols - 1) / Cols), TextureFormat.RGB24, false);
            for (var i = 0; i < shots.Count; i++)
            {
                var ox = i % Cols * cellW;
                var oy = sheet.height - (i / Cols + 1) * cellH;
                for (var y = 0; y < cellH; y++)
                for (var x = 0; x < cellW; x++)
                    sheet.SetPixel(ox + x, oy + y, x < 2 || y < 2 ? Color.black : shots[i].GetPixelBilinear((x + 0.5f) / cellW, (y + 0.5f) / cellH));
            }
            sheet.Apply();
            System.IO.Directory.CreateDirectory(ScreenshotDir);
            var path = System.IO.Path.Combine(ScreenshotDir, "tutorial_step_transition_filmstrip.png");
            System.IO.File.WriteAllBytes(path, sheet.EncodeToPNG());
            Debug.Log($"[Filmstrip] {path}");
            foreach (var shot in shots) Object.Destroy(shot);
            Object.Destroy(sheet);

            director.Flow.Skip();
            yield return WaitForScene(SceneId.Hub);
        }
    }
}
