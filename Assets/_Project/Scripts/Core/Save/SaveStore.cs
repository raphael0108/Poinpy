using System;
using System.IO;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Đọc/ghi <see cref="SaveData"/> dạng JSON trong một thư mục (Application.persistentDataPath khi chạy thật).
    /// Ghi an toàn: ghi file tạm → <c>File.Replace</c> (giữ bản <c>.bak</c>); đọc hỏng thì dùng <c>.bak</c>.
    /// </summary>
    public class SaveStore
    {
        public const string FileName = "save.json";
        public const string TempSuffix = ".tmp";
        public const string BackupSuffix = ".bak";

        /// <summary>Khoá PlayerPrefs cho FTUE.</summary>
        public const string FtuePrefsKey = "FTUE_Completed";
        public const string LegacyCoinsKey = "FruitCoins";
        public const string LegacyBiomeCountKey = "Biome_UnlockedCount";
        public const string LegacyTutorialDoneKey = "TutorialDone";

        private readonly string directory;
        private readonly IPrefs prefs;
        private readonly string defaultSkinId;
        private readonly Action afterWrite;

        /// <param name="afterWrite">Gọi sau mỗi lần <see cref="Save"/> ghi xong (sau cả <c>prefs.Flush()</c>); WebGL dùng để đồng bộ IndexedDB. Lỗi của nó chỉ được log, không làm Save thất bại.</param>
        public SaveStore(string directory, IPrefs prefs, string defaultSkinId = SaveData.DefaultSkinId, Action afterWrite = null)
        {
            this.directory = directory;
            this.prefs = prefs;
            this.defaultSkinId = defaultSkinId;
            this.afterWrite = afterWrite;
        }

        public string FilePath => Path.Combine(directory, FileName);
        public string TempPath => FilePath + TempSuffix;
        public string BackupPath => FilePath + BackupSuffix;

        /// <summary>Không bao giờ trả null và không ném lỗi do file hỏng.</summary>
        public SaveData Load()
        {
            var data = TryRead(FilePath) ?? TryRead(BackupPath);
            if (data == null)
            {
                data = SaveData.CreateDefault(defaultSkinId);
                ImportLegacyPrefs(data);
                SaveMigrator.Migrate(data, defaultSkinId);
                return data;
            }

            SaveMigrator.Migrate(data, defaultSkinId);
            // FTUE có thể đã ghi vào PlayerPrefs mà JSON chưa kịp ghi (hoặc ngược lại): lấy "đã xong" nếu một trong hai bảo vậy.
            if (!data.ftueCompleted && prefs != null && prefs.GetInt(FtuePrefsKey, 0) == 1)
                data.ftueCompleted = true;
            return data;
        }

        public void Save(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            Directory.CreateDirectory(directory);
            var json = JsonUtility.ToJson(data, true);
            File.WriteAllText(TempPath, json);

            if (File.Exists(FilePath))
                File.Replace(TempPath, FilePath, BackupPath);
            else
                File.Move(TempPath, FilePath);

            if (prefs != null)
            {
                prefs.SetInt(FtuePrefsKey, data.ftueCompleted ? 1 : 0);
                prefs.Flush();
            }

            if (afterWrite != null)
            {
                try { afterWrite(); }
                catch (Exception e) { Debug.LogError($"[SaveStore] Đồng bộ sau khi ghi thất bại: {e}"); }
            }
        }

        private static SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveStore] Không đọc được {path}: {e.Message}");
                return null;
            }
        }

        /// <summary>Lần chạy đầu sau khi nâng cấp từ game cũ: nhận coin/biome/tutorial lưu bằng PlayerPrefs.</summary>
        private void ImportLegacyPrefs(SaveData data)
        {
            if (prefs == null) return;
            if (prefs.HasKey(LegacyCoinsKey)) data.coins = Math.Max(0, prefs.GetInt(LegacyCoinsKey, 0));
            if (prefs.HasKey(LegacyBiomeCountKey)) data.unlockedBiomeCount = Math.Max(1, prefs.GetInt(LegacyBiomeCountKey, 1));
            if (prefs.GetInt(LegacyTutorialDoneKey, 0) == 1 || prefs.GetInt(FtuePrefsKey, 0) == 1)
                data.ftueCompleted = true;
        }
    }
}
