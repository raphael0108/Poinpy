using Poinpy.Core;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Poinpy.Editor.Setup
{
    /// <summary>
    /// Bấm Play ở bất kỳ scene nào → chạy từ Boot (để có Bootstrap/SaveSystem), rồi <see cref="Bootstrap"/>
    /// nạp lại scene đang mở. Dừng Play thì Unity tự trả về scene đang chỉnh sửa. Bật/tắt: menu Poinpy/Play From Boot.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayFromBoot
    {
        private const string MenuPath = "Poinpy/Play From Boot";
        private const string EnabledPrefKey = "Poinpy.PlayFromBoot.Enabled";

        static PlayFromBoot()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.delayCall += Apply;
        }

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(EnabledPrefKey, true);
            set => EditorPrefs.SetBool(EnabledPrefKey, value);
        }

        [MenuItem(MenuPath, priority = 0)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            Apply();
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        private static void Apply()
        {
            if (!Enabled)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            // null nếu Boot.unity chưa có (chưa chạy Poinpy/Setup/Build Scenes) → Play bình thường.
            EditorSceneManager.playModeStartScene =
                AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneLoader.GetScenePath(SceneId.Boot));
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            switch (state)
            {
                case PlayModeStateChange.ExitingEditMode:
                    Apply();
                    SessionState.SetString(Bootstrap.EditorReturnSceneKey,
                        Enabled ? EditorSceneManager.GetActiveScene().path : string.Empty);
                    break;
                case PlayModeStateChange.EnteredEditMode:
                    SessionState.EraseString(Bootstrap.EditorReturnSceneKey);
                    break;
            }
        }
    }
}
