using Poinpy.Editor.Art;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Poinpy.Editor.Build
{
    public static class UiRebuild
    {
        [MenuItem("Poinpy/Build/Rebuild All UI", priority = 26)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!EditorUtility.DisplayDialog("Poinpy – Rebuild All UI",
                    "Sẽ dựng lại UI kit và ghi đè scene Hub, Tutorial, UI trong Game và UiKitPreview.", "Dựng lại", "Huỷ"))
                return;
            RebuildBatch();
        }

        public static void RebuildBatch()
        {
            UiSkinBuilder.Build();
            HubSceneBuilder.Build();
            GameUiBuilder.ApplyToGameScene();
            TutorialSceneBuilder.Build();
            UiKitPreviewBuilder.Build();
            Debug.Log("[Poinpy] Đã dựng lại UI kit + Hub + Game UI + Tutorial + UiKitPreview.");
        }
    }
}
