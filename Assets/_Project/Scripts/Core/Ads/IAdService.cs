using System;

namespace Poinpy.Core
{
    /// <summary>
    /// Dịch vụ quảng cáo (Rewarded + Interstitial). Bản thật = <c>AdMobAdService</c> (sau define <c>POINPY_ADMOB</c>), Editor/test = <see cref="MockAdService"/>;
    /// <see cref="AdServiceFactory"/> chọn. Nơi gọi không biết đang dùng bản nào.
    /// Hiện chỉ Rewarded được dùng (Hồi sinh + hết giờ Speed Rush); Interstitial có sẵn nhưng chưa có vị trí nào dùng.
    /// </summary>
    public interface IAdService
    {
        /// <summary>Đang có quảng cáo (toàn màn hình) trên màn.</summary>
        bool IsShowing { get; }

        bool IsRewardedReady { get; }

        /// <summary>Tải trước quảng cáo có thưởng. Gọi lại khi đang tải / đã sẵn sàng thì bỏ qua.</summary>
        void LoadRewarded();

        /// <summary>Hiện quảng cáo có thưởng; đúng MỘT trong hai callback được gọi.</summary>
        /// <param name="onRewarded">Xem đủ, nhận thưởng.</param>
        /// <param name="onFailed">Chưa sẵn sàng, lỗi, hoặc đóng giữa chừng (không thưởng).</param>
        void ShowRewarded(Action onRewarded, Action onFailed);

        bool IsInterstitialReady { get; }

        void LoadInterstitial();

        /// <summary>Hiện quảng cáo xen kẽ; <paramref name="onClosed"/> luôn được gọi (kể cả khi chưa sẵn sàng/lỗi) để luồng game đi tiếp.</summary>
        void ShowInterstitial(Action onClosed);
    }
}
