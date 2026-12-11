using NUnit.Framework;
using Poinpy.Editor.Art;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Collider player tính từ vùng pixel đặc.</summary>
    public class OpaqueBoundsTests
    {
        private const int W = 8;

        private static Color32[] Blank(int w, int h) => new Color32[w * h];

        private static void Fill(Color32[] px, int w, int x0, int y0, int x1, int y1, byte a = 255)
        {
            for (var y = y0; y <= y1; y++)
            for (var x = x0; x <= x1; x++)
                px[y * w + x] = new Color32(255, 255, 255, a);
        }

        [Test]
        public void TryCompute_FindsSolidRect()
        {
            var px = Blank(W, W);
            Fill(px, W, 2, 1, 5, 6);
            Assert.IsTrue(OpaqueBounds.TryCompute(px, W, new RectInt(0, 0, W, W), 128, out var b));
            Assert.AreEqual(new RectInt(2, 1, 4, 6), b);
        }

        [Test]
        public void TryCompute_IgnoresSemiTransparentPixels()
        {
            var px = Blank(W, W);
            Fill(px, W, 3, 2, 4, 4);
            Fill(px, W, 0, 0, 7, 0, 60); // bóng mờ dưới chân
            Assert.IsTrue(OpaqueBounds.TryCompute(px, W, new RectInt(0, 0, W, W), 128, out var b));
            Assert.AreEqual(2, b.yMin);
        }

        [Test]
        public void TryCompute_OnlyLooksInsideFrameRect()
        {
            var px = Blank(16, 8);
            Fill(px, 16, 1, 1, 2, 2);   // frame 0
            Fill(px, 16, 9, 3, 14, 7);  // frame 1
            Assert.IsTrue(OpaqueBounds.TryCompute(px, 16, new RectInt(8, 0, 8, 8), 128, out var b));
            Assert.AreEqual(new RectInt(9, 3, 6, 5), b);
        }

        [Test]
        public void TryCompute_EmptyFrame_ReturnsFalse()
        {
            Assert.IsFalse(OpaqueBounds.TryCompute(Blank(W, W), W, new RectInt(0, 0, W, W), 128, out _));
        }

        [Test]
        public void ToLocalUnits_BottomCenterPivot()
        {
            // Frame 144px, PPU 76, pivot Bottom Center (72, 0); thân đặc x 50..93, y 4..99.
            var frame = new RectInt(144, 0, 144, 144);
            var solid = new RectInt(144 + 50, 4, 44, 96);
            var r = OpaqueBounds.ToLocalUnits(solid, frame, new Vector2(72f, 0f), 76f);
            Assert.AreEqual(4f / 76f, r.yMin, 1e-5f, "đáy collider = đáy pixel đặc");
            Assert.AreEqual((50f + 22f - 72f) / 76f, r.center.x, 1e-5f, "tâm ngang giữa thân");
            Assert.AreEqual(96f / 76f, r.height, 1e-5f);
            Assert.AreEqual(44f / 76f, r.width, 1e-5f);
        }
    }
}
