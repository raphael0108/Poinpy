using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Poinpy.Editor.Build
{
    public static class WebGLBuild
    {
        private const string DefaultOutput = "Builds/WebGL";

        public static void BuildBatch()
        {
            var output = ArgValue("-webglOut") ?? DefaultOutput;
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = OptionsFor(HasArg("-webglDev")),
            });
            var summary = report.summary;
            Debug.Log($"[WebGLBuild] {summary.result}: {output} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} lỗi, {summary.totalTime:mm\\:ss}).");
            if (summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        public static BuildOptions OptionsFor(bool development) =>
            development ? BuildOptions.Development : BuildOptions.None;

        private static bool HasArg(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;

        private static string ArgValue(string name)
        {
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
