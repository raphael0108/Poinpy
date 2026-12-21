using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.UI;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    public class WebPointerDprTests
    {
        private static readonly Vector2 Css = new Vector2(450f, 800f);
        private const float OrthoSize = 8f;
        private static readonly Vector2 Anchor = new Vector2(0.5f, 0.35f);
        private static readonly Vector2 DemoDrag = new Vector2(0.45f, 2.2f);

        private static GameBalance Balance => AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);

        private static Vector2 ScreenFor(float dpr) => Css * dpr;

        private static float Ppu(float dpr) => ScreenFor(dpr).y / (2f * OrthoSize);

        private static Vector2 ViewportToCss(Vector2 viewport) => new Vector2(viewport.x * Css.x, (1f - viewport.y) * Css.y);

        [Test]
        public void CssToScreen_ScalesByDpr_AndFlipsY([Values(1f, 2f, 3f)] float dpr)
        {
            var screen = ScreenFor(dpr);
            Assert.AreEqual(new Vector2(0f, 800f * dpr), WebPointerMath.CssToScreen(Vector2.zero, Css, screen));
            Assert.AreEqual(new Vector2(450f * dpr, 0f), WebPointerMath.CssToScreen(Css, Css, screen));
            var p = WebPointerMath.CssToScreen(new Vector2(100f, 200f), Css, screen);
            Assert.AreEqual(100f * dpr, p.x, 0.001f);
            Assert.AreEqual(600f * dpr, p.y, 0.001f);
        }

        [Test]
        public void ScreenToCss_IsInverse([Values(1f, 2f, 3f)] float dpr)
        {
            var screen = ScreenFor(dpr);
            var css = new Vector2(123.4f, 567.8f);
            var back = WebPointerMath.ScreenToCss(WebPointerMath.CssToScreen(css, Css, screen), Css, screen);
            Assert.AreEqual(css.x, back.x, 0.001f);
            Assert.AreEqual(css.y, back.y, 0.001f);
        }

        [Test]
        public void CamPixelsPerUnit_UsesScreenHeight([Values(1f, 2f, 3f)] float dpr)
        {
            var go = new GameObject("cam");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = OrthoSize;
                Assert.AreEqual(Ppu(dpr), AimGeometry.PixelsPerUnit(cam, ScreenFor(dpr).y), 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HandDrag_ThroughWebPointer_GivesDemoDrag([Values(1f, 2f, 3f)] float dpr)
        {
            var screen = ScreenFor(dpr);
            var ppu = Ppu(dpr);
            TutorialOverlay.DragSegment(Anchor, DemoDrag, screen, ppu, out var from, out var to);

            var feed = new QueuedWebPointerFeed();
            var source = new WebGLPointerSource(feed, () => screen);
            var samples = new List<PointerSample>();
            feed.Push(3, PointerPhase.Began, ViewportToCss(from), Css);
            source.GetSamples(samples);
            feed.Push(3, PointerPhase.Moved, ViewportToCss(Vector2.Lerp(from, to, 0.5f)), Css);
            source.GetSamples(samples);
            feed.Push(3, PointerPhase.Ended, ViewportToCss(to), Css);
            source.GetSamples(samples);

            Assert.AreEqual(PointerPhase.Began, samples[0].Phase);
            var last = samples[samples.Count - 1];
            Assert.AreEqual(PointerPhase.Ended, last.Phase);
            var drag = AimGeometry.DragFromFingerDelta(samples[0].ScreenPos, last.ScreenPos, ppu);
            Assert.AreEqual(DemoDrag.x, drag.x, 0.001f, $"DPR {dpr}");
            Assert.AreEqual(DemoDrag.y, drag.y, 0.001f, $"DPR {dpr}");
        }

        [Test]
        public void HandDrag_ReadAsRawCss_ShrinksByDpr([Values(1f, 2f, 3f)] float dpr)
        {
            var screen = ScreenFor(dpr);
            var ppu = Ppu(dpr);
            TutorialOverlay.DragSegment(Anchor, DemoDrag, screen, ppu, out var from, out var to);
            var a = ViewportToCss(from);
            var b = ViewportToCss(to);
            var drag = AimGeometry.DragFromFingerDelta(new Vector2(a.x, Css.y - a.y), new Vector2(b.x, Css.y - b.y), ppu);
            Assert.AreEqual(DemoDrag.magnitude / dpr, drag.magnitude, 0.001f);
        }

        [Test]
        public void MaxDrag_InCssPixels_IsSameAtEveryDpr([Values(1f, 2f, 3f)] float dpr)
        {
            var max = Balance.maxDragDistance;
            var screenPixels = AimGeometry.FingerDelta(new Vector2(0f, max), Ppu(dpr)).magnitude;
            Assert.AreEqual(max * Css.y / (2f * OrthoSize), screenPixels / dpr, 0.01f);
        }

        [Test]
        public void HandSegment_InViewport_IsSameAtEveryDpr([Values(2f, 3f)] float dpr)
        {
            TutorialOverlay.DragSegment(Anchor, DemoDrag, ScreenFor(1f), Ppu(1f), out var from1, out var to1);
            TutorialOverlay.DragSegment(Anchor, DemoDrag, ScreenFor(dpr), Ppu(dpr), out var from, out var to);
            Assert.Less(Vector2.Distance(from1, from), 0.0001f);
            Assert.Less(Vector2.Distance(to1, to), 0.0001f);
        }

        [Test]
        public void Source_EmitsMovedEveryFrameWhileHeld_AndIgnoresUnheldPointers()
        {
            var screen = ScreenFor(2f);
            var feed = new QueuedWebPointerFeed();
            var source = new WebGLPointerSource(feed, () => screen);
            var samples = new List<PointerSample>();

            feed.Push(-1, PointerPhase.Moved, new Vector2(10f, 10f), Css);
            Assert.AreEqual(0, source.GetSamples(samples), "di chuột khi chưa bấm không phải mẫu.");

            feed.Push(-1, PointerPhase.Began, new Vector2(100f, 400f), Css);
            source.GetSamples(samples);
            samples.Clear();
            Assert.AreEqual(1, source.GetSamples(samples));
            Assert.AreEqual(PointerPhase.Moved, samples[0].Phase);
            Assert.AreEqual(new Vector2(200f, 800f), samples[0].ScreenPos);

            samples.Clear();
            feed.Push(-1, PointerPhase.Moved, new Vector2(110f, 450f), Css);
            feed.Push(-1, PointerPhase.Canceled, Vector2.zero, Css);
            source.GetSamples(samples);
            Assert.AreEqual(1, samples.Count);
            Assert.AreEqual(PointerPhase.Canceled, samples[0].Phase);
            Assert.AreEqual(new Vector2(220f, 700f), samples[0].ScreenPos, "huỷ giữ vị trí cuối.");

            samples.Clear();
            Assert.AreEqual(0, source.GetSamples(samples));
        }
    }
}
