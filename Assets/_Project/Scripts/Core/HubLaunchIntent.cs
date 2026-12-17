namespace Poinpy.Core
{
    public static class HubLaunchIntent
    {
        public static bool OpenTutorialHub { get; private set; }

        public static void RequestTutorialHub() => OpenTutorialHub = true;

        public static bool ConsumeTutorialHub()
        {
            var had = OpenTutorialHub;
            OpenTutorialHub = false;
            return had;
        }

        public static void Clear() => OpenTutorialHub = false;
    }
}
