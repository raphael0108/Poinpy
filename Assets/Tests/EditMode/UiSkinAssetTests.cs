using System;
using NUnit.Framework;
using Poinpy.UI;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Asset <c>UiSkin</c> đã dựng (menu Poinpy/Art/Build UI Skin) phải đủ sprite, có 9-slice, nút đủ 3 trạng thái.</summary>
    public class UiSkinAssetTests
    {
        private static readonly UiSkinSlot[] Sliced =
        {
            UiSkinSlot.Flat, UiSkinSlot.Popup, UiSkinSlot.Card, UiSkinSlot.Pill, UiSkinSlot.Bar, UiSkinSlot.BarFill,
            UiSkinSlot.SliderTrack, UiSkinSlot.SliderFill, UiSkinSlot.SwitchOn, UiSkinSlot.SwitchOff,
        };

        private static UiSkin Load()
        {
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(UiSkin.AssetPath);
            Assert.IsNotNull(skin, $"Thiếu {UiSkin.AssetPath} – chạy Poinpy/Art/Build UI Skin");
            return skin;
        }

        [Test]
        public void Skin_IsComplete()
        {
            var missing = Load().MissingEntries();
            Assert.IsEmpty(missing, "UiSkin thiếu: " + string.Join(", ", missing));
        }

        [Test]
        public void Skin_IsLoadableFromResources_ForRuntimeReskin()
        {
            Assert.IsNotNull(Resources.Load<UiSkin>(UiSkin.ResourceName));
        }

        [Test]
        public void SlicedSprites_HaveNonZeroBorders()
        {
            var skin = Load();
            foreach (var slot in Sliced)
            {
                var sprite = skin.Get(slot);
                Assert.IsNotNull(sprite, slot.ToString());
                Assert.Greater(sprite.border.x, 0f, $"{slot} chưa có border");
                Assert.Greater(sprite.border.y, 0f, $"{slot} chưa có border");
            }
        }

        [Test]
        public void EveryButton_HasThreeDistinctStates_WithBorders()
        {
            var skin = Load();
            foreach (UiButtonShape shape in Enum.GetValues(typeof(UiButtonShape)))
            foreach (UiButtonStyle style in Enum.GetValues(typeof(UiButtonStyle)))
            {
                var b = skin.Buttons(style, shape);
                Assert.IsTrue(b.IsComplete, $"{shape}/{style}");
                Assert.AreNotSame(b.normal, b.pressed);
                Assert.AreNotSame(b.normal, b.disabled);
                Assert.AreNotSame(b.pressed, b.disabled);
                Assert.Greater(b.normal.border.x, 0f);
                Assert.AreEqual(b.normal.border, b.pressed.border);
                Assert.AreEqual(b.normal.border, b.disabled.border);
            }
        }

        [Test]
        public void Sprites_AreOneToOneWithCanvas_AndSmooth()
        {
            var skin = Load();
            var sprite = skin.Get(UiSkinSlot.Popup);
            Assert.AreEqual(100f, sprite.pixelsPerUnit, "1 px sprite = 1 đơn vị canvas để viền/độ lún đo bằng px");
            Assert.AreEqual(FilterMode.Bilinear, sprite.texture.filterMode, "Q2: nét mượt");
        }
    }
}
