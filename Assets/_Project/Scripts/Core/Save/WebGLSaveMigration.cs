using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Poinpy.Core
{
    public static class WebGLSaveMigration
    {
        public const string MigratingSuffix = ".migrating";
        private const int HashLength = 32;

        private class Candidate
        {
            public string Directory;
            public string Path;
            public string Json;
            public SaveData Data;
            public DateTime WriteTimeUtc;
        }

        public static bool TryMigrate(string targetDirectory, string searchRoot, out string sourcePath)
        {
            sourcePath = null;
            try
            {
                if (string.IsNullOrEmpty(targetDirectory) || string.IsNullOrEmpty(searchRoot)) return false;
                if (!Directory.Exists(searchRoot)) return false;

                var targetFile = System.IO.Path.Combine(targetDirectory, SaveStore.FileName);
                if (File.Exists(targetFile) || File.Exists(targetFile + SaveStore.BackupSuffix)) return false;

                var best = FindBest(targetDirectory, searchRoot);
                if (best == null) return false;

                Directory.CreateDirectory(targetDirectory);
                var tempFile = targetFile + MigratingSuffix;
                try
                {
                    File.WriteAllText(tempFile, best.Json);
                    File.Move(tempFile, targetFile);
                }
                catch
                {
                    TryDelete(tempFile);
                    throw;
                }

                sourcePath = best.Path;
                Debug.Log($"[SaveMigration] Đã chuyển save cũ {best.Path} → {targetFile}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveMigration] Không chuyển được save cũ, chạy như người chơi mới: {e.Message}");
                return false;
            }
        }

        private static Candidate FindBest(string targetDirectory, string searchRoot)
        {
            string[] directories;
            try { directories = Directory.GetDirectories(searchRoot); }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveMigration] Không quét được {searchRoot}: {e.Message}");
                return null;
            }

            Candidate best = null;
            foreach (var directory in directories)
            {
                try
                {
                    if (SavePaths.SamePath(directory, targetDirectory)) continue;
                    if (!IsHashName(System.IO.Path.GetFileName(directory))) continue;

                    var candidate = ReadCandidate(directory);
                    if (candidate != null && (best == null || IsBetter(candidate, best))) best = candidate;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[SaveMigration] Bỏ qua {directory}: {e.Message}");
                }
            }
            return best;
        }

        private static Candidate ReadCandidate(string directory)
        {
            var file = System.IO.Path.Combine(directory, SaveStore.FileName);
            return TryRead(directory, file) ?? TryRead(directory, file + SaveStore.BackupSuffix);
        }

        private static Candidate TryRead(string directory, string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var json = File.ReadAllText(path);
                if (!LooksLikePoinpySave(json)) return null;
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) return null;
                return new Candidate
                {
                    Directory = directory,
                    Path = path,
                    Json = json,
                    Data = data,
                    WriteTimeUtc = File.GetLastWriteTimeUtc(path),
                };
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveMigration] Không đọc được {path}: {e.Message}");
                return null;
            }
        }

        public static bool LooksLikePoinpySave(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            return json.Contains("\"ownedSkins\"") && json.Contains("\"equippedSkin\"");
        }

        public static bool IsHashName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length != HashLength) return false;
            foreach (var c in name)
            {
                var hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex) return false;
            }
            return true;
        }

        private static bool IsBetter(Candidate a, Candidate b)
        {
            var byProgress = Compare(a, b);
            return byProgress != 0 ? byProgress > 0 : a.WriteTimeUtc > b.WriteTimeUtc;
        }

        private static int Compare(Candidate a, Candidate b)
        {
            var c = RunsPlayed(a.Data).CompareTo(RunsPlayed(b.Data));
            if (c != 0) return c;
            c = a.Data.unlockedBiomeCount.CompareTo(b.Data.unlockedBiomeCount);
            if (c != 0) return c;
            c = OwnedCount(a.Data).CompareTo(OwnedCount(b.Data));
            if (c != 0) return c;
            return (a.Data.ftueCompleted ? 1 : 0).CompareTo(b.Data.ftueCompleted ? 1 : 0);
        }

        private static int RunsPlayed(SaveData d) => d.stats != null ? d.stats.runsPlayed : 0;
        private static int OwnedCount(SaveData d) => d.ownedSkins != null ? new HashSet<string>(d.ownedSkins).Count : 0;

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch {   }
        }
    }
}
