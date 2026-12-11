using System.Linq;
using Poinpy.Core;
using Poinpy.Editor.Art;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Poinpy.Editor.Setup
{
    /// <summary>Tạo GameBalance.asset, scene Boot/Hub/Game/Tutorial và Build Settings Boot → Hub → Game.</summary>
    public static class ProjectSetupMenu
    {
        private static readonly Color BootColor = new Color(0.05f, 0.05f, 0.08f);
        private static readonly Color HubColor = new Color(0.25f, 0.55f, 0.85f);
        private static readonly Color GameColor = new Color(0.35f, 0.7f, 0.35f);

        [MenuItem("Poinpy/Setup/Create GameBalance Asset", priority = 1)]
        public static GameBalance CreateOrGetGameBalance()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            if (balance != null)
            {
                Selection.activeObject = balance;
                return balance;
            }

            AnimationGenerator.EnsureFolder(System.IO.Path.GetDirectoryName(GameBalance.AssetPath));
            balance = ScriptableObject.CreateInstance<GameBalance>();
            AssetDatabase.CreateAsset(balance, GameBalance.AssetPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = balance;
            Debug.Log($"[Poinpy] Đã tạo {GameBalance.AssetPath}");
            return balance;
        }

        [MenuItem("Poinpy/Setup/Build Scenes", priority = 2)]
        private static void BuildScenesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var exists = SceneLoader.BuildOrder.Any(id => System.IO.File.Exists(SceneLoader.GetScenePath(id)));
            if (exists && !EditorUtility.DisplayDialog("Poinpy – Build Scenes",
                    "Scene Boot/Hub/Game/Tutorial đã tồn tại. Tạo lại sẽ ghi đè nội dung của chúng.", "Ghi đè", "Huỷ"))
                return;

            BuildScenes();
            EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Boot));
        }

        public static void BuildScenes()
        {
            var balance = CreateOrGetGameBalance();
            AnimationGenerator.EnsureFolder(SceneLoader.ScenesFolder);

            // Boot: Bootstrap giữ GameBalance rồi load Hub.
            var boot = NewScene();
            CreateCamera(BootColor);
            var bootstrap = new GameObject("Bootstrap").AddComponent<Bootstrap>();
            var so = new SerializedObject(bootstrap);
            so.FindProperty("balance").objectReferenceValue = balance;
            var skinCatalog = AssetDatabase.LoadAssetAtPath<Poinpy.Meta.SkinCatalog>(Poinpy.Meta.SkinCatalog.AssetPath);
            if (skinCatalog != null) so.FindProperty("skinCatalog").objectReferenceValue = skinCatalog;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(boot, SceneLoader.GetScenePath(SceneId.Boot));

            foreach (var (id, color) in new[] { (SceneId.Hub, HubColor), (SceneId.Game, GameColor) })
            {
                var scene = NewScene();
                CreateCamera(color);
                EditorSceneManager.SaveScene(scene, SceneLoader.GetScenePath(id));
            }

            // Tutorial: bản tạm có nút Hoàn thành (Poinpy.Editor.Build.TutorialSceneBuilder).
            Poinpy.Editor.Build.TutorialSceneBuilder.Build();

            EditorBuildSettings.scenes = SceneLoader.BuildOrder
                .Select(id => new EditorBuildSettingsScene(SceneLoader.GetScenePath(id), true))
                .ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Poinpy] Đã tạo scene Boot/Hub/Game/Tutorial và Build Settings: " +
                      string.Join(" → ", SceneLoader.BuildOrder));
        }

        private static UnityEngine.SceneManagement.Scene NewScene() =>
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        public static Camera CreateCamera(Color background, float orthographicSize = 5f)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthographicSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            go.AddComponent<AudioListener>();
            return cam;
        }
    }
}
