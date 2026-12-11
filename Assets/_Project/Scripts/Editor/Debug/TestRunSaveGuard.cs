using Poinpy.Core;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Poinpy.Editor.DebugTools
{
    /// <summary>
    /// Test Runner trong editor (không có <c>-runTests</c> trên dòng lệnh): bật cờ SessionState khi lượt test bắt đầu
    /// để <see cref="SavePaths"/> chuyển save sang thư mục test; tắt khi xong. SessionState sống qua domain reload vào Play Mode.
    /// </summary>
    [InitializeOnLoad]
    public static class TestRunSaveGuard
    {
        static TestRunSaveGuard()
        {
            ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new Callbacks());
        }

        private sealed class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) => SessionState.SetBool(SavePaths.EditorTestRunKey, true);

            public void RunFinished(ITestResultAdaptor result) => SessionState.EraseBool(SavePaths.EditorTestRunKey);

            public void TestStarted(ITestAdaptor test) { }

            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
