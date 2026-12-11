using System;
using System.Collections;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Poinpy.Core
{
    /// <summary>Chế độ giả lập của <see cref="MockAdService"/> (chọn qua menu <c>Poinpy/Debug/Ad Mode</c>).</summary>
    public enum MockAdMode
    {
        AlwaysSucceed,
        AlwaysFail,
        NotReady,
        CloseEarly,
        Delay3s,
    }

    /// <summary>
    /// Quảng cáo giả cho Editor/test: hiện panel "Đang xem video" rồi trả kết quả theo <see cref="Mode"/>.
    /// Chế độ lưu ở EditorPrefs (sống qua domain reload) – test phải khôi phục sau khi đổi.
    /// </summary>
    public class MockAdService : MonoBehaviour, IAdService
    {
        public const float DelaySeconds = 3f;
        private const string ModePrefKey = "Poinpy.MockAdMode";

#if !UNITY_EDITOR
        private static MockAdMode runtimeMode;
#endif

        [SerializeField] private GameObject panel;
        [SerializeField] private float watchSeconds = 1.5f;

        public static MockAdMode Mode
        {
#if UNITY_EDITOR
            get => (MockAdMode)EditorPrefs.GetInt(ModePrefKey, (int)MockAdMode.AlwaysSucceed);
            set => EditorPrefs.SetInt(ModePrefKey, (int)value);
#else
            get => runtimeMode;
            set => runtimeMode = value;
#endif
        }

        public bool IsShowing { get; private set; }
        public bool IsRewardedReady => Mode != MockAdMode.NotReady;
        public bool IsInterstitialReady => Mode != MockAdMode.NotReady;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }

        public void LoadRewarded() { }

        public void LoadInterstitial() { }

        public void ShowRewarded(Action onRewarded, Action onFailed)
        {
            if (IsShowing || !IsRewardedReady)
            {
                onFailed?.Invoke();
                return;
            }
            switch (Mode)
            {
                case MockAdMode.AlwaysFail:
                    onFailed?.Invoke();
                    break;
                case MockAdMode.CloseEarly:
                    StartCoroutine(Watch(watchSeconds * 0.5f, null, onFailed));
                    break;
                case MockAdMode.Delay3s:
                    StartCoroutine(Watch(DelaySeconds, onRewarded, onFailed));
                    break;
                default:
                    StartCoroutine(Watch(watchSeconds, onRewarded, onFailed));
                    break;
            }
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (IsShowing || !IsInterstitialReady || Mode == MockAdMode.AlwaysFail)
            {
                onClosed?.Invoke();
                return;
            }
            StartCoroutine(Watch(watchSeconds, onClosed, onClosed));
        }

        /// <summary>Hiện panel <paramref name="seconds"/> giây thời gian thật rồi gọi <paramref name="onDone"/> (hoặc <paramref name="onClosedEarly"/> nếu onDone null).</summary>
        private IEnumerator Watch(float seconds, Action onDone, Action onClosedEarly)
        {
            IsShowing = true;
            if (panel != null) panel.SetActive(true);
            yield return new WaitForSecondsRealtime(seconds);
            if (panel != null) panel.SetActive(false);
            IsShowing = false;
            (onDone ?? onClosedEarly)?.Invoke();
        }

        private void OnDisable()
        {
            IsShowing = false;
            if (panel != null) panel.SetActive(false);
        }
    }
}
