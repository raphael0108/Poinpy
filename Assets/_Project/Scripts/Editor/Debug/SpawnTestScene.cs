using System.IO;
using Poinpy.Core.Debugging;
using Poinpy.Editor.Art;
using Poinpy.Editor.Setup;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Poinpy.Editor.DebugTools
{
    /// <summary>
    /// Scene kiểm tra animation: Classic_Cat + Slime ở giữa (tự chuyển state), hàng dưới là 7 skin còn lại
    /// và 2 boss chạy Idle. Không nằm trong Build Settings.
    /// </summary>
    public static class SpawnTestScene
    {
        public const string ScenePath = "Assets/_Project/Scenes/Debug/AnimTest.unity";
        private const float SecondsPerState = 2f;

        private static readonly string[] OtherSkins =
        {
            "Sakura_Cat", "Galaxy_Cat", "Golden_King", "Panda_Poinpy", "Dino_Poinpy", "Devil_Poinpy", "Angel_Poinpy",
        };

        [MenuItem("Poinpy/Debug/Spawn Test Scene", priority = 100)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!File.Exists(AnimationGenerator.Player.ControllerPath) || !File.Exists(AnimationGenerator.Enemy.ControllerPath))
            {
                Debug.Log("[SpawnTestScene] Chưa có controller – chạy Generate Animations trước.");
                AnimationGenerator.GenerateAll();
            }

            Build();
        }

        public static void Build()
        {
            AnimationGenerator.EnsureFolder(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProjectSetupMenu.CreateCamera(new Color(0.55f, 0.8f, 0.95f), 7f);

            var player = AnimationGenerator.Player;
            var enemy = AnimationGenerator.Enemy;
            var boss = AnimationGenerator.Boss;

            Spawn("Classic_Cat", player.OverridePath("Classic_Cat"), new Vector3(-2f, -3.5f, 0f), player.StateNames);
            Spawn("Slime", enemy.OverridePath("Slime"), new Vector3(2f, -3.5f, 0f), enemy.StateNames);

            for (var i = 0; i < OtherSkins.Length; i++)
            {
                var x = -6f + i * 2f;
                Spawn(OtherSkins[i], player.OverridePath(OtherSkins[i]), new Vector3(x, -6.5f, 0f), new[] { "Idle" });
            }

            Spawn("Bat_King", boss.OverridePath("Bat_King"), new Vector3(-5f, -0.5f, 0f), boss.StateNames);
            Spawn("Lava_Golem", boss.OverridePath("Lava_Golem"), new Vector3(5f, -0.5f, 0f), boss.StateNames);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[SpawnTestScene] Đã tạo {ScenePath} – bấm Play để xem animation.");
        }

        private static void Spawn(string name, string controllerPath, Vector3 position, string[] states)
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
            if (controller == null)
            {
                Debug.LogError($"[SpawnTestScene] Không thấy {controllerPath} – chạy Poinpy/Art/Generate Animations.");
                return;
            }

            var go = new GameObject(name);
            go.transform.position = position;
            go.AddComponent<SpriteRenderer>();
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            go.AddComponent<AnimatorStateCycler>().Configure(states, SecondsPerState);
        }
    }
}
