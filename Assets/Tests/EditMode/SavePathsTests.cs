using NUnit.Framework;
using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Bảo vệ lỗi coin 9,7 triệu: lượt chạy test không bao giờ được dùng thư mục save thật.</summary>
    public class SavePathsTests
    {
        [Test]
        public void Resolve_TestRun_UsesTestDirectory()
        {
            Assert.AreEqual("T", SavePaths.Resolve(null, true, "REAL", "T"));
            Assert.AreEqual("REAL", SavePaths.Resolve(null, false, "REAL", "T"));
            Assert.AreEqual("O", SavePaths.Resolve("O", true, "REAL", "T"), "inject path thắng mọi thứ");
        }

        [Test]
        public void ResolveReal_WebGL_IsFixedFolderBesideUrlHashFolder()
        {
            Assert.AreEqual("/idbfs/poinpy_save_v1", SavePaths.ResolveReal(true, "/idbfs/0123456789abcdef0123456789abcdef"));
            Assert.AreEqual("/idbfs/poinpy_save_v1", SavePaths.ResolveReal(true, "/idbfs/ffffffffffffffffffffffffffffffff/"),
                "đổi URL (đổi hash) vẫn ra cùng một thư mục");
        }

        [Test]
        public void ResolveReal_NotWebGL_KeepsPersistentDataPath()
        {
            Assert.AreEqual("C:/Users/x/AppData/LocalLow/Co/Poinpy", SavePaths.ResolveReal(false, "C:/Users/x/AppData/LocalLow/Co/Poinpy"));
            Assert.AreEqual("/storage/emulated/0/Android/data/com.co.poinpy/files",
                SavePaths.ResolveReal(false, "/storage/emulated/0/Android/data/com.co.poinpy/files"));
        }

        [Test]
        public void ResolveReal_WebGL_NoParent_FallsBackToPersistentDataPath()
        {
            Assert.AreEqual("/abc", SavePaths.ResolveReal(true, "/abc"));
            Assert.IsNull(SavePaths.ParentOf(null));
        }

        [Test]
        public void RealDirectory_InEditor_IsStillPersistentDataPath()
        {
            Assert.AreEqual(Application.persistentDataPath, SavePaths.RealDirectory);
        }

        [Test]
        public void IsRunningTests_DetectsBatchArgAndEditorFlag()
        {
            Assert.IsTrue(SavePaths.IsRunningTests(new[] { "Unity.exe", "-batchmode", "-runTests", "-testPlatform", "PlayMode" }, false));
            Assert.IsTrue(SavePaths.IsRunningTests(new[] { "Unity.exe", "-RUNTESTS" }, false));
            Assert.IsTrue(SavePaths.IsRunningTests(new[] { "Unity.exe" }, true));
            Assert.IsFalse(SavePaths.IsRunningTests(new[] { "Unity.exe", "-projectPath", "." }, false));
            Assert.IsFalse(SavePaths.IsRunningTests(null, false));
        }

        [Test]
        public void DuringThisTestRun_CurrentIsNotTheRealSaveDirectory()
        {
            // Lượt EditMode này chạy bằng -runTests (batch) hoặc Test Runner (cờ SessionState) → phải là thư mục test.
            Assert.IsTrue(SavePaths.IsTestRun, "Không nhận ra đang chạy test – SaveSystem sẽ ghi vào save thật.");
            Assert.IsFalse(SavePaths.SamePath(SavePaths.Current, Application.persistentDataPath),
                $"Save khi chạy test trỏ vào save thật: {SavePaths.Current}");
            Assert.IsFalse(SavePaths.SamePath(SavePaths.TestDirectory, SavePaths.RealDirectory));
        }

        [Test]
        public void SamePath_IgnoresSlashStyleAndCase()
        {
            Assert.IsTrue(SavePaths.SamePath("C:/A/b/", @"c:\a\B"));
            Assert.IsFalse(SavePaths.SamePath("C:/A/b", "C:/A/c"));
            Assert.IsFalse(SavePaths.SamePath(null, "C:/A"));
        }
    }
}
