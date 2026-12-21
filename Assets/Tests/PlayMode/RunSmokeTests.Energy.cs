using System.Collections;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    public partial class RunSmokeTests
    {
        [UnityTest]
        public IEnumerator Energy_DrainsPerLaunch_FruitRefills_EmptyLaunchIsHalfHeight()
        {
            yield return EnterGameReady();
            var balance = Bootstrap.Balance;
            var launcher = Object.FindObjectOfType<PlayerLauncher>();
            var ground = launcher.GetComponent<PlayerGroundSensor>();
            var rb = launcher.GetComponent<Rigidbody2D>();
            var hud = Object.FindObjectOfType<HudView>();
            Assert.IsNotNull(hud.EnergyBar, "HUD chưa có thanh năng lượng – chạy Poinpy/Build/Game UI.");
            var bar = hud.EnergyBar;
            Assert.IsTrue(bar.IsVisible, "Run thường: thanh năng lượng luôn hiện.");
            Assert.AreEqual(balance.energyMax, launcher.Energy.Current, "đầu ải nạp đầy");
            Assert.AreEqual(1f, bar.Value, 1e-3f);
            Assert.IsFalse(bar.IsLow);

            yield return WaitUntil(() => ground.IsGrounded, "player không đứng trên đất.");
            var drag = new Vector2(0f, balance.maxDragDistance);
            Assert.IsTrue(launcher.TryLaunch(drag));
            var fullSpeed = launcher.LastLaunchVelocity.y;
            Assert.AreEqual(balance.energyMax - balance.energyCostPerLaunch, launcher.Energy.Current, "mỗi cú phóng tiêu năng lượng");
            Assert.AreEqual(launcher.Energy.Ratio, bar.Value, 1e-3f, "HUD theo năng lượng");

            launcher.Energy.Spend(launcher.Energy.Current);
            Assert.AreEqual(balance.energyLowHeightFactor, launcher.EnergyHeightFactor);
            Assert.IsTrue(bar.IsLow, "cạn năng lượng: thanh cảnh báo");
            Assert.IsTrue(bar.IsHintShowing, "lần đầu cạn trong run: hiện dòng nhắc ăn quả");
            Assert.AreEqual(0f, bar.Value, 1e-3f);

            Assert.IsTrue(launcher.Charges.HasCharge, "còn lượt trên không");
            Assert.IsTrue(launcher.TryLaunch(drag), "hết năng lượng vẫn phóng được (không khoá)");
            var weakSpeed = launcher.LastLaunchVelocity.y;
            var gravity = Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale;
            var fullHeight = fullSpeed * fullSpeed / (2f * gravity);
            var weakHeight = weakSpeed * weakSpeed / (2f * gravity);
            Assert.AreEqual(EnergyRules.MaxHeight(fullHeight, balance.energyLowHeightFactor, balance.minLaunchHeight), weakHeight, 0.05f,
                "cú phóng khi cạn chỉ cao bằng hệ số × độ cao đầy");
            Assert.AreEqual(0, launcher.Energy.Current);

            GameEvents.RaiseFruitCollected(FruitType.Strawberry, rb.position);
            Assert.AreEqual(balance.energyPerFruit, launcher.Energy.Current, "ăn quả nạp năng lượng");
            Assert.AreEqual(1f, launcher.EnergyHeightFactor, "đủ một cú phóng thì hết phạt");
            GameEvents.RaiseCheckpointActivated(rb.position);
            Assert.AreEqual(balance.energyPerFruit + balance.energyPerCheckpoint, launcher.Energy.Current, "checkpoint nạp một phần");

            yield return WaitUntil(() => !bar.IsHintShowing, "dòng nhắc không tự tắt.");
            launcher.Energy.Spend(launcher.Energy.Current);
            yield return null;
            Assert.IsFalse(bar.IsHintShowing, "dòng nhắc chỉ hiện 1 lần mỗi run");

            launcher.ResetForStage();
            Assert.AreEqual(balance.energyMax, launcher.Energy.Current, "sang ải mới nạp đầy");
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator EnergyCorner_FadesWhenCatBehind_DragFromBarStillLaunches()
        {
            yield return EnterGameReady();
            var launcher = Object.FindObjectOfType<PlayerLauncher>();
            var rb = launcher.GetComponent<Rigidbody2D>();
            var ground = launcher.GetComponent<PlayerGroundSensor>();
            var hud = Object.FindObjectOfType<HudView>();
            var fade = hud.CornerFade;
            Assert.IsNotNull(fade, "HUD thiếu HudCornerFade – chạy Poinpy/Build/Game UI.");
            var bar = (RectTransform)hud.EnergyBar.transform;
            var row = (RectTransform)hud.transform.Find("SafeArea/BuffRow");
            var rowGroup = row.GetComponent<CanvasGroup>();
            var cam = Camera.main;
            yield return WaitUntil(() => ground.IsGrounded, "player không đứng trên đất.");
            yield return WaitReal(0.6f);
            Assert.IsFalse(fade.Faded, "Mèo ở giữa: góc HUD rõ.");
            Assert.AreEqual(1f, hud.EnergyBar.Alpha, 0.01f);

            var es = UnityEngine.EventSystems.EventSystem.current;
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            foreach (var rt in new[] { bar, row })
            {
                hits.Clear();
                es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = ScreenRect(rt).center }, hits);
                Assert.IsEmpty(hits, $"{rt.name} chặn chạm: {(hits.Count > 0 ? hits[0].gameObject.name : "")}");
            }
            var source = new ScriptedPointerSource();
            launcher.PointerSource = source;
            var launches = 0;
            System.Action<bool> count = _ => launches++;
            GameEvents.PlayerLaunched += count;
            try
            {
                var start = ScreenRect(bar).center;
                var ppu = Screen.height / (2f * cam.orthographicSize);
                source.Press(start);
                source.MoveTo(start + Vector2.down * (1.5f * Bootstrap.Balance.minDragDistance * ppu));
                yield return null;
                source.Release();
                yield return WaitFrames(3);
                Assert.AreEqual(1, launches, "Kéo từ thanh năng lượng phải phóng được mèo.");
            }
            finally
            {
                GameEvents.PlayerLaunched -= count;
                launcher.PointerSource = new LegacyPointerSource();
            }

            var home = rb.position;
            rb.simulated = false;
            try
            {
                var behind = cam.ScreenToWorldPoint(ScreenRect(bar).center);
                Teleport(rb, behind);
                yield return WaitFrames(2);
                Assert.IsTrue(fade.Faded, "Mèo sau thanh năng lượng: góc HUD phải mờ.");
                var faded = FeelConfig.Current.hudCornerFadedAlpha;
                yield return WaitUntil(() => Mathf.Abs(hud.EnergyBar.Alpha - faded) < 0.01f && Mathf.Abs(rowGroup.alpha - faded) < 0.01f,
                    () => $"thanh / hàng buff không mờ về {faded}: thanh {hud.EnergyBar.Alpha}, buff {rowGroup.alpha}.");
                Assert.IsTrue(hud.EnergyBar.IsVisible, "Mờ không phải ẩn.");

                Teleport(rb, cam.ScreenToWorldPoint(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f)));
                yield return WaitUntil(() => !fade.Faded && hud.EnergyBar.Alpha > 0.99f && rowGroup.alpha > 0.99f, "mèo rời đi mà góc HUD không rõ lại.");
            }
            finally
            {
                Teleport(rb, home);
                rb.simulated = true;
            }
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Energy_Respawn_RefillsToAtLeastHalf()
        {
            yield return EnterGameReady();
            var balance = Bootstrap.Balance;
            var launcher = Object.FindObjectOfType<PlayerLauncher>();
            var life = launcher.GetComponent<PlayerLife>();
            launcher.Energy.Spend(launcher.Energy.Current);
            life.RespawnAt(life.transform.position, 0.1f);
            Assert.AreEqual(EnergyRules.RespawnFloor(balance), launcher.Energy.Current, "hồi sinh nạp tới mức sàn");
            yield return null;
            AssertNoErrors();
        }
    }
}
