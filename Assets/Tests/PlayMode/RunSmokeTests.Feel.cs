#if UNITY_EDITOR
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
    /// <summary>Juice gameplay: hạt, squash &amp; stretch, hit-stop, rung camera, coin bay (dùng chung helper của RunSmokeTests).</summary>
    public partial class RunSmokeTests
    {
        /// <summary>Chờ theo thời gian thật (hiệu ứng lò xo dùng unscaledDeltaTime; đếm frame không ổn định khi batch chạy rất nhanh).</summary>
        private static IEnumerator WaitReal(float seconds)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>Đọc vị trí camera + đáy boss ở cuối LateUpdate (sau mọi logic) – nơi mọi code gameplay đọc camera.</summary>
        [DefaultExecutionOrder(32000)]
        private sealed class LateProbe : MonoBehaviour
        {
            public Camera Cam;
            public BossController Boss;
            public Vector3 CamPosition;
            public float BossBottom;

            private void LateUpdate()
            {
                CamPosition = Cam.transform.position;
                if (Boss != null) BossBottom = Boss.BottomY;
            }
        }

        /// <summary>
        /// Rủi ro: rung camera không được làm chết oan (vạch rơi vực) hay lệch boss. Rung chỉ cộng vào camera lúc render và trả lại ngay,
        /// nên code logic (LateUpdate) luôn thấy vị trí camera không rung. Player đặt sát trong vạch rơi (cách 0.25u &lt; biên rung 0.4u).
        /// </summary>
        [UnityTest]
        public IEnumerator CameraShake_IsRenderOnly_NoFalseFallDeath_BossStaysAnchored()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var cam = Camera.main;
            var margin = Bootstrap.Balance.cameraFallMargin;
            Object.FindObjectOfType<GameCameraRig>().SetAspectOverride(1080f / 1920f);
            var shake = cam.GetComponent<CameraShake>();
            Assert.IsNotNull(shake, "Camera chưa có CameraShake – FeelDirector phải gắn (chạy Poinpy/Build/Rebuild All UI).");
            Assert.IsTrue(CameraShake.Enabled, "Mặc định rung bật.");
            yield return WaitFrames(12);

            var rb = life.GetComponent<Rigidbody2D>();
            rb.simulated = false;
            life.transform.position = new Vector3(life.transform.position.x, 30f, 0f);
            yield return WaitUntil(() => Mathf.Abs(cam.transform.position.y - 30f) < 0.3f, "camera không đi lên theo player.");
            yield return WaitFrames(60); // camera lắng hẳn (damping)
            var brain = cam.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null) brain.enabled = false; // đóng băng camera: mọi chênh lệch về sau chỉ có thể do rung
            var bottom = cam.transform.position.y - cam.orthographicSize;
            life.transform.position = new Vector3(life.transform.position.x, bottom - margin + 0.25f, 0f);
            life.SetInvulnerable(120f); // chặn đòn quái/boss; rơi vực vẫn chết dù bất tử

            var boss = SpawnBoss(life, "King_Slime", null);
            var probeGo = new GameObject("LateProbe");
            var probe = probeGo.AddComponent<LateProbe>();
            probe.Cam = cam;
            probe.Boss = boss;
            yield return WaitFrames(10);
            var baselineCam = probe.CamPosition;
            var baselineBoss = probe.BossBottom;
            Assert.IsFalse(life.IsDead, "Chết trước khi rung – dựng test sai.");

            var maxRender = 0f;
            for (var i = 0; i < 45; i++)
            {
                CameraShake.Add(1f); // trauma tối đa mọi frame
                yield return null;
                // Batchmode không tự render camera → ép một lần render để chạy đúng đường SRP (beginCameraRendering).
                var posBefore = cam.transform.position;
                cam.Render();
                Assert.AreEqual(posBefore, cam.transform.position, "Sau render camera phải về đúng vị trí cũ.");
                maxRender = Mathf.Max(maxRender, shake.LastRenderOffset.magnitude);
                Assert.IsFalse(life.IsDead, $"frame {i}: chết oan ({life.LastCause}) khi rung camera.");
                Assert.AreEqual(Vector3.zero, shake.AppliedOffset, "Offset chỉ được tồn tại trong lúc render.");
                Assert.Less((probe.CamPosition - baselineCam).magnitude, 0.005f, $"frame {i}: logic thấy camera bị rung.");
                Assert.AreEqual(baselineBoss, probe.BossBottom, 0.005f, $"frame {i}: boss lệch khi rung.");
            }
            Assert.Greater(maxRender, 0.05f, $"Rung không hề ra hình (offset lúc render luôn 0; renderCount={shake.RenderCount} trauma={shake.Trauma}).");

            // Tắt công tắc: xung bị bỏ, offset = 0.
            SaveSystem.Instance.SetScreenShake(false);
            try
            {
                yield return WaitReal(0.8f); // trauma cũ tắt hẳn (giảm theo thời gian thật)
                CameraShake.Add(1f);
                yield return null;
                cam.Render();
                Assert.AreEqual(0f, shake.Trauma, 0.0001f, "Rung tắt mà vẫn nhận xung.");
                Assert.AreEqual(Vector2.zero, shake.LastRenderOffset);
            }
            finally
            {
                SaveSystem.Instance.SetScreenShake(true);
            }

            Object.Destroy(probeGo);
            Object.Destroy(boss.gameObject);
            AssertNoErrors();
        }

        /// <summary>Hit-stop đứng hình timeScale nhưng đồng hồ Speed Rush (thời gian thật) vẫn chạy; Tạm dừng &gt; hit-stop &gt; slow-mo.</summary>
        [UnityTest]
        public IEnumerator HitStop_FreezesTimeScale_ButNotSpeedRushClock_AndPriorityIsPauseThenHitStopThenSlowMo()
        {
            yield return EnterGameReady();
            var clock = Object.FindObjectOfType<SpeedRushClock>();
            Assert.IsTrue(clock.Active, "Ải 1 (Speed Rush) phải có đồng hồ.");
            clock.DebugSetRemaining(30f);
            yield return null;

            var before = clock.Remaining;
            var t0 = Time.realtimeSinceStartup;
            TimeScaleService.HitStop(0.3f);
            Assert.IsTrue(TimeScaleService.HitStopActive);
            Assert.AreEqual(0f, Time.timeScale, "Hit-stop phải đứng hình.");
            yield return WaitUntil(() => !TimeScaleService.HitStopActive, "hit-stop không hết hạn.");
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, "Hết hit-stop phải trả timeScale.");
            var elapsed = Time.realtimeSinceStartup - t0;
            var consumed = before - clock.Remaining;
            Assert.GreaterOrEqual(consumed, 0.25f, "Đồng hồ Speed Rush bị đứng theo hit-stop.");
            Assert.AreEqual(elapsed, consumed, 0.2f, "Đồng hồ phải chạy theo thời gian thật trong hit-stop.");

            try
            {
                TimeScaleService.SetSlowMo(0.3f);
                TimeScaleService.HitStop(0.25f);
                Assert.AreEqual(0f, Time.timeScale, "Hit-stop thắng slow-mo.");
                yield return WaitUntil(() => !TimeScaleService.HitStopActive, "hit-stop không hết hạn.");
                yield return null;
                Assert.AreEqual(0.3f, Time.timeScale, 0.001f, "Hết hit-stop trở lại slow-mo.");

                TimeScaleService.SetPaused(true);
                TimeScaleService.HitStop(0.25f);
                Assert.AreEqual(0f, Time.timeScale);
                TimeScaleService.SetPaused(false);
                Assert.AreEqual(0f, Time.timeScale, "Bỏ Tạm dừng khi hit-stop còn chạy → vẫn đứng.");
                yield return WaitUntil(() => !TimeScaleService.HitStopActive, "hit-stop không hết hạn.");
                yield return null;
                Assert.AreEqual(0.3f, Time.timeScale, 0.001f);
            }
            finally
            {
                TimeScaleService.ClearSlowMo();
                TimeScaleService.SetPaused(false);
                TimeScaleService.ClearHitStop();
            }
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            AssertNoErrors();
        }

        /// <summary>Dẫm: hit-stop chỉ lần đầu của chuỗi chưa chạm đất; chết trúng đòn hit-stop + rung mạnh. Rung theo từng loại.</summary>
        [UnityTest]
        public IEnumerator Feel_StompChainHitStopOnlyFirst_ShakePerEvent_DeathHitStop()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var feel = FeelConfig.Current;
            var shake = Camera.main.GetComponent<CameraShake>();
            Assert.IsNotNull(Object.FindObjectOfType<FeelDirector>(), "Thiếu FeelDirector – chạy Poinpy/Build/Rebuild All UI.");
            var at = life.transform.position + Vector3.up * 2f;

            try
            {
                shake.Clear();
                GameEvents.RaiseEnemyKilled(at);
                Assert.IsTrue(TimeScaleService.HitStopActive, "Lần dẫm đầu phải hit-stop.");
                Assert.AreEqual(feel.shakeStomp, shake.Trauma, 0.05f, "Dẫm: rung nhẹ.");
                TimeScaleService.ClearHitStop();
                GameEvents.RaiseEnemyKilled(at);
                Assert.IsFalse(TimeScaleService.HitStopActive, "Dẫm tiếp chưa chạm đất: không hit-stop.");
                GameEvents.RaisePlayerImpact(life.transform.position, 6f, false); // chạm đất → chuỗi mới
                GameEvents.RaiseEnemyKilled(at);
                Assert.IsTrue(TimeScaleService.HitStopActive, "Chuỗi mới sau khi chạm đất phải hit-stop lại.");
                TimeScaleService.ClearHitStop();

                shake.Clear();
                GameEvents.RaisePlayerImpact(life.transform.position, 25f, true);
                Assert.AreEqual(feel.shakeDive, shake.Trauma, 0.05f, "Dậm xuống chạm đất: rung vừa.");
                Assert.Greater(feel.shakeDive, feel.shakeStomp);

                shake.Clear();
                GameEvents.RaiseBossSkillFired(at);
                Assert.AreEqual(feel.shakeBossSkill, shake.Trauma, 0.05f, "Boss tung chiêu: rung nhẹ.");

                shake.Clear();
                life.SetInvulnerable(0f);
                Assert.IsTrue(life.Die(DeathCause.Enemy));
                Assert.IsTrue(TimeScaleService.HitStopActive, "Chết trúng đòn phải hit-stop ~120ms.");
                Assert.AreEqual(feel.shakeDeath, shake.Trauma, 0.05f, "Chết: rung mạnh nhất.");
                Assert.Greater(feel.hitStopDeathSeconds, feel.hitStopStompSeconds);
            }
            finally
            {
                TimeScaleService.ClearHitStop();
            }
            AssertNoErrors();
        }

        /// <summary>Rơi vực (không phải "trúng đòn"): không hit-stop, không rung.</summary>
        [UnityTest]
        public IEnumerator Feel_FallDeath_HasNoHitStopNoShake()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var shake = Camera.main.GetComponent<CameraShake>();
            shake.Clear();
            Assert.IsTrue(life.Die(DeathCause.Fall));
            Assert.IsFalse(TimeScaleService.HitStopActive);
            Assert.AreEqual(0f, shake.Trauma, 0.0001f);
            AssertNoErrors();
        }

        /// <summary>Hạt theo Chất lượng: Thấp tắt hạt phụ (sao + vòng sóng) và giảm nửa hạt chính. Ăn quả có hạt.</summary>
        [UnityTest]
        public IEnumerator Feel_LowQualityDropsExtraParticles()
        {
            yield return EnterGameReady();
            var settings = SaveSystem.Instance.Data.settings;
            var original = settings.graphicsQuality;
            var pool = VfxPool.Instance;
            Assert.IsNotNull(pool, "Thiếu VfxPool (FeelDirector tạo).");
            var at = Object.FindObjectOfType<PlayerLife>().transform.position + Vector3.up * 2f;
            try
            {
                settings.graphicsQuality = 2;
                var before = pool.TotalEmitted;
                GameEvents.RaiseEnemyKilled(at);
                var high = pool.TotalEmitted - before;
                TimeScaleService.ClearHitStop();

                settings.graphicsQuality = 0;
                before = pool.TotalEmitted;
                GameEvents.RaiseEnemyKilled(at);
                var low = pool.TotalEmitted - before;
                TimeScaleService.ClearHitStop();

                Assert.AreEqual(VfxQuality.Count(FeelConfig.Current.particlesStomp, 0), low, "Thấp: chỉ hạt khói, không sao/vòng.");
                Assert.Greater(high, low * 2, "Cao phải nhiều hạt hơn hẳn (thêm sao + vòng + hạt đông hơn).");

                settings.graphicsQuality = 1;
                before = pool.TotalEmitted;
                GameEvents.RaiseFruitCollected(FruitType.Strawberry, at);
                Assert.Greater(pool.TotalEmitted - before, 0, "Ăn quả phải có hạt.");
            }
            finally
            {
                settings.graphicsQuality = original;
                TimeScaleService.ClearHitStop();
            }
            AssertNoErrors();
        }

        /// <summary>Squash &amp; stretch chỉ đổi Visual; collider/rigidbody/scale gốc nguyên vẹn. Phóng kéo dài, đáp bẹp, có bụi, có sự kiện chạm đất.</summary>
        [UnityTest]
        public IEnumerator PlayerFeel_StretchOnLaunch_SquashOnLanding_OnlyVisual_ColliderUntouched()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var launcher = life.GetComponent<PlayerLauncher>();
            var ground = life.GetComponent<PlayerGroundSensor>();
            var fx = life.GetComponent<PlayerFeel>();
            Assert.IsNotNull(fx, "FeelDirector phải gắn PlayerFeel vào player.");
            var col = life.GetComponent<CapsuleCollider2D>();
            var size = col.size;
            var offset = col.offset;
            var rootScale = life.transform.localScale;
            yield return WaitUntil(() => ground.IsGrounded, "player không đứng trên đất.");
            yield return WaitReal(1.5f);
            Assert.AreEqual(1f, fx.CurrentSquash.y, 0.02f, "Đứng yên: hình bình thường.");

            var impacts = new List<float>();
            System.Action<Vector3, float, bool> onImpact = (p, v, d) => impacts.Add(v);
            GameEvents.PlayerImpact += onImpact;
            var emitted = VfxPool.Instance.TotalEmitted;
            try
            {
                Assert.IsTrue(launcher.TryLaunch(new Vector2(0f, Bootstrap.Balance.maxDragDistance)));
                var maxY = 0f;
                var minX = 9f;
                var minLandY = 9f;
                var deadline = Time.realtimeSinceStartup + 10f;
                for (var i = 0; Time.realtimeSinceStartup < deadline; i++)
                {
                    yield return null;
                    if (i < 12)
                    {
                        maxY = Mathf.Max(maxY, fx.CurrentSquash.y);
                        minX = Mathf.Min(minX, fx.CurrentSquash.x);
                    }
                    if (impacts.Count > 0)
                    {
                        minLandY = Mathf.Min(minLandY, fx.CurrentSquash.y);
                        if (i > 30 && minLandY < 0.99f && fx.CurrentSquash.y > 0.99f) break;
                    }
                }
                Assert.Greater(maxY, 1.15f, "Phóng: hình phải kéo dài (cao hơn).");
                Assert.Less(minX, 0.9f, "Phóng: hình phải hẹp lại.");
                Assert.IsNotEmpty(impacts, "Phóng lên rồi rơi xuống mà không có sự kiện chạm đất.");
                Assert.Less(minLandY, 0.92f, "Đáp: hình phải bẹp.");
                Assert.Greater(impacts[0], 3f, "Tốc độ rơi lúc chạm phải được ghi lại (vật lý đã triệt vận tốc).");
                Assert.Greater(VfxPool.Instance.TotalEmitted, emitted, "Phóng/đáp phải có bụi.");
            }
            finally
            {
                GameEvents.PlayerImpact -= onImpact;
            }

            Assert.AreEqual(size, col.size, "Collider bị đổi.");
            Assert.AreEqual(offset, col.offset);
            Assert.AreEqual(rootScale, life.transform.localScale, "Scale gốc của player bị đổi.");
            Assert.AreNotEqual(life.transform, fx.Visual, "Squash phải áp lên child Visual, không phải root.");
            AssertNoErrors();
        }

        /// <summary>Kéo ngắm: hình nén dần theo lực kéo (tới squashAimMax), thả/huỷ thì trở lại.</summary>
        [UnityTest]
        public IEnumerator PlayerFeel_AimCompressesWithPull_AndReleases()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var ground = life.GetComponent<PlayerGroundSensor>();
            var fx = life.GetComponent<PlayerFeel>();
            var launcher = life.GetComponent<PlayerLauncher>();
            yield return WaitUntil(() => ground.IsGrounded, "player không đứng trên đất.");
            yield return WaitReal(1.5f);

            var source = new ScriptedPointerSource();
            launcher.PointerSource = source;
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var pixelsPerUnit = Screen.height / (2f * Camera.main.orthographicSize);
            var full = Bootstrap.Balance.maxDragDistance * pixelsPerUnit;

            source.Press(center);
            yield return null;
            source.MoveTo(center + Vector2.up * full * 0.4f);
            yield return WaitReal(0.8f);
            Assert.IsTrue(launcher.IsAiming, "Chưa vào trạng thái ngắm.");
            var weak = fx.CurrentSquash.y;
            source.MoveTo(center + Vector2.up * full * 1.5f);
            yield return WaitReal(0.8f);
            var strong = fx.CurrentSquash.y;
            Assert.Less(weak, 0.99f, "Đang ngắm: hình phải nén.");
            Assert.Less(strong, weak, "Kéo mạnh hơn phải nén nhiều hơn.");
            Assert.GreaterOrEqual(strong, 1f - FeelConfig.Current.squashAimMax - 0.03f, "Nén không vượt squashAimMax.");

            source.Cancel();
            launcher.CancelAim();
            yield return WaitReal(1.2f);
            Assert.AreEqual(1f, fx.CurrentSquash.y, 0.03f, "Huỷ ngắm: hình trở lại bình thường.");
            launcher.PointerSource = new LegacyPointerSource();
            AssertNoErrors();
        }

        /// <summary>Coin nhặt bay về icon xu HUD (~0.4s), tới nơi icon nảy; nhặt dồn thì gộp, không tràn pool.</summary>
        [UnityTest]
        public IEnumerator CoinFly_FlyingToHudIcon_PunchesIcon_AndMergesBursts()
        {
            yield return EnterGameReady();
            var life = Object.FindObjectOfType<PlayerLife>();
            var fly = Object.FindObjectOfType<Poinpy.UI.CoinFlyLayer>();
            var hud = Object.FindObjectOfType<Poinpy.UI.HudView>();
            Assert.IsNotNull(fly, "Thiếu CoinFlyLayer – chạy Poinpy/Build/Rebuild All UI.");
            Assert.IsNotNull(hud.CoinIcon, "HudView chưa gán coinIcon – chạy Poinpy/Build/Rebuild All UI.");
            var at = life.transform.position + Vector3.up;

            GameEvents.RaiseCoinCollected(at);
            Assert.AreEqual(1, fly.FlyingCount);
            var punched = false;
            var start = Time.realtimeSinceStartup;
            yield return WaitUntil(() =>
            {
                if (hud.CoinIcon.rectTransform.localScale.x > 1.05f) punched = true;
                return fly.FlyingCount == 0;
            }, "coin không bay tới HUD.");
            yield return null;
            Assert.GreaterOrEqual(Time.realtimeSinceStartup - start, FeelConfig.Current.coinFlySeconds * 0.7f, "Coin tới quá nhanh.");
            Assert.IsTrue(punched || hud.CoinIcon.rectTransform.localScale.x > 1.01f, "Icon xu phải nảy khi coin tới.");

            var max = FeelConfig.Current.coinFlyMax;
            for (var i = 0; i < max + 5; i++) GameEvents.RaiseCoinCollected(at);
            Assert.LessOrEqual(fly.FlyingCount, max, "Nhặt dồn: không được vượt pool, coin thừa gộp.");
            yield return WaitUntil(() => fly.FlyingCount == 0, "coin dồn không bay hết.");
            AssertNoErrors();
        }
    }
}
#endif
