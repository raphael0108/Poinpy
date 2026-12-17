using System;
using System.IO;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Chọn thư mục save. Chạy test (batch <c>-runTests</c> hoặc Test Runner trong editor) → thư mục riêng trong
    /// <c>Application.temporaryCachePath</c>, KHÔNG BAO GIỜ đụng save thật ở <c>Application.persistentDataPath</c>.
    /// </summary>
    public static class SavePaths
    {
        public const string TestFolderName = "PoinpyTestSave";
        public const string RunTestsArg = "-runTests";
#if UNITY_EDITOR
        /// <summary>SessionState do Poinpy.Editor.TestRunSaveGuard bật khi Test Runner bắt đầu, tắt khi xong.</summary>
        public const string EditorTestRunKey = "Poinpy.TestRunActive";
#endif

        /// <summary>Test/tool inject thư mục riêng (ưu tiên cao nhất). null = tự chọn.</summary>
        public static string DirectoryOverride { get; set; }

        /// <summary>
        /// Thư mục cố định của bản WebGL, nằm cạnh thư mục theo hash URL trong <c>/idbfs</c>. Đã phát hành thì KHÔNG đổi tên.
        /// </summary>
        public const string WebGLFolderName = "poinpy_save_v1";

        /// <summary>WebGL: <c>/idbfs/poinpy_save_v1</c> (không phụ thuộc URL trang). Nền tảng khác: <c>persistentDataPath</c>.</summary>
        public static string RealDirectory => ResolveReal(IsWebGLPlayer, Application.persistentDataPath);

        /// <summary>Thư mục chứa các thư mục save theo hash URL (WebGL: <c>/idbfs</c>); null nếu không suy ra được.</summary>
        public static string WebGLSearchRoot => ParentOf(Application.persistentDataPath);

        public static string TestDirectory => Path.Combine(Application.temporaryCachePath, TestFolderName);

        public static bool IsTestRun => IsRunningTests(Environment.GetCommandLineArgs(), EditorTestRunActive);

        /// <summary>Thư mục save sẽ dùng cho lần chạy này.</summary>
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

        /// <summary>Thư mục cha, dùng dấu '/', không có '/' cuối; null nếu không có.</summary>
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

        /// <summary>Hai đường dẫn có cùng là một file/thư mục không (so tuyệt đối, bỏ qua / \ và hoa thường).</summary>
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
