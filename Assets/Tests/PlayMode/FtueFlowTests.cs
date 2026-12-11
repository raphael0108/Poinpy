using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using Poinpy.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Poinpy.Tests.PlayMode
{
    /// <summary>
    /// Luồng FTUE thật: save trống → Boot vào Tutorial → Bỏ qua → Hub; boot lần 2 → thẳng Hub;
    /// save cũ có tiến trình → tự đánh dấu xong. Mỗi test dùng thư mục save tạm riêng (không wipe giữa các lần Boot).
    /// </summary>
    public class FtueFlowTests
    {
        private const int MaxWaitFrames = 1800;
        private const float MinWaitSeconds = 8f;

        private readonly List<string> errors = new List<string>();
        private string saveDir;

        [SetUp]
        public void SetUp()
        {
            errors.Clear();
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseString(Bootstrap.EditorReturnSceneKey);
#endif
            FtueRouter.TestOverride = null;
            TutorialLauncher.Clear();
            saveDir = Path.Combine(Path.GetTempPath(), "PoinpyFtueTest_" + System.Guid.NewGuid().ToString("N"));
            SavePaths.DirectoryOverride = saveDir;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            HubLaunchIntent.Clear();

            // Trả môi trường như fixture khác mong đợi: Bootstrap + save test mặc định, đang ở Hub (không để scene Hub cũ "đứng" lại).
            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader kẹt ở trạng thái đang load.");
            if (Bootstrap.Instance != null) Object.Destroy(Bootstrap.Instance.gameObject);
            yield return WaitUntil(() => Bootstrap.Instance == null, "Bootstrap tạm chưa bị huỷ.");
            SavePaths.DirectoryOverride = null;
            FtueRouter.TestOverride = SceneId.Hub;
            SceneManager.LoadScene(SceneId.Boot.ToString());
            yield return WaitUntil(
                () => Bootstrap.Instance != null && SceneManager.GetActiveScene().name == SceneId.Hub.ToString() && !SceneLoader.IsLoading,
                "Không dựng lại được Bootstrap + Hub sau test.");
            FtueRouter.TestOverride = null;
            try { if (Directory.Exists(saveDir)) Directory.Delete(saveDir, true); } catch (IOException) { }
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}\n{stackTrace}");
        }

        private void AssertNoErrors() => Assert.IsEmpty(errors, "Log lỗi trong lúc chạy:\n" + string.Join("\n---\n", errors));

        private static IEnumerator WaitUntil(System.Func<bool> condition, string message)
        {
            // Fail chỉ khi vượt CẢ số frame lẫn thời gian thật: batch chạy hàng nghìn frame/giây nên số frame một mình
            // làm test chớp tắt khi scene nạp lần đầu chậm (cold start).
            var start = Time.realtimeSinceStartup;
            for (var i = 0; ; i++)
            {
                if (condition()) yield break;
                if (i >= MaxWaitFrames && Time.realtimeSinceStartup - start >= MinWaitSeconds) break;
                yield return null;
            }
            Assert.Fail(message);
        }

        /// <summary>Huỷ Bootstrap (kèm SaveSystem) rồi nạp lại scene Boot như một lần mở game mới.</summary>
        private static IEnumerator Reboot()
        {
            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader kẹt ở trạng thái đang load.");
            if (Bootstrap.Instance != null) Object.Destroy(Bootstrap.Instance.gameObject);
            yield return WaitUntil(() => Bootstrap.Instance == null, "Bootstrap cũ chưa bị huỷ.");
            SceneManager.LoadScene(SceneId.Boot.ToString());
        }

        private static IEnumerator WaitForScene(SceneId id)
        {
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == id.ToString() && !SceneLoader.IsLoading,
                $"Không vào được scene {id} (đang ở {SceneManager.GetActiveScene().name}).");
            yield return null;
        }

        private string SaveText() => File.ReadAllText(Path.Combine(saveDir, SaveStore.FileName));

        [UnityTest]
        public IEnumerator FreshSave_BootsIntoTutorial_CompleteGoesToHub_SecondBootGoesToHub()
        {
            yield return Reboot();
            yield return WaitForScene(SceneId.Tutorial);

            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.IsNotNull(director, "Tutorial không có TutorialDirector.");
            Assert.AreEqual(TutorialMode.Ftue, director.Mode);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted);

            director.Skip();
            yield return WaitForScene(SceneId.Hub);
            Assert.IsTrue(SaveSystem.Instance.Data.ftueCompleted, "Hoàn thành FTUE phải ghi ftueCompleted.");
            StringAssert.Contains("\"ftueCompleted\":true", SaveText().Replace(" ", ""), "save.json phải có ftueCompleted = true.");

            yield return Reboot();
            yield return WaitForScene(SceneId.Hub);
            Assert.IsTrue(SaveSystem.Instance.Data.ftueCompleted);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator ExistingProgress_BootsIntoHub_AndMarksFtueCompleted()
        {
            yield return Reboot();
            yield return WaitForScene(SceneId.Tutorial);
            SaveSystem.Instance.Transact(d => { d.coins = 120; d.ftueCompleted = false; return true; });

            yield return Reboot();
            yield return WaitForScene(SceneId.Hub);
            Assert.IsTrue(SaveSystem.Instance.Data.ftueCompleted, "Save có coin phải tự đánh dấu FTUE xong.");
            StringAssert.Contains("\"ftueCompleted\":true", SaveText().Replace(" ", ""));
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator Lesson_Finish_DoesNotWriteSave_AndReturnsToHub()
        {
            yield return Reboot();
            yield return WaitForScene(SceneId.Tutorial);
            SaveSystem.Instance.Transact(d => { d.ftueCompleted = false; return true; });

            TutorialLauncher.Begin(TutorialMode.Lesson, 2);
            yield return WaitUntil(() => !SceneLoader.IsLoading, "SceneLoader kẹt.");
            SceneManager.LoadScene(SceneId.Tutorial.ToString());
            yield return null;
            yield return null;
            var director = Object.FindObjectOfType<TutorialDirector>();
            Assert.AreEqual(TutorialMode.Lesson, director.Mode);

            director.Skip();
            yield return WaitForScene(SceneId.Hub);
            Assert.IsFalse(SaveSystem.Instance.Data.ftueCompleted, "Bài luyện tập không được ghi FTUE.");
            Assert.AreEqual(HubScreen.Tutorial, HubController.Current.CurrentScreen, "Quay về Hub phải mở Tutorial Hub.");
            Assert.IsFalse(HubLaunchIntent.OpenTutorialHub, "Hub đã đọc và xoá cờ.");
            AssertNoErrors();
        }
    }
}
