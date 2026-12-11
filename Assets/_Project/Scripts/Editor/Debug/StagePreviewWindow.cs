using System.Linq;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Poinpy.Editor.DebugTools
{
    /// <summary>
    /// <c>Poinpy/Debug/Preview Stage…</c>: chọn biome / ải / seed → sinh + dựng ải vào một scene tạm (cộng thêm, không lưu),
    /// chạy <see cref="StageLayoutValidator"/> và hiện chữ ký layout (cùng seed phải ra cùng chữ ký).
    /// </summary>
    public class StagePreviewWindow : EditorWindow
    {
        private const string PreviewSceneName = "StagePreview (tạm, không lưu)";

        private int biomeIndex;
        private StageType stageType = StageType.Hybrid;
        private int seed = 123;
        private string report = "";
        private bool lastOk = true;

        [MenuItem("Poinpy/Debug/Preview Stage…", priority = 30)]
        public static void Open() => GetWindow<StagePreviewWindow>("Stage Preview");

        private void OnGUI()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            var pool = AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);
            if (catalog == null || pool == null)
            {
                EditorGUILayout.HelpBox("Thiếu BiomeCatalog hoặc ChunkPool: chạy Poinpy/Build/Run Data và Poinpy/Build/Starter Chunks.", MessageType.Warning);
                return;
            }

            biomeIndex = EditorGUILayout.Popup("Biome", biomeIndex, catalog.biomes.Select(b => b.biomeId).ToArray());
            stageType = (StageType)EditorGUILayout.EnumPopup("Ải", stageType);
            seed = EditorGUILayout.IntField("Seed", seed);

            using (new EditorGUILayout.HorizontalScope())
            {
                // Mở/lưu scene trong OnGUI làm hỏng layout IMGUI → dời sang delayCall.
                if (GUILayout.Button("Dựng ải")) EditorApplication.delayCall += () => Build(catalog, pool);
                if (GUILayout.Button("Seed ngẫu nhiên"))
                {
                    seed = Random.Range(0, int.MaxValue);
                    EditorApplication.delayCall += () => Build(catalog, pool);
                }
                if (GUILayout.Button("Đóng preview")) ClosePreview();
            }

            if (!string.IsNullOrEmpty(report))
                EditorGUILayout.HelpBox(report, lastOk ? MessageType.Info : MessageType.Error);
        }

        private void Build(BiomeCatalog catalog, ChunkPool pool)
        {
            ClosePreview();
            if (!EnsureNoUntitledScene()) return;

            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            var biome = catalog.biomes[biomeIndex];
            var rules = GenerationRules.FromBalance(balance, stageType);
            rules.EnemyBehaviors = biome.EnemyBehaviors();
            var layout = StageGenerator.Generate(pool.chunks, stageType, biomeIndex, rules, seed);
            var errors = StageLayoutValidator.Validate(layout, rules);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            scene.name = PreviewSceneName;
            SceneManager.SetActiveScene(scene);

            var go = new GameObject("StageBuilder");
            var builder = go.AddComponent<StageBuilder>();
            builder.Configure(GameplayPrefabBuilder.LoadStagePrefabs(), AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(GameplayPrefabBuilder.WallMaterial));
            var result = builder.Build(layout, biome);

            lastOk = errors.Count == 0;
            report = $"{biome.biomeId} / {stageType} / seed {seed}\n" +
                     $"Chữ ký: {StageSignature.Of(layout)}\n" +
                     $"{layout.Placements.Count} chunk, cao {layout.TotalHeight}m, Portal cao {layout.PortalHeight:0}m, " +
                     $"{result.Checkpoints.Count} checkpoint, {layout.Spawns.Count} đối tượng, {layout.Ground.Count} ô Ground.\n" +
                     (lastOk ? "Validator: OK" : "Validator: " + errors.Count + " lỗi (xem Console)\n" + string.Join("\n", errors.Take(3)));
            foreach (var error in errors) Debug.LogError($"[StagePreview] {error}");

            Selection.activeGameObject = go;
            SceneView.lastActiveSceneView?.Frame(new Bounds(new Vector3(0f, result.WorldMaxY * 0.5f, 0f), new Vector3(14f, result.WorldMaxY, 1f)), true);
        }

        /// <summary>
        /// Unity không cho tạo scene cộng thêm khi đang có scene Untitled (chưa lưu) – trước đây ném InvalidOperationException.
        /// Hỏi người dùng: mở scene Game (lưu thay đổi nếu muốn) hoặc lưu scene Untitled, hay huỷ.
        /// </summary>
        /// <returns>true nếu không còn scene Untitled và có thể dựng preview.</returns>
        private static bool EnsureNoUntitledScene()
        {
            if (!HasUntitledScene()) return true;

            var gamePath = SceneLoader.GetScenePath(SceneId.Game);
            var hasGame = System.IO.File.Exists(gamePath);
            var choice = EditorUtility.DisplayDialogComplex("Stage Preview",
                "Scene đang mở chưa được lưu (Untitled) nên không thể dựng preview cạnh nó.",
                hasGame ? "Mở scene Game" : "Lưu scene…", "Huỷ", hasGame ? "Lưu scene…" : "");
            switch (choice)
            {
                case 0 when hasGame:
                    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
                    EditorSceneManager.OpenScene(gamePath, OpenSceneMode.Single);
                    break;
                case 0:
                case 2:
                    for (var i = 0; i < SceneManager.sceneCount; i++)
                    {
                        var scene = SceneManager.GetSceneAt(i);
                        if (string.IsNullOrEmpty(scene.path) && !EditorSceneManager.SaveScene(scene)) return false;
                    }
                    break;
                default:
                    return false;
            }
            return !HasUntitledScene();
        }

        private static bool HasUntitledScene()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
                if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) return true;
            return false;
        }

        private static void ClosePreview()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.name != PreviewSceneName) continue;
                EditorSceneManager.CloseScene(scene, true);
                return;
            }
        }
    }
}
