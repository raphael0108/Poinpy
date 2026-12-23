using System;
using System.Collections;
using System.Collections.Generic;
using Poinpy.Core;
using TMPro;
using UnityEngine;

namespace Poinpy.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class EnemyFirstLineView : MonoBehaviour
    {
        private const float FadeSeconds = 0.3f;
        public const float LowSlotDrop = 0.11f;
        public const float AvoidMargin = 0.01f;

        [SerializeField] private TMP_Text label;

        private readonly Queue<(string Text, Func<Rect?> Focus)> pending = new Queue<(string, Func<Rect?>)>();
        private CanvasGroup group;
        private RectTransform rt;
        private Coroutine running;
        private Func<Rect?> focus;
        private float homeTop = -1f;
        private bool waiting;

        public bool IsShowing => gameObject.activeSelf && !waiting;
        public bool IsWaiting => gameObject.activeSelf && waiting;
        public string CurrentText => label != null && !waiting ? label.text : string.Empty;
        public int PendingCount => pending.Count;
        public float HomeTop => EnsureHome();
        public float CurrentTop => rt != null ? rt.anchorMin.y : EnsureHome();
        public float LowTop => EnsureHome() - LowSlotDrop;

        public void Show(string message, Func<Rect?> focusViewport = null)
        {
            if (string.IsNullOrEmpty(message)) return;
            pending.Enqueue((message, focusViewport));
            if (running != null) return;
            gameObject.SetActive(true);
            running = StartCoroutine(Run());
        }

        private float EnsureHome()
        {
            if (rt == null) rt = (RectTransform)transform;
            if (homeTop < 0f) homeTop = rt.anchorMin.y;
            return homeTop;
        }

        public Rect ViewportRectAt(float top)
        {
            EnsureHome();
            var canvas = GetComponentInParent<Canvas>();
            var root = canvas != null ? (RectTransform)canvas.rootCanvas.transform : null;
            var size = root != null && root.rect.width > 0f && root.rect.height > 0f ? root.rect.size : new Vector2(1080f, 1920f);
            var w = rt.rect.width / size.x;
            var h = rt.rect.height / size.y;
            return new Rect(rt.anchorMin.x - w * rt.pivot.x, top - h, w, h);
        }

        public static float ChooseTop(float current, IReadOnlyList<float> slots, Func<float, Rect> rectAt, Rect? avoid, float margin)
        {
            if (!avoid.HasValue || slots == null || slots.Count == 0) return current;
            var a = avoid.Value;
            var padded = new Rect(a.xMin - margin, a.yMin - margin, a.width + 2f * margin, a.height + 2f * margin);
            if (!rectAt(current).Overlaps(padded)) return current;
            foreach (var top in slots)
                if (!rectAt(top).Overlaps(padded)) return top;
            return current;
        }

        private void PlaceAt(float top)
        {
            var a = rt.anchorMin;
            if (Mathf.Approximately(a.y, top)) return;
            rt.anchorMin = new Vector2(rt.anchorMin.x, top);
            rt.anchorMax = new Vector2(rt.anchorMax.x, top);
        }

        private void Avoid()
        {
            if (focus == null) return;
            var slots = new[] { HomeTop, LowTop };
            PlaceAt(ChooseTop(CurrentTop, slots, ViewportRectAt, focus(), AvoidMargin));
        }

        private void LateUpdate()
        {
            if (!waiting) Avoid();
        }

        private IEnumerator Run()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            EnsureHome();
            while (pending.Count > 0)
            {
                var next = pending.Dequeue();
                waiting = true;
                group.alpha = 0f;
                while (StageGoalBanner.Blocking) yield return null;
                waiting = false;
                label.text = next.Text;
                focus = next.Focus;
                PlaceAt(HomeTop);
                Avoid();
                group.alpha = 1f;
                var hold = FeelConfig.Current.enemyFirstLineSeconds;
                var t = 0f;
                while (t < hold) { t += Time.unscaledDeltaTime; yield return null; }
                t = 0f;
                while (t < FadeSeconds) { t += Time.unscaledDeltaTime; group.alpha = 1f - t / FadeSeconds; yield return null; }
            }
            running = null;
            focus = null;
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            running = null;
            focus = null;
            waiting = false;
            pending.Clear();
            if (rt != null && homeTop >= 0f) PlaceAt(homeTop);
        }
    }
}
