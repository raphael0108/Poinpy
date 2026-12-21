using System;
using UnityEngine;

namespace Poinpy.Core
{
    public static class TimeScaleService
    {
        private static float baseFixedDeltaTime = 0.02f;
        private static float slowMo = 1f;
        private static bool paused;
        private static bool held;
        private static HitStopTimer hitStop;
        private static HitStopTimer prompt;
        private static float promptScale = 1f;
        private static bool promptApplied;
        private static HitStopDriver driver;
        private static bool hitStopApplied;

        public static float SlowMo => slowMo;
        public static bool Paused => paused;
        public static bool Held => held;

        public static event Action<bool> PausedChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            baseFixedDeltaTime = Time.fixedDeltaTime > 0f ? Time.fixedDeltaTime : 0.02f;
            slowMo = 1f;
            paused = false;
            held = false;
            hitStop.Clear();
            hitStopApplied = false;
            prompt.Clear();
            promptApplied = false;
            driver = null;
        }

        public static void SetSlowMo(float scale)
        {
            slowMo = Mathf.Clamp(scale, 0.01f, 1f);
            Apply();
        }

        public static void ClearSlowMo() => SetSlowMo(1f);

        public static bool HitStopActive => hitStop.IsActive(Time.unscaledTimeAsDouble);

        public static void HitStop(float seconds)
        {
            if (seconds <= 0f) return;
            EnsureDriver();
            hitStop.Begin(Time.unscaledTimeAsDouble, seconds);
            Apply();
        }

        public static bool PromptActive => prompt.IsActive(Time.unscaledTimeAsDouble);

        public static void BeginPrompt(float scale, float seconds)
        {
            if (seconds <= 0f) return;
            EnsureDriver();
            prompt.Clear();
            prompt.Begin(Time.unscaledTimeAsDouble, seconds);
            promptScale = Mathf.Max(0f, scale);
            Apply();
        }

        public static void ClearPrompt()
        {
            prompt.Clear();
            Apply();
        }

        public static void ClearHitStop()
        {
            hitStop.Clear();
            Apply();
        }

        internal static void Tick()
        {
            if ((hitStopApplied && !HitStopActive) || (promptApplied && !PromptActive)) Apply();
        }

        public static void SetHold(bool value)
        {
            if (held == value) return;
            held = value;
            Apply();
        }

        public static void SetPaused(bool value)
        {
            var changed = paused != value;
            paused = value;
            Apply();
            if (changed) PausedChanged?.Invoke(value);
        }

        private static void Apply()
        {
            hitStopApplied = HitStopActive;
            promptApplied = PromptActive;
            Time.timeScale = ResolvedScale();
            Time.fixedDeltaTime = baseFixedDeltaTime * slowMo;
        }

        private static float ResolvedScale() =>
            TimeScaleRules.Resolve(paused, held, HitStopActive, FeelConfig.Current.hitStopTimeScale, PromptActive, promptScale, slowMo);

        private static void EnsureDriver()
        {
            if (driver != null || !Application.isPlaying) return;
            var go = new GameObject("[HitStopDriver]") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            driver = go.AddComponent<HitStopDriver>();
        }

        private sealed class HitStopDriver : MonoBehaviour
        {
            private void Update() => Tick();
        }
    }
}
