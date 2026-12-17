using System.Reflection;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Tests
{
    /// <summary>Chặn trần delta thời gian thật (chuyển tab) và LegendaryFx trả Stage về đúng vị trí gốc.</summary>
    public class FrameTimeAndLegendaryFxTests
    {
        [Test]
        public void Clamp_CapsHugeFrame_AndKeepsNormalFrame()
        {
            Assert.AreEqual(0.1f, FrameTime.Clamp(45f, 0.1f), 1e-6f, "chuyển tab 45s chỉ tính một frame tối đa");
            Assert.AreEqual(0.016f, FrameTime.Clamp(0.016f, 0.1f), 1e-6f);
            Assert.AreEqual(0f, FrameTime.Clamp(-1f, 0.1f), 1e-6f);
        }

        [Test]
        public void SpeedRushTimer_DoesNotLoseTime_WhenTabWasHidden()
        {
            var timer = new Poinpy.Run.StageTimer(90f);
            timer.Tick(FrameTime.Clamp(60f, Time.maximumDeltaTime));
            Assert.Greater(timer.Remaining, 89f);
        }

        [Test]
        public void Stop_ReturnsStageToItsOriginalPosition()
        {
            var root = new GameObject("fx", typeof(RectTransform));
            var stage = new GameObject("stage", typeof(RectTransform)).GetComponent<RectTransform>();
            stage.SetParent(root.transform, false);
            stage.anchoredPosition = new Vector2(0f, -133f);
            try
            {
                var fx = root.AddComponent<LegendaryFx>();
                Set(fx, "rays", NewChild<CanvasGroup>(root, "rays"));
                Set(fx, "raysRoot", NewChild<RectTransform>(root, "raysRoot"));
                Set(fx, "flash", NewChild<Image>(root, "flash"));
                Set(fx, "shakeTarget", stage);
                Set(fx, "stars", new RectTransform[0]);
                Set(fx, "title", NewChild<TextMeshProUGUI>(root, "title"));

                fx.BeginBuild();
                stage.anchoredPosition += new Vector2(9f, 5f); // giả lập đang rung dở
                fx.Stop();
                Assert.AreEqual(new Vector2(0f, -133f), stage.anchoredPosition);

                stage.anchoredPosition += new Vector2(-7f, 3f);
                fx.Settle();
                Assert.AreEqual(new Vector2(0f, -133f), stage.anchoredPosition);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static T NewChild<T>(GameObject parent, string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            return typeof(T) == typeof(RectTransform) ? (T)(Component)go.transform : go.AddComponent<T>();
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    }
}
