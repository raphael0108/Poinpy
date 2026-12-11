using System.IO;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Bố cục khung hướng dẫn + việc lưu các trường tutorial* vào GameBalance.asset.</summary>
    public class TutorialOverlayLayoutTests
    {
        // HUD trên cùng (xu/điểm + nhãn ải + combo) nằm trong khoảng y ≥ 0.75; HUD dưới (lượt phóng + buff) y ≤ 0.13 (xem GameUiBuilder).
        private const float HudTopStart = 0.75f;
        private const float HudBottomEnd = 0.13f;

        [Test]
        public void Slots_AreOutsideHud_AndInsideScreen()
        {
            foreach (var slot in new[] { TutorialPanelPlacement.BottomSlot, TutorialPanelPlacement.TopSlot })
            {
                Assert.GreaterOrEqual(slot.yMin, HudBottomEnd, "khung không được che HUD dưới (lượt phóng)");
                Assert.LessOrEqual(slot.yMax, HudTopStart, "khung không được che xu/điểm/nhãn ải/combo");
                Assert.GreaterOrEqual(slot.xMin, 0f);
                Assert.LessOrEqual(slot.xMax, 1f);
            }
            Assert.AreEqual(0f, TutorialPanelPlacement.OverlapArea(TutorialPanelPlacement.TopSlot, TutorialPanelPlacement.BottomSlot));
        }

        [Test]
        public void PanelFitsInsideEachSlot_OnThePortraitReferenceCanvas()
        {
            var fraction = TutorialPanelPlacement.PanelSize.y / TutorialPanelPlacement.ReferenceHeight;
            Assert.LessOrEqual(fraction, TutorialPanelPlacement.BottomSlot.height);
            Assert.LessOrEqual(fraction, TutorialPanelPlacement.TopSlot.height);
        }

        [Test]
        public void DefaultsToBottomHalf_WhenNothingToAvoid()
        {
            Assert.AreEqual(PanelSlot.Bottom, TutorialPanelPlacement.Choose(PanelSlot.Bottom, null, null));
            Assert.Less(TutorialPanelPlacement.BottomSlot.center.y, 0.5f, "khe dưới nằm ở nửa dưới màn");
        }

        [Test]
        public void MovesAwayFromPlayer_WhenPlayerIsInTheCurrentSlot()
        {
            var player = TutorialPanelPlacement.Around(TutorialPanelPlacement.BottomSlot.center, new Vector2(0.12f, 0.07f));
            Assert.AreEqual(PanelSlot.Top, TutorialPanelPlacement.Choose(PanelSlot.Bottom, player, null));
            Assert.AreEqual(PanelSlot.Top, TutorialPanelPlacement.Choose(PanelSlot.Top, player, null), "đang ở khe trống thì ở yên");
        }

        [Test]
        public void ComesBack_WhenPlayerEntersTheTopSlot()
        {
            var player = TutorialPanelPlacement.Around(TutorialPanelPlacement.TopSlot.center, new Vector2(0.12f, 0.07f));
            Assert.AreEqual(PanelSlot.Bottom, TutorialPanelPlacement.Choose(PanelSlot.Top, player, null));
        }

        [Test]
        public void AvoidsHighlight_AsWell()
        {
            var glow = new Rect(0.2f, 0.18f, 0.6f, 0.08f); // bục sáng nằm trong khe dưới
            Assert.AreEqual(PanelSlot.Top, TutorialPanelPlacement.Choose(PanelSlot.Bottom, null, glow));
        }

        [Test]
        public void Hysteresis_SmallOverlapDoesNotSwitch()
        {
            var graze = new Rect(0.5f, TutorialPanelPlacement.BottomSlot.yMax - 0.005f, 0.05f, 0.05f);
            Assert.Less(TutorialPanelPlacement.OverlapArea(TutorialPanelPlacement.BottomSlot, graze) * 3f, TutorialPanelPlacement.SwitchMargin);
            Assert.AreEqual(PanelSlot.Bottom, TutorialPanelPlacement.Choose(PanelSlot.Bottom, graze, null));
        }

        [Test]
        public void BothSlotsBlocked_StaysPut()
        {
            var both = new Rect(0f, 0.15f, 1f, 0.58f);
            Assert.AreEqual(PanelSlot.Bottom, TutorialPanelPlacement.Choose(PanelSlot.Bottom, both, null));
            Assert.AreEqual(PanelSlot.Top, TutorialPanelPlacement.Choose(PanelSlot.Top, both, null));
        }

        [Test]
        public void GameBalanceAsset_StoresEveryTutorialField()
        {
            var yaml = File.ReadAllText(GameBalance.AssetPath);
            var fields = typeof(GameBalance).GetFields().Select(f => f.Name).Where(n => n.StartsWith("tutorial")).ToList();
            Assert.IsNotEmpty(fields);
            var missing = fields.Where(n => !yaml.Contains($"\n  {n}:")).ToList();
            Assert.IsEmpty(missing,
                $"GameBalance.asset thiếu: {string.Join(", ", missing)} – chạy menu Poinpy/Build/Apply Tutorial Balance (hoặc -executeMethod Poinpy.Editor.Build.TutorialBalanceSync.ApplyBatch).");
        }
    }
}
