namespace Poinpy.Core
{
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
