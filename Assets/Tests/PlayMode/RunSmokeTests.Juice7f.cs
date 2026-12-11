#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>URP shake không báo lỗi, chuyển cảnh wipe, chết/khiên/hồi sinh/Portal, roll-up xu, chọn buff.</summary>
    public partial class RunSmokeTests
    {
        /// <summary>
        /// Lỗi cũ: Console báo "Script error: OnPreCull/OnPostRender – The message may not have any parameters". Vào Play phải KHÔNG có log lỗi nào,
        /// pipeline thật phải là URP và rung phải ra hình qua <c>beginCameraRendering</c> (không còn đường OnPreCull/OnPostRender).
        /// </summary>
        [UnityTest]
        public IEnumerator EnterPlay_NoErrorLogs_ShakeRunsThroughUrp()
        {
            yield return EnterGameReady();
            Assert.IsNotNull(GraphicsSettings.currentRenderPipeline, "Project phải chạy URP (đường rung dựa vào beginCameraRendering).");
            var shake = Camera.main.GetComponent<CameraShake>();
            Assert.IsNotNull(shake);
            yield return WaitFrames(30);
            var before = shake.RenderCount;
            CameraShake.Add(1f);
            yield return null;
            Camera.main.Render(); // đường SRP công khai, không gọi hàm nội bộ
            Assert.Greater(shake.RenderCount, before, "Rung không chạy qua SRP.");
            AssertNoErrors();
        }

        /// <summary>Chuyển cảnh thống nhất: Load scene đóng màn (che kín) rồi mở ra; tổng ~0.4s; xong thì không chặn chạm.</summary>
        [UnityTest]
        public IEnumerator SceneTransition_WipesClosedThenOpens_WithinBudget()
        {
            yield return EnterGameReady();
            var wipe = SceneTransition.Ensure();
            var maxProgress = 0f;
            var start = Time.realtimeSinceStartup;
            Assert.IsTrue(SceneLoader.Load(SceneId.Hub));
            yield return WaitUntil(() =>
            {
                maxProgress = Mathf.Max(maxProgress, wipe.Progress);
                return !SceneLoader.IsLoading && SceneManager.GetActiveScene().name == SceneId.Hub.ToString();
            }, "không sang Hub.");
            yield return WaitUntil(() => wipe.Progress <= 0f, "màn chuyển cảnh không mở ra.");
            var total = Time.realtimeSinceStartup - start;

            Assert.GreaterOrEqual(maxProgress, 0.999f, "Màn phải che kín trước khi đổi scene.");
            Assert.Less(total, 3f, "Chuyển cảnh quá lâu.");
            var group = wipe.GetComponent<CanvasGroup>();
            Assert.IsFalse(group.blocksRaycasts, "Mở xong phải thả chạm.");
            AssertNoErrors();
        }

        /// <summary>Chết trúng đòn: chớp trắng + vignette đỏ; rơi vực: chỉ vignette.</summary>
        [UnityTest]
        public IEnumerator Death_FlashesWhite_AndRedVignette_FallOnlyVignette()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var fx = Object.FindObjectOfType<FeelDirector>().ScreenFx;
            Assert.IsNotNull(fx);

            life.SetInvulnerable(0f);
            Assert.IsTrue(life.Die(DeathCause.Enemy));
            TimeScaleService.ClearHitStop();
            Assert.AreEqual(1, fx.FlashCount, "Chết trúng đòn phải chớp trắng.");
            Assert.AreEqual(1, fx.VignetteCount, "Chết phải có vignette đỏ.");
            Assert.Greater(fx.FlashAlpha, 0.3f);
            Assert.Greater(fx.VignetteAlpha, 0.3f);
            yield return WaitReal(FeelConfig.Current.deathFlashSeconds + 0.1f);
            Assert.AreEqual(0f, fx.FlashAlpha, 0.001f, "Chớp trắng phải ngắn rồi tắt.");
            Assert.Greater(fx.VignetteAlpha, 0f, "Vignette lùi chậm hơn chớp.");

            life.RespawnAt(life.transform.position, 0.5f);
            Assert.IsTrue(life.Die(DeathCause.Fall));
            Assert.AreEqual(1, fx.FlashCount, "Rơi vực không chớp trắng.");
            Assert.AreEqual(2, fx.VignetteCount);
            AssertNoErrors();
        }

        /// <summary>Khiên vỡ phát hạt + hồi sinh có vòng sáng; Chất lượng Thấp bỏ vòng sóng.</summary>
        [UnityTest]
        public IEnumerator ShieldBreak_And_Revive_EmitParticles()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var pool = VfxPool.Instance;
            var settings = SaveSystem.Instance.Data.settings;
            var original = settings.graphicsQuality;
            try
            {
                settings.graphicsQuality = 1;
                var before = pool.TotalEmitted;
                GameEvents.RaiseShieldBroken(life.transform.position);
                var mid = pool.TotalEmitted - before;
                Assert.GreaterOrEqual(mid, VfxQuality.Count(FeelConfig.Current.particlesShieldShards, 1) + 1, "Khiên vỡ: mảnh vỡ + vòng sóng.");

                settings.graphicsQuality = 0;
                before = pool.TotalEmitted;
                GameEvents.RaiseShieldBroken(life.transform.position);
                Assert.Less(pool.TotalEmitted - before, mid, "Chất lượng Thấp: bớt hạt, bỏ vòng sóng.");

                settings.graphicsQuality = 1;
                life.SetInvulnerable(0f);
                Assert.IsTrue(life.Die(DeathCause.Enemy));
                TimeScaleService.ClearHitStop();
                before = pool.TotalEmitted;
                life.RespawnAt(life.transform.position, 1f);
                Assert.Greater(pool.TotalEmitted - before, 1, "Hồi sinh: vòng sáng + hạt bay lên.");
            }
            finally
            {
                settings.graphicsQuality = original;
                TimeScaleService.ClearHitStop();
            }
            AssertNoErrors();
        }

        /// <summary>Portal có hạt xoáy (Vừa/Cao); chạm thì hình player bị hút + thu nhỏ, ải sau hình về nguyên.</summary>
        [UnityTest]
        public IEnumerator Portal_HasSwirl_AndPullsPlayerVisual()
        {
            yield return EnterGameReady();
            var portal = Object.FindObjectOfType<Portal>();
            Assert.IsNotNull(portal);
            var original = SaveSystem.Instance.Data.settings.graphicsQuality;
            Assert.AreNotEqual(0, original, "Test mặc định chất lượng Vừa.");
            Assert.IsNotNull(portal.GetComponent<PortalSwirl>(), "Portal phải có xoáy hạt.");

            var life = Object.FindObjectOfType<PlayerLife>();
            var feelPlayer = life.GetComponent<PlayerFeel>();
            var visual = feelPlayer.Visual;
            var restoreScale = visual.localScale;
            life.transform.position = portal.Center; // chạm Portal
            life.GetComponent<Rigidbody2D>().position = portal.Center;
            yield return WaitUntil(() => portal.Reached, "không chạm được Portal.");
            yield return WaitUntil(() => feelPlayer.Pulling, "player không bị hút.");
            yield return WaitReal(FeelConfig.Current.portalPullSeconds + 0.1f);
            Assert.Less(visual.lossyScale.x, restoreScale.x * 0.5f, "Hình player phải thu nhỏ khi bị hút.");
            Assert.AreEqual(0f, Vector2.Distance(visual.position, portal.Center), 0.2f, "Hình player phải về tâm Portal.");
            AssertNoErrors();
        }

        /// <summary>Số xu HUD đếm lên SAU khi coin bay tới (không cộng ngay), cuối cùng bằng số thật.</summary>
        [UnityTest]
        public IEnumerator HudCoins_RollUp_AfterCoinsFly()
        {
            yield return EnterGameReady();
            var hud = Object.FindObjectOfType<HudView>();
            var start = hud.ShownCoins;
            GameEvents.RaiseStageCoinsChanged(start + 40);
            Assert.AreEqual(start, hud.ShownCoins, "Số xu không được cộng ngay khi nhặt.");
            Assert.AreEqual(start + 40, hud.TargetCoins);
            yield return WaitReal(FeelConfig.Current.coinRollDelaySeconds + FeelConfig.Current.coinRollSeconds * 0.4f);
            Assert.Greater(hud.ShownCoins, start, "Số xu phải đang đếm lên.");
            Assert.Less(hud.ShownCoins, start + 40, "…nhưng chưa tới đích ngay.");
            yield return WaitUntil(() => hud.ShownCoins == start + 40, "số xu không đếm tới đích.");
            AssertNoErrors();
        }

        /// <summary>Chọn buff: thẻ được chọn sáng + phóng, hai thẻ kia mờ; callback chỉ báo sau hiệu ứng.</summary>
        [UnityTest]
        public IEnumerator BuffChoice_HighlightsPicked_DimsOthers_ThenReports()
        {
            yield return EnterGameReady();
            var panel = Object.FindObjectOfType<BuffChoicePanel>(true);
            Assert.IsNotNull(panel);
            var rules = Poinpy.Run.BuffRules.FromBalance(Bootstrap.Balance);
            var reported = false;
            panel.Show(Poinpy.Run.BuffPool.Draw(panel.Pool, Director.Run.Buffs, Poinpy.Run.BuffMode.Solo, 3, new SeededRandom(5)),
                rules, _ => reported = true);
            panel.Pick(1);
            Assert.AreEqual(1, panel.PickedIndex);
            Assert.IsFalse(reported, "Phải chờ hiệu ứng chọn rồi mới báo.");
            yield return WaitReal(FeelConfig.Current.buffPickSeconds * 0.6f);
            Assert.Less(panel.CardAlpha(0), 0.95f, "Thẻ không được chọn phải mờ đi.");
            Assert.Less(panel.CardAlpha(2), 0.95f);
            Assert.AreEqual(1f, panel.CardAlpha(1), 0.001f, "Thẻ được chọn giữ rõ.");
            Assert.Greater(panel.CardScale(1), 1.01f, "Thẻ được chọn phóng nhẹ.");
            yield return WaitUntil(() => reported, "không báo lựa chọn sau hiệu ứng.");
            Assert.AreEqual(FeelConfig.Current.buffDimAlpha, panel.CardAlpha(0), 0.02f);
            panel.Hide();
            AssertNoErrors();
        }
    }
}
#endif
