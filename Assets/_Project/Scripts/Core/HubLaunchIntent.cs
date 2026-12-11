namespace Poinpy.Core
{
    /// <summary>Static handoff: scene Tutorial → Hub báo "mở thẳng màn Tutorial Hub".</summary>
    public static class HubLaunchIntent
    {
        public static bool OpenTutorialHub { get; private set; }

        public static void RequestTutorialHub() => OpenTutorialHub = true;

        /// <summary>Đọc rồi xoá cờ.</summary>
        public static bool ConsumeTutorialHub()
        {
            var had = OpenTutorialHub;
            OpenTutorialHub = false;
            return had;
        }

        public static void Clear() => OpenTutorialHub = false;
    }
}
