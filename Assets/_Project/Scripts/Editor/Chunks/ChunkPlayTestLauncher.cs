using System.Linq;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Poinpy.Editor.Chunks
{
    /// <summary>
    /// <c>Poinpy/Chunk/Play Test</c>: lưu chunk đang vẽ vào SessionState (JSON, sống qua domain reload), mở scene Game và vào Play Mode;
    /// <see cref="ChunkPlayTest.Provider"/> ghép ải thử có chunk lặp ngay đầu. Thoát Play Mode → tự mở lại scene vẽ chunk.
    /// </summary>
    [InitializeOnLoad]
    public static class ChunkPlayTestLauncher
    {
        private const string JsonKey = "Poinpy.ChunkPlayTest.Json";
        private const string BiomeKey = "Poinpy.ChunkPlayTest.Biome";

        static ChunkPlayTestLauncher()
        {
            ChunkPlayTest.Provider = Provide;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        public static bool Active => !string.IsNullOrEmpty(SessionState.GetString(JsonKey, ""));

        public static void Start()
        {
            var frame = ChunkAuthoringScene.FindFrame();
            if (frame == null) { EditorUtility.DisplayDialog("Poinpy", "Chưa mở scene vẽ chunk.", "OK"); return; }
            var report = ChunkAuthoringMenu.Run(frame, out var def);
            frame.errorCells = report.AllCells.ToList();
            if (!report.Ok && !EditorUtility.DisplayDialog("Chunk còn lỗi",
                    string.Join("\n", report.Issues.Take(5).Select(i => "• " + i.Message)) + "\n\nVẫn chơi thử?", "Chơi thử", "Huỷ"))
            {
                Object.DestroyImmediate(def);
                return;
            }
            var gamePath = SceneLoader.GetScenePath(SceneId.Game);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { Object.DestroyImmediate(def); return; }
            SessionState.SetString(JsonKey, JsonUtility.ToJson(def));
            SessionState.SetInt(BiomeKey, frame.biomeIndex);
            Object.DestroyImmediate(def);
            EditorSceneManager.OpenScene(gamePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void QueueBiome()
        {
            if (Active) RunLauncher.Queue(new RunRequest(SessionState.GetInt(BiomeKey, 0), RunLauncher.NewSeed()));
        }

        private static StageLayout Provide(StageType stage, GenerationRules rules, int biomeIndex, int seed)
        {
            if (!Active) return null;
            var chunk = ScriptableObject.CreateInstance<ChunkDefinition>();
            JsonUtility.FromJsonOverwrite(SessionState.GetString(JsonKey, ""), chunk);
            var pool = ChunkAuthoringScene.Pool();
            return ChunkPlayTestLayout.Build(chunk, pool != null ? pool.chunks : new System.Collections.Generic.List<ChunkDefinition>(), stage, rules, biomeIndex, seed);
        }

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode || !Active) return;
            SessionState.EraseString(JsonKey);
            EditorApplication.delayCall += () =>
            {
                if (System.IO.File.Exists(ChunkAuthoringScene.ScenePath))
                    EditorSceneManager.OpenScene(ChunkAuthoringScene.ScenePath, OpenSceneMode.Single);
            };
        }
    }
}
