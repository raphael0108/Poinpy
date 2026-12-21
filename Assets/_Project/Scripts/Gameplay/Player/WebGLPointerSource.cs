using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Poinpy.Gameplay
{
    public interface IWebPointerFeed
    {
        bool Attach();
        int Drain(float[] buffer, int maxFloats);
    }

    public class BrowserPointerFeed : IWebPointerFeed
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int PoinpyPointer_Attach();
        [DllImport("__Internal")] private static extern int PoinpyPointer_Drain(float[] buffer, int maxFloats);
        [DllImport("__Internal")] private static extern void PoinpyPointer_Info(float[] buffer);

        public bool Attach() => PoinpyPointer_Attach() != 0;
        public int Drain(float[] buffer, int maxFloats) => PoinpyPointer_Drain(buffer, maxFloats);

        public static string DescribeDisplay()
        {
            var info = new float[5];
            PoinpyPointer_Info(info);
            return $"Screen={Screen.width}x{Screen.height} canvasCss={info[0]:0.#}x{info[1]:0.#} canvas={info[2]:0}x{info[3]:0} dpr={info[4]:0.###}";
        }
#else
        public bool Attach() => false;
        public int Drain(float[] buffer, int maxFloats) => 0;
        public static string DescribeDisplay() => $"Screen={Screen.width}x{Screen.height} (không phải WebGL build)";
#endif
    }

    public class QueuedWebPointerFeed : IWebPointerFeed
    {
        private readonly List<float> queue = new List<float>();

        public bool Attach() => true;

        public void Push(int id, PointerPhase phase, Vector2 css, Vector2 cssSize)
        {
            queue.Add(id);
            queue.Add((int)phase);
            queue.Add(css.x);
            queue.Add(css.y);
            queue.Add(cssSize.x);
            queue.Add(cssSize.y);
        }

        public int Drain(float[] buffer, int maxFloats)
        {
            var n = Mathf.Min(queue.Count, maxFloats - maxFloats % WebGLPointerSource.Stride);
            queue.CopyTo(0, buffer, 0, n);
            queue.RemoveRange(0, n);
            return n / WebGLPointerSource.Stride;
        }
    }

    public class WebGLPointerSource : IPointerSource
    {
        public const int Stride = 6;
        private const int MaxEvents = 128;

        private readonly IWebPointerFeed feed;
        private readonly Func<Vector2> screenSize;
        private readonly float[] raw = new float[Stride * MaxEvents];
        private readonly Dictionary<int, Vector2> held = new Dictionary<int, Vector2>();
        private readonly List<int> heldIds = new List<int>();
        private bool attached;

        public WebGLPointerSource(IWebPointerFeed feed, Func<Vector2> screenSize = null)
        {
            this.feed = feed;
            this.screenSize = screenSize ?? (() => new Vector2(Screen.width, Screen.height));
        }

        public static bool UseInThisBuild => Application.platform == RuntimePlatform.WebGLPlayer;

        public bool DivePressed => LegacyPointerSource.DiveKeyPressed;

        public int GetSamples(List<PointerSample> buffer)
        {
            if (!attached) attached = feed.Attach();
            var start = buffer.Count;
            var size = screenSize();
            int n;
            while ((n = feed.Drain(raw, raw.Length)) > 0)
            {
                for (var i = 0; i < n; i++) Apply(i * Stride, size, buffer);
                if (n < MaxEvents) break;
            }

            if (held.Count > 0 && Debug.isDebugBuild && !Application.isEditor) legacyLast = LegacyPosition;
            heldIds.Clear();
            heldIds.AddRange(held.Keys);
            foreach (var id in heldIds) buffer.Add(new PointerSample(id, PointerPhase.Moved, held[id]));
            return buffer.Count - start;
        }

        private void Apply(int at, Vector2 size, List<PointerSample> buffer)
        {
            var id = (int)raw[at];
            var phase = (PointerPhase)(int)raw[at + 1];
            var pos = WebPointerMath.CssToScreen(new Vector2(raw[at + 2], raw[at + 3]), new Vector2(raw[at + 4], raw[at + 5]), size);
            switch (phase)
            {
                case PointerPhase.Began:
                    held[id] = pos;
                    buffer.Add(new PointerSample(id, PointerPhase.Began, pos));
                    if (Debug.isDebugBuild && !Application.isEditor) LogDown(id, at, pos);
                    break;
                case PointerPhase.Moved:
                    if (held.ContainsKey(id)) held[id] = pos;
                    break;
                default:
                    if (!held.TryGetValue(id, out var last)) break;
                    held.Remove(id);
                    if (Debug.isDebugBuild && !Application.isEditor) LogUp(id, at, pos);
                    buffer.Add(new PointerSample(id, phase, phase == PointerPhase.Canceled ? last : pos));
                    break;
            }
        }

        private Vector2 legacyDown;
        private Vector2 legacyLast;
        private Vector2 downPos;

        private static Vector2 LegacyPosition => Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;

        private void LogUp(int id, int at, Vector2 pos)
        {
            Debug.Log($"[WebPointer] up id={id} css=({raw[at + 2]:0.#},{raw[at + 3]:0.#}) screen=({pos.x:0},{pos.y:0}) " +
                $"dragScreen={(pos - downPos).magnitude:0} unityInputLast=({legacyLast.x:0},{legacyLast.y:0}) dragUnityInput={(legacyLast - legacyDown).magnitude:0}");
        }

        private void LogDown(int id, int at, Vector2 pos)
        {
            var legacy = LegacyPosition;
            legacyDown = legacyLast = legacy;
            downPos = pos;
            Debug.Log($"[WebPointer] down id={id} css=({raw[at + 2]:0.#},{raw[at + 3]:0.#}) screen=({pos.x:0},{pos.y:0}) " +
                $"unityInput=({legacy.x:0},{legacy.y:0}) {BrowserPointerFeed.DescribeDisplay()}");
        }
    }
}
