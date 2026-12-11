namespace Poinpy.Core
{
    /// <summary>
    /// Chọn dịch vụ quảng cáo: build thiết bị có <c>POINPY_ADMOB</c> → AdMob thật; còn lại (Editor, test, define tắt) → <see cref="MockAdService"/>.
    /// </summary>
    public static class AdServiceFactory
    {
        public static IAdService Resolve(MockAdService mock)
        {
#if POINPY_ADMOB && !UNITY_EDITOR
            return AdMobAdService.Instance;
#else
            return mock;
#endif
        }
    }
}
