using Poinpy.Core;
using UnityEditor;

namespace Poinpy.Editor.DebugTools
{
    /// <summary>Menu <c>Poinpy/Debug/Ad Mode/...</c>: chọn cách <see cref="MockAdService"/> phản hồi (lưu ở EditorPrefs, có dấu tick).</summary>
    internal static class AdDebugMenu
    {
        private const string Root = "Poinpy/Debug/Ad Mode/";

        [MenuItem(Root + "Always succeed")] private static void Succeed() => MockAdService.Mode = MockAdMode.AlwaysSucceed;
        [MenuItem(Root + "Always fail")] private static void Fail() => MockAdService.Mode = MockAdMode.AlwaysFail;
        [MenuItem(Root + "Not ready")] private static void NotReady() => MockAdService.Mode = MockAdMode.NotReady;
        [MenuItem(Root + "Close early (no reward)")] private static void CloseEarly() => MockAdService.Mode = MockAdMode.CloseEarly;
        [MenuItem(Root + "Delay 3s")] private static void Delay() => MockAdService.Mode = MockAdMode.Delay3s;

        [MenuItem(Root + "Always succeed", true)] private static bool SucceedCheck() => Tick(Root + "Always succeed", MockAdMode.AlwaysSucceed);
        [MenuItem(Root + "Always fail", true)] private static bool FailCheck() => Tick(Root + "Always fail", MockAdMode.AlwaysFail);
        [MenuItem(Root + "Not ready", true)] private static bool NotReadyCheck() => Tick(Root + "Not ready", MockAdMode.NotReady);
        [MenuItem(Root + "Close early (no reward)", true)] private static bool CloseCheck() => Tick(Root + "Close early (no reward)", MockAdMode.CloseEarly);
        [MenuItem(Root + "Delay 3s", true)] private static bool DelayCheck() => Tick(Root + "Delay 3s", MockAdMode.Delay3s);

        private static bool Tick(string path, MockAdMode mode)
        {
            Menu.SetChecked(path, MockAdService.Mode == mode);
            return true;
        }
    }
}
