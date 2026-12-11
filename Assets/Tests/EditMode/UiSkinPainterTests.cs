using System;
using NUnit.Framework;
using Poinpy.Editor.Art;
using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Tests
{
    public class UiSkinPainterTests
    {
        private static Color Pixel(UiPaintCanvas canvas, int x, int y) => canvas.Pixels[y * canvas.Width + x];

        [Test]
        public void SlicedPieces_HaveBorders_ThatFitInsideTheSprite()
        {
            var pieces = new[]
            {
                UiSkinPainter.Popup(), UiSkinPainter.Card(), UiSkinPainter.Pill(), UiSkinPainter.Track(48), UiSkinPainter.Track(32),
                UiSkinPainter.Fill(40, Color.red), UiSkinPainter.Switch(true), UiSkinPainter.Switch(false),
            };
            foreach (var canvas in pieces)
            {
                Assert.Greater(canvas.Border.x, 0f);
                Assert.Greater(canvas.Border.y, 0f);
                Assert.LessOrEqual(canvas.Border.x + canvas.Border.z, canvas.Width, "viền ngang lớn hơn sprite");
                Assert.LessOrEqual(canvas.Border.y + canvas.Border.w, canvas.Height, "viền dọc lớn hơn sprite");
            }
        }

        [Test]
        public void EveryButton_HasBorders_AndAllThreeStatesShareTheSameSize()
        {
            foreach (UiButtonShape shape in Enum.GetValues(typeof(UiButtonShape)))
            foreach (UiButtonStyle style in Enum.GetValues(typeof(UiButtonStyle)))
            {
                var normal = UiSkinPainter.Button(shape, style, UiButtonState.Normal);
                var pressed = UiSkinPainter.Button(shape, style, UiButtonState.Pressed);
                var disabled = UiSkinPainter.Button(shape, style, UiButtonState.Disabled);
                Assert.Greater(normal.Border.x, 0f);
                Assert.AreEqual(normal.Width, pressed.Width);
                Assert.AreEqual(normal.Height, disabled.Height);
                Assert.AreEqual(normal.Border, pressed.Border);
            }
        }

        [Test]
        public void PressedButton_SinksByPressDepth_AndNormalFillsToTheTop()
        {
            var normal = UiSkinPainter.Button(UiButtonShape.Large, UiButtonStyle.Orange, UiButtonState.Normal);
            var pressed = UiSkinPainter.Button(UiButtonShape.Large, UiButtonStyle.Orange, UiButtonState.Pressed);
            var mid = normal.Width / 2;
            Assert.Greater(Pixel(normal, mid, normal.Height - 1).a, 0.9f, "Normal phải chạm mép trên");
            for (var i = 1; i <= UiSkinPainter.PressDepth; i++)
                Assert.Less(Pixel(pressed, mid, pressed.Height - i).a, 0.01f, $"Pressed phải trống {UiSkinPainter.PressDepth}px trên cùng (hàng {i})");
            Assert.Greater(Pixel(pressed, mid, pressed.Height - UiSkinPainter.PressDepth - 1).a, 0.9f);
            Assert.AreEqual(UiSkinPainter.PressDepth, UiButtonFeedback.PressOffset, "độ lún sprite và độ hạ chữ phải khớp");
        }

        [Test]
        public void PressedButton_IsDarkerThanNormal()
        {
            var normal = UiSkinPainter.Button(UiButtonShape.Large, UiButtonStyle.Blue, UiButtonState.Normal);
            var pressed = UiSkinPainter.Button(UiButtonShape.Large, UiButtonStyle.Blue, UiButtonState.Pressed);
            var y = 50;
            Assert.Less(Pixel(pressed, 64, y).grayscale, Pixel(normal, 64, y).grayscale);
        }

        [Test]
        public void PressedButton_IsAtLeast15PercentDarkerThanNormal_ForEveryStyle()
        {
            foreach (UiButtonStyle style in Enum.GetValues(typeof(UiButtonStyle)))
            {
                var normal = UiSkinPainter.Button(UiButtonShape.Large, style, UiButtonState.Normal);
                var pressed = UiSkinPainter.Button(UiButtonShape.Large, style, UiButtonState.Pressed);
                var y = 50;
                Assert.LessOrEqual(Pixel(pressed, 64, y).grayscale, Pixel(normal, 64, y).grayscale * 0.85f, $"{style} Pressed chưa đủ tối");
            }
        }

        [Test]
        public void DisabledButton_IsGray_ForEveryStyle()
        {
            foreach (UiButtonStyle style in Enum.GetValues(typeof(UiButtonStyle)))
            {
                var canvas = UiSkinPainter.Button(UiButtonShape.Large, style, UiButtonState.Disabled);
                Color.RGBToHSV(Pixel(canvas, canvas.Width / 2, 50), out _, out var saturation, out _);
                Assert.Less(saturation, 0.25f, $"{style} Disabled chưa xám");
            }
        }

        [Test]
        public void NearestStyle_MapsLegacyPaletteColors()
        {
            Assert.AreEqual(UiButtonStyle.Orange, UiSkinPainter.NearestStyle(new Color(1f, 0.58f, 0.12f)));
            Assert.AreEqual(UiButtonStyle.Blue, UiSkinPainter.NearestStyle(new Color(0.22f, 0.58f, 0.98f)));
            Assert.AreEqual(UiButtonStyle.Purple, UiSkinPainter.NearestStyle(new Color(0.55f, 0.34f, 0.95f)));
            Assert.AreEqual(UiButtonStyle.Green, UiSkinPainter.NearestStyle(new Color(0.25f, 0.65f, 0.35f)));
            Assert.AreEqual(UiButtonStyle.Gray, UiSkinPainter.NearestStyle(new Color(0.45f, 0.45f, 0.5f)));
        }

        [Test]
        public void Icons_AndKnobs_AreDrawn()
        {
            Assert.Greater(UiSkinPainter.Tick().OpaquePixelCount(), 100);
            Assert.Greater(UiSkinPainter.Cross().OpaquePixelCount(), 100);
            Assert.Greater(UiSkinPainter.Knob(64).OpaquePixelCount(), 1000);
            // Knob tròn: góc trống, tâm đặc.
            var knob = UiSkinPainter.Knob(64);
            Assert.Less(Pixel(knob, 0, 0).a, 0.01f);
            Assert.Greater(Pixel(knob, 32, 32).a, 0.99f);
        }

        [Test]
        public void Popup_HasCreamFrame_AndTransparentCorners()
        {
            var popup = UiSkinPainter.Popup();
            Assert.Less(Pixel(popup, 0, 0).a, 0.01f, "góc ngoài phải trong suốt (bo góc)");
            var edge = Pixel(popup, popup.Width / 2, popup.Height - 5); // dải kem
            Assert.Greater(edge.r, 0.9f);
            Assert.Greater(edge.g, 0.8f);
        }
    }
}
