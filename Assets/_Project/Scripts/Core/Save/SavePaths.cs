using System;
using System.IO;
using UnityEngine;

namespace Poinpy.Core
{
    public static class SavePaths
    {
        public const string TestFolderName = "PoinpyTestSave";
        public const string RunTestsArg = "-runTests";
#if UNITY_EDITOR
        public const string EditorTestRunKey = "Poinpy.TestRunActive";
#endif

        public static string DirectoryOverride { get; set; }

        public const string WebGLFolderName = "poinpy_save_v1";

        public static string RealDirectory => ResolveReal(IsWebGLPlayer, Application.persistentDataPath);

        public static string WebGLSearchRoot => ParentOf(Application.persistentDataPath);

        public static string TestDirectory => Path.Combine(Application.temporaryCachePath, TestFolderName);

        public static bool IsTestRun => IsRunningTests(Environment.GetCommandLineArgs(), EditorTestRunActive);

        public static string Current => Resolve(DirectoryOverride, IsTestRun, RealDirectory, TestDirectory);

        public static string Resolve(string overrideDirectory, bool isTestRun, string realDirectory, string testDirectory)
        {
            if (!string.IsNullOrEmpty(overrideDirectory)) return overrideDirectory;
            return isTestRun ? testDirectory : realDirectory;
        }

        public static string ResolveReal(bool isWebGL, string persistentDataPath)
        {
            if (!isWebGL) return persistentDataPath;
            var root = ParentOf(persistentDataPath);
            return string.IsNullOrEmpty(root) ? persistentDataPath : root + "/" + WebGLFolderName;
        }

        public static string ParentOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var parent = Path.GetDirectoryName(path.Replace('\\', '/').TrimEnd('/'));
            if (string.IsNullOrEmpty(parent)) return null;
            parent = parent.Replace('\\', '/').TrimEnd('/');
            return parent.Length == 0 ? null : parent;
        }

        public static bool IsRunningTests(string[] commandLineArgs, bool editorTestRunActive)
        {
            if (editorTestRunActive) return true;
            if (commandLineArgs == null) return false;
            foreach (var arg in commandLineArgs)
                if (string.Equals(arg, RunTestsArg, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static bool SamePath(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            return string.Equals(Normalize(a), Normalize(b), StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalize(string path) =>
            Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');

        private static bool IsWebGLPlayer
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        private static bool EditorTestRunActive
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetBool(EditorTestRunKey, false);
#else
                return false;
#endif
            }
        }
    }
}
