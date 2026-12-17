using Poinpy.Core;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Poinpy.Editor.DebugTools
{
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
