using System.IO;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>Ép reimport toàn bộ PNG trong Assets/Art/Poinpy (qua PoinpyAssetPostprocessor) rồi cắt dải.</summary>
    public static class ReapplyImportSettings
    {
        [MenuItem("Poinpy/Art/Reapply Import Settings", priority = 10)]
        private static void Menu()
        {
            if (!EditorUtility.DisplayDialog("Poinpy – Reapply Import Settings",
                    "Reimport toàn bộ PNG trong Assets/Art/Poinpy theo ArtImportRules.csv + manifest, sau đó cắt dải animation.\n\nCó thể mất vài phút.",
                    "Chạy", "Huỷ"))
                return;
            Run();
        }

        public static void Run()
        {
            PoinpyAssetPostprocessor.InvalidateCache();
            var files = Directory.GetFiles(ArtPaths.ArtRoot, "*.png", SearchOption.AllDirectories);

            try
            {
                AssetDatabase.StartAssetEditing();
                for (var i = 0; i < files.Length; i++)
                {
                    var path = ArtPaths.Normalize(files[i]);
                    if (i % 25 == 0 && EditorUtility.DisplayCancelableProgressBar("Poinpy – Reimport art", path, (float)i / files.Length))
                        break;
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }

            var (sliced, skipped, failed) = StripSlicer.SliceAll();
            Debug.Log($"[Poinpy] Reimport {files.Length} PNG xong. Cắt dải: {sliced} mới, {skipped} đã đúng, {failed} lỗi.");
        }
    }
}
