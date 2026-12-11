#if POINPY_ADMOB
// CHƯA biên dịch thử: file này chỉ được biên dịch sau khi import Google Mobile Ads Unity plugin và bật define POINPY_ADMOB.
// Khi bật lần đầu, đối chiếu API với phiên bản plugin đã cài (tên sự kiện/overload có thể khác giữa các bản).
using System;
using GoogleMobileAds.Api;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>Adapter AdMob (Rewarded + Interstitial). ID lấy từ <see cref="AdConfig"/>. Tải trước, tải lại sau mỗi lần dùng / lỗi.</summary>
    public sealed class AdMobAdService : IAdService
    {
        private static AdMobAdService instance;
        public static AdMobAdService Instance => instance ?? (instance = new AdMobAdService());

        private RewardedAd rewarded;
        private InterstitialAd interstitial;
        private bool initialized;
        private bool loadingRewarded;
        private bool loadingInterstitial;

        public bool IsShowing { get; private set; }
        public bool IsRewardedReady => initialized && rewarded != null && rewarded.CanShowAd();
        public bool IsInterstitialReady => initialized && interstitial != null && interstitial.CanShowAd();

        private AdMobAdService()
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            // TODO: hỏi đồng ý UMP/GDPR (ConsentInformation) TRƯỚC khi khởi tạo SDK ở EEA/UK.
            MobileAds.Initialize(_ =>
            {
                initialized = true;
                LoadRewarded();
                LoadInterstitial();
            });
        }

        public void LoadRewarded()
        {
            var id = AdConfig.Current.RewardedUnitId;
            if (!initialized || loadingRewarded || IsRewardedReady || string.IsNullOrEmpty(id)) return;
            loadingRewarded = true;
            RewardedAd.Load(id, new AdRequest(), (ad, error) =>
            {
                loadingRewarded = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[Ads] Rewarded load failed: {error?.GetMessage()}");
                    return;
                }
                rewarded = ad;
            });
        }

        public void ShowRewarded(Action onRewarded, Action onFailed)
        {
            if (IsShowing || !IsRewardedReady)
            {
                LoadRewarded();
                onFailed?.Invoke();
                return;
            }
            var ad = rewarded;
            rewarded = null;
            var earned = false;
            IsShowing = true;
            ad.OnAdFullScreenContentClosed += () =>
            {
                IsShowing = false;
                ad.Destroy();
                LoadRewarded();
                if (earned) onRewarded?.Invoke(); else onFailed?.Invoke(); // đóng giữa chừng → không thưởng
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                IsShowing = false;
                ad.Destroy();
                LoadRewarded();
                Debug.LogWarning($"[Ads] Rewarded show failed: {error?.GetMessage()}");
                onFailed?.Invoke();
            };
            ad.Show(_ => earned = true);
        }

        public void LoadInterstitial()
        {
            var id = AdConfig.Current.InterstitialUnitId;
            if (!initialized || loadingInterstitial || IsInterstitialReady || string.IsNullOrEmpty(id)) return;
            loadingInterstitial = true;
            InterstitialAd.Load(id, new AdRequest(), (ad, error) =>
            {
                loadingInterstitial = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[Ads] Interstitial load failed: {error?.GetMessage()}");
                    return;
                }
                interstitial = ad;
            });
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (IsShowing || !IsInterstitialReady)
            {
                LoadInterstitial();
                onClosed?.Invoke();
                return;
            }
            var ad = interstitial;
            interstitial = null;
            IsShowing = true;
            ad.OnAdFullScreenContentClosed += () =>
            {
                IsShowing = false;
                ad.Destroy();
                LoadInterstitial();
                onClosed?.Invoke();
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                IsShowing = false;
                ad.Destroy();
                LoadInterstitial();
                onClosed?.Invoke();
            };
            ad.Show();
        }
    }
}
#endif
