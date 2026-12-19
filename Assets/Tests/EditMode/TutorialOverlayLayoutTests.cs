using System.IO;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests
{
    public class TutorialOverlayLayoutTests
    {
        private const float HudTopStart = 0.75f;
        private const float ScreenBottomMargin = 0.03f;

        [Test]
        public void Slots_AreOutsideHud_AndInsideScreen()
        {
            foreach (var slot in new[] { TutorialPanelPlacement.BottomSlot, TutorialPanelPlacement.TopSlot })
            {
                Assert.GreaterOrEqual(slot.yMin, ScreenBottomMargin, "khung chừa mép dưới màn (thanh cử chỉ hệ thống); HUD dưới đã trống");
                Assert.LessOrEqual(slot.yMax, HudTopStart, "khung không được che xu/điểm/nhãn ải/combo");
                Assert.GreaterOrEqual(slot.xMin, 0f);
                Assert.LessOrEqual(slot.xMax, 1f);
            }
            Assert.AreEqual(0f, TutorialPanelPlacement.OverlapArea(TutorialPanelPlacement.TopSlot, TutorialPanelPlacement.BottomSlot));
        }

        [Test]
        public void PanelFitsInsideEachSlot_OnThePortraitReferenceCanvas()
        {
            var fraction = TutorialPanelPlacement.MaxPanelHeight / TutorialPanelPlacement.ReferenceHeight;
            Assert.LessOrEqual(fraction, TutorialPanelPlacement.BottomSlot.height + 1e-5f);
            Assert.LessOrEqual(fraction, TutorialPanelPlacement.TopSlot.height + 1e-5f);
        }

        [Test]
        public void ShorterPanel_HugsTheScreenEdgeOfItsSlot_AndTallerOnesAreClamped()
        {
            var small = 200f / TutorialPanelPlacement.ReferenceHeight;
            var bottom = TutorialPanelPlacement.SlotRect(PanelSlot.Bottom, small);
            var top = TutorialPanelPlacement.SlotRect(PanelSlot.Top, small);
            Assert.AreEqual(TutorialPanelPlacement.BottomEdge, bottom.yMin, 1e-5f);
            Assert.AreEqual(small, bottom.height, 1e-5f);
            Assert.AreEqual(TutorialPanelPlacement.TopEdge, top.yMax, 1e-5f);
            Assert.AreEqual(small, top.height, 1e-5f);
            Assert.LessOrEqual(top.yMax, HudTopStart, "khe trên không che HUD");

            var huge = TutorialPanelPlacement.SlotRect(PanelSlot.Bottom, 0.9f);
            Assert.AreEqual(TutorialPanelPlacement.MaxHeightFraction, huge.height, 1e-5f, "khung cao quá bị kẹp, không tràn sang khe kia");
        }

        [Test]
        public void ShorterPanel_LeavesRoomForTheCat_ThatAFullSlotWouldCover()
        {
            var small = 200f / TutorialPanelPlacement.ReferenceHeight;
            var cat = new Rect(0.4f, TutorialPanelPlacement.BottomEdge + small + 0.005f, 0.2f, 0.06f);
            Assert.Greater(TutorialPanelPlacement.Cost(PanelSlot.Bottom, cat, null), 0f, "khe đầy đủ chạm mèo");
            Assert.AreEqual(0f, TutorialPanelPlacement.Cost(PanelSlot.Bottom, cat, null, small), "khung thấp thì không chạm");
            Assert.AreEqual(PanelSlot.Bottom, TutorialPanelPlacement.Choose(PanelSlot.Bottom, cat, null, small));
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
            var glow = new Rect(0.2f, 0.08f, 0.6f, 0.08f);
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
            var both = new Rect(0f, TutorialPanelPlacement.BottomEdge, 1f, TutorialPanelPlacement.TopEdge - TutorialPanelPlacement.BottomEdge);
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
