using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Cấu hình quảng cáo (asset <c>Data/Resources/AdConfig.asset</c>, tạo bằng menu <c>Poinpy/Build/Ad Config</c>).
    /// Mặc định dùng ID TEST chính thức của Google. Khi phát hành: bỏ chọn <see cref="useTestIds"/> và điền 3 ô "ID thật" bên dưới
    /// (lấy từ bảng AdMob) – ID thật để trống thì build phát hành KHÔNG có quảng cáo (không bao giờ tự rơi về ID test).
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Ad Config", fileName = "AdConfig")]
    public class AdConfig : ScriptableObject
    {
        // Nguồn: Google AdMob "Test ads" (Android). Kiểm lại tài liệu Google khi cài SDK.
        public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917";
        public const string TestInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712";

        [Header("ID test (Google) – chỉ đọc, không sửa")]
        [SerializeField] private string testAppIdAndroid = TestAndroidAppId;
        [SerializeField] private string testRewardedAndroid = TestRewardedAndroid;
        [SerializeField] private string testInterstitialAndroid = TestInterstitialAndroid;

        [Header("ID thật (điền từ bảng AdMob; để trống = chưa có)")]
        [SerializeField] private bool useTestIds = true;
        [Tooltip("App ID dạng ca-app-pub-XXXXXXXXXXXXXXXX~YYYYYYYYYY. Cũng phải nhập ở Assets > Google Mobile Ads > Settings.")]
        [SerializeField] private string realAppIdAndroid = string.Empty;
        [Tooltip("Ad unit ID Rewarded, dạng ca-app-pub-XXXXXXXXXXXXXXXX/ZZZZZZZZZZ")]
        [SerializeField] private string realRewardedAndroid = string.Empty;
        [Tooltip("Ad unit ID Interstitial.")]
        [SerializeField] private string realInterstitialAndroid = string.Empty;

        private static AdConfig current;

        /// <summary>Asset trong Resources; thiếu asset thì dùng bản mặc định (ID test) để project vẫn chạy.</summary>
        public static AdConfig Current
        {
            get
            {
                if (current != null) return current;
                current = Resources.Load<AdConfig>("AdConfig");
                if (current == null) current = CreateInstance<AdConfig>();
                return current;
            }
        }

        public bool UseTestIds => useTestIds;
        public string AppIdAndroid => Pick(testAppIdAndroid, realAppIdAndroid);
        public string RewardedUnitId => Pick(testRewardedAndroid, realRewardedAndroid);
        public string InterstitialUnitId => Pick(testInterstitialAndroid, realInterstitialAndroid);

        /// <summary>Có ID dùng được cho chế độ hiện tại (ID thật còn trống thì false).</summary>
        public bool HasRewardedId => !string.IsNullOrWhiteSpace(RewardedUnitId);

        private string Pick(string test, string real) => useTestIds ? test : (real ?? string.Empty).Trim();
    }
}
