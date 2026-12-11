using System.IO;
using Poinpy.Core;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.DebugTools
{
    /// <summary>
    /// Sửa save THẬT (persistentDataPath) bằng tay: Poinpy/Debug/Reset Save, Poinpy/Debug/Set Coins….
    /// Đang Play: sửa qua <see cref="SaveSystem.Instance"/> (để dữ liệu trong bộ nhớ không ghi đè lại file); không Play: sửa thẳng file.
    /// </summary>
    public class SaveDebugMenu : EditorWindow
    {
        private const int DefaultCoins = 1200;

        private int coins = DefaultCoins;

        [MenuItem("Poinpy/Debug/Reset Save", priority = 40)]
        private static void ResetSave()
        {
            var store = RealStore();
            if (!EditorUtility.DisplayDialog("Poinpy – Reset Save",
                    $"Xoá toàn bộ tiến trình và tạo save mặc định?\n{store.FilePath}", "Reset", "Huỷ"))
                return;

            foreach (var path in new[] { store.FilePath, store.TempPath, store.BackupPath })
                if (File.Exists(path)) File.Delete(path);
            // Ghi luôn bản mặc định: không để lần Load sau nhập lại coin legacy từ PlayerPrefs.
            store.Save(SaveData.CreateDefault(DefaultSkinId()));
            ReloadLiveSave();
            Debug.Log($"[SaveDebugMenu] Đã reset save: {store.FilePath}");
        }

        [MenuItem("Poinpy/Debug/Unlock All Biomes", priority = 42)]
        private static void UnlockAllBiomes()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<Poinpy.Run.BiomeCatalog>(Poinpy.Run.BiomeCatalog.AssetPath);
            var total = catalog != null ? catalog.Count : 3;
            EditSave(d => d.unlockedBiomeCount = total);
            Debug.Log($"[SaveDebugMenu] Đã mở toàn bộ {total} biome.");
        }

        [MenuItem("Poinpy/Debug/Reset Biome Progress", priority = 43)]
        private static void ResetBiomeProgress()
        {
            EditSave(d =>
            {
                d.unlockedBiomeCount = 1;
                d.lastBiomeIndex = -1;
            });
            Debug.Log("[SaveDebugMenu] Biome về trạng thái ban đầu (chỉ Khu Vườn).");
        }

        /// <summary>Sửa save thật (đang Play: qua SaveSystem sống, không thì sửa file).</summary>
        internal static void EditSave(System.Action<SaveData> edit)
        {
            var live = LiveSave();
            if (live != null)
            {
                edit(live.Data);
                live.Commit();
                return;
            }
            var store = RealStore();
            var data = store.Load();
            edit(data);
            store.Save(data);
        }

        [MenuItem("Poinpy/Debug/Set Coins…", priority = 41)]
        private static void OpenSetCoins()
        {
            var window = GetWindow<SaveDebugMenu>(true, "Poinpy – Set Coins");
            window.coins = CurrentCoins();
            window.minSize = window.maxSize = new Vector2(320f, 90f);
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Save thật", SavePaths.RealDirectory, EditorStyles.miniLabel);
            coins = Mathf.Max(0, EditorGUILayout.IntField("Coins", coins));
            if (GUILayout.Button("Đặt")) SetCoins(coins);
        }

        public static void SetCoins(int value)
        {
            value = Mathf.Max(0, value);
            var live = LiveSave();
            if (live != null)
            {
                live.Data.coins = value;
                live.Commit();
            }
            else
            {
                var store = RealStore();
                var data = store.Load();
                data.coins = value;
                store.Save(data);
            }
            Debug.Log($"[SaveDebugMenu] Coins = {value} ({(live != null ? live.FilePath : RealStore().FilePath)})");
        }

        private static int CurrentCoins()
        {
            var live = LiveSave();
            return live != null ? live.Data.coins : RealStore().Load().coins;
        }

        /// <summary>SaveSystem đang chạy và đúng là save thật (không phải save của lượt test).</summary>
        internal static SaveSystem LiveSave()
        {
            var live = EditorApplication.isPlaying ? SaveSystem.Instance : null;
            return live != null && SavePaths.SamePath(Path.GetDirectoryName(live.FilePath), SavePaths.RealDirectory) ? live : null;
        }

        private static void ReloadLiveSave()
        {
            var live = LiveSave();
            if (live != null) live.Reload();
        }

        internal static SaveStore RealStore() => new SaveStore(SavePaths.RealDirectory, new UnityPrefs(), DefaultSkinId());

        internal static string DefaultSkinId()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            return balance != null ? balance.defaultSkinId : SaveData.DefaultSkinId;
        }
    }
}
