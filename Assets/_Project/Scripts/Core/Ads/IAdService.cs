using System;

namespace Poinpy.Core
{
    public interface IAdService
    {
        bool IsShowing { get; }

        bool IsRewardedReady { get; }

        void LoadRewarded();

        void ShowRewarded(Action onRewarded, Action onFailed);

        bool IsInterstitialReady { get; }

        void LoadInterstitial();

        void ShowInterstitial(Action onClosed);
    }
}
