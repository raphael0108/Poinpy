using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Poinpy.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Poinpy.Editor.Chunks
{
    /// <summary>Menu <c>Poinpy/Chunk/</c>: New, Load, Save As Chunk, Validate, Play Test.</summary>
    public static class ChunkAuthoringMenu
    {
        [MenuItem("Poinpy/Chunk/New…", priority = 0)]
        public static void New() => EditorWindow.GetWindow<NewChunkWindow>(true, "Chunk mới", true);

        [MenuItem("Poinpy/Chunk/Load…", priority = 1)]
        public static void Load()
        {
            var path = EditorUtility.OpenFilePanel("Mở chunk để sửa", ChunkBaker.DataDir, "asset");
            if (string.IsNullOrEmpty(path)) return;
            var assetPath = "Assets" + path.Replace('\\', '/').Substring(Application.dataPath.Length);
            var def = AssetDatabase.LoadAssetAtPath<ChunkDefinition>(assetPath);
            if (def == null) { EditorUtility.DisplayDialog("Poinpy", "File này không phải chunk (ChunkDefinition).", "OK"); return; }
            var frame = ChunkAuthoringScene.OpenScene();
            if (frame == null) return;
            var prefab = $"{ChunkBaker.PrefabDir}/{def.Id}.prefab";
            ChunkAuthoringScene.Fill(frame, def, File.Exists(prefab) ? prefab : null);
            Select(frame);
        }

        [MenuItem("Poinpy/Chunk/Save As Chunk…", priority = 2)]
        public static void SaveAs()
        {
            if (ChunkAuthoringScene.FindFrame() == null) { NoScene(); return; }
            EditorWindow.GetWindow<SaveChunkWindow>(true, "Lưu chunk", true);
        }

        [MenuItem("Poinpy/Chunk/Validate", priority = 3)]
        public static void ValidateMenu() => Validate(true);

        [MenuItem("Poinpy/Chunk/Play Test", priority = 4)]
        public static void PlayTest() => ChunkPlayTestLauncher.Start();

        [MenuItem("Poinpy/Chunk/Refresh Frame", priority = 5)]
        public static void Refresh()
        {
            var frame = ChunkAuthoringScene.FindFrame();
            if (frame == null) { NoScene(); return; }
            ChunkAuthoringScene.RefreshFrame(frame);
            SceneView.RepaintAll();
        }

        [MenuItem("Poinpy/Chunk/Mở scene vẽ chunk", priority = 20)]
        public static void OpenScene()
        {
            var frame = ChunkAuthoringScene.OpenScene();
            if (frame != null) Select(frame);
        }

        private static void NoScene() =>
            EditorUtility.DisplayDialog("Poinpy", "Chưa mở scene vẽ chunk. Dùng Poinpy/Chunk/New… hoặc Mở scene vẽ chunk.", "OK");

        public static void Select(ChunkAuthoringFrame frame)
        {
            Selection.activeGameObject = frame.gameObject;
            SceneView.lastActiveSceneView?.Frame(new Bounds(new Vector3(0f, frame.Height * 0.5f, 0f), new Vector3(frame.widthCells + 4, frame.Height + 2, 1f)), true);
        }

        /// <summary>Đọc scene + kiểm tra. Khoanh đỏ ô lỗi, log từng lỗi. Trả null nếu không có scene vẽ chunk.</summary>
        public static ChunkAuthoringValidator.Report Validate(bool showDialog)
        {
            var frame = ChunkAuthoringScene.FindFrame();
            if (frame == null) { if (showDialog) NoScene(); return null; }
            var report = Run(frame, out var def);
            Object.DestroyImmediate(def);
            frame.errorCells = report.AllCells.ToList();
            SceneView.RepaintAll();
            foreach (var issue in report.Issues) Debug.LogError($"[Chunk {frame.chunkId}] {issue.Message}");
            if (report.Ok) Debug.Log($"[Chunk {frame.chunkId}] Hợp lệ.");
            if (showDialog)
                EditorUtility.DisplayDialog("Kiểm tra chunk", report.Ok
                    ? "Chunk hợp lệ. Có thể Save As Chunk hoặc Play Test."
                    : $"{report.Issues.Count} lỗi (ô lỗi được khoanh đỏ trong Scene view, chi tiết trong Console):\n\n" +
                      string.Join("\n", report.Issues.Take(6).Select(i => "• " + i.Message)), "OK");
            return report;
        }

        public static ChunkAuthoringValidator.Report Run(ChunkAuthoringFrame frame, out ChunkDefinition def)
        {
            var report = new ChunkAuthoringValidator.Report();
            var readErrors = new List<ChunkAuthoringValidator.Issue>();
            def = ChunkAuthoringScene.ToDefinition(frame, readErrors);
            report.Issues.AddRange(readErrors);
            var biome = ChunkAuthoringScene.Catalog().Get(frame.biomeIndex);
            var rules = ChunkAuthoringScene.Rules();
            var pool = ChunkAuthoringScene.Pool();
            var self = def;
            var checks = ChunkAuthoringValidator.Check(self, rules, biome.EnemyBehaviors(),
                pool != null ? pool.chunks.Where(c => c != null && c.Id != self.Id).ToList() : null);
            report.Issues.AddRange(checks.Issues);
            return report;
        }

        public static string Sanitize(string id) => Regex.Replace((id ?? "").Trim(), @"[^A-Za-z0-9_]", "_");

        /// <summary>Ghi prefab chunk + bake ra asset + cập nhật ChunkPool. Trả false nếu bị chặn.</summary>
        public static bool Save(ChunkAuthoringFrame frame)
        {
            frame.chunkId = Sanitize(frame.chunkId);
            if (frame.chunkId.Length == 0) { EditorUtility.DisplayDialog("Poinpy", "Tên chunk trống.", "OK"); return false; }
            var report = Run(frame, out var def);
            frame.errorCells = report.AllCells.ToList();
            SceneView.RepaintAll();
            if (!report.Ok)
            {
                Object.DestroyImmediate(def);
                foreach (var issue in report.Issues) Debug.LogError($"[Chunk {frame.chunkId}] {issue.Message}");
                EditorUtility.DisplayDialog("Không lưu được", $"{report.Issues.Count} lỗi, sửa rồi lưu lại:\n\n" +
                    string.Join("\n", report.Issues.Take(6).Select(i => "• " + i.Message)), "OK");
                return false;
            }

            var path = $"{ChunkBaker.PrefabDir}/{def.Id}.prefab";
            var overwrite = File.Exists(path);
            if (overwrite && frame.sourcePrefab != path &&
                !EditorUtility.DisplayDialog("Trùng tên", $"Đã có chunk '{def.Id}'. Ghi đè?", "Ghi đè", "Huỷ"))
            {
                Object.DestroyImmediate(def);
                return false;
            }
            Directory.CreateDirectory(ChunkBaker.PrefabDir);
            StarterChunkBuilder.WritePrefab(def, path);
            Object.DestroyImmediate(def);
            AssetDatabase.Refresh();
            ChunkBaker.BakeAll();
            frame.sourcePrefab = path;
            EditorSceneManager.MarkSceneDirty(frame.gameObject.scene);
            var asset = AssetDatabase.LoadAssetAtPath<ChunkDefinition>($"{ChunkBaker.DataDir}/Chunk_{frame.chunkId}.asset");
            if (asset != null) EditorGUIUtility.PingObject(asset);
            Debug.Log($"[Chunk] Đã lưu '{frame.chunkId}' → {path} + {ChunkBaker.DataDir}/Chunk_{frame.chunkId}.asset. Run ngẫu nhiên sẽ tự dùng.");
            return true;
        }
    }

    public class NewChunkWindow : EditorWindow
    {
        private int biome;
        private int height = 10;
        private string id = "MyChunk";

        private void OnGUI()
        {
            var catalog = ChunkAuthoringScene.Catalog();
            if (catalog == null) { EditorGUILayout.HelpBox("Thiếu BiomeCatalog (chạy Poinpy/Build/Run Data).", MessageType.Error); return; }
            id = EditorGUILayout.TextField("Tên chunk", id);
            biome = EditorGUILayout.Popup("Biome", biome, catalog.biomes.Select(b => b.biomeId).ToArray());
            height = EditorGUILayout.IntSlider("Chiều cao (ô)", height, 4, 40);
            EditorGUILayout.LabelField("Bề rộng", $"{ChunkAuthoringScene.Rules().ChunkWidthCells} ô (cố định theo game)");
            if (!GUILayout.Button("Tạo chunk mới")) return;
            Close();
            EditorApplication.delayCall += () =>
            {
                var frame = ChunkAuthoringScene.OpenScene();
                if (frame == null) return;
                Undo.RecordObject(frame, "New chunk");
                ChunkAuthoringScene.Clear(frame);
                var authoring = frame.GetComponent<ChunkAuthoring>();
                authoring.height = height;
                authoring.role = ChunkRole.Normal;
                authoring.stageMask = StageMask.All;
                authoring.difficulty = 1;
                authoring.weight = 1f;
                authoring.requiresWallBounce = false;
                frame.chunkId = ChunkAuthoringMenu.Sanitize(id);
                frame.biomeIndex = biome;
                frame.allBiomes = false;
                frame.sourcePrefab = null;
                ChunkAuthoringScene.RefreshFrame(frame);
                ChunkAuthoringMenu.Select(frame);
            };
        }
    }

    public class SaveChunkWindow : EditorWindow
    {
        private SerializedObject authoringObject, frameObject;

        private void OnGUI()
        {
            var frame = ChunkAuthoringScene.FindFrame();
            if (frame == null) { EditorGUILayout.HelpBox("Chưa mở scene vẽ chunk.", MessageType.Warning); return; }
            authoringObject = new SerializedObject(frame.GetComponent<ChunkAuthoring>());
            frameObject = new SerializedObject(frame);
            authoringObject.Update();
            frameObject.Update();
            EditorGUILayout.PropertyField(frameObject.FindProperty("chunkId"), new GUIContent("Tên chunk"));
            EditorGUILayout.PropertyField(frameObject.FindProperty("biomeIndex"), new GUIContent("Biome (0 Garden, 1 Ice, 2 Lava)"));
            EditorGUILayout.PropertyField(frameObject.FindProperty("allBiomes"), new GUIContent("Dùng cho mọi biome"));
            EditorGUILayout.PropertyField(authoringObject.FindProperty("role"), new GUIContent("Loại chunk (Start/Normal/Checkpoint/Top)"));
            EditorGUILayout.PropertyField(authoringObject.FindProperty("difficulty"), new GUIContent("Độ khó (1-3)"));
            EditorGUILayout.PropertyField(authoringObject.FindProperty("weight"), new GUIContent("Trọng số rút ngẫu nhiên"));
            EditorGUILayout.PropertyField(authoringObject.FindProperty("stageMask"), new GUIContent("Loại ải được dùng"));
            EditorGUILayout.PropertyField(authoringObject.FindProperty("requiresWallBounce"), new GUIContent("Cần nảy tường"));
            authoringObject.ApplyModifiedProperties();
            frameObject.ApplyModifiedProperties();
            if (GUILayout.Button("Validate")) ChunkAuthoringMenu.Validate(true);
            if (GUILayout.Button("Lưu chunk")) EditorApplication.delayCall += () => { if (ChunkAuthoringMenu.Save(frame)) Close(); };
        }
    }
}
