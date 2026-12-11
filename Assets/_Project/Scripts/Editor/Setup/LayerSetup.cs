using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Setup
{
    /// <summary>Tên layer physics của gameplay + menu tạo layer và ma trận va chạm.</summary>
    public static class LayerSetup
    {
        public const string Ground = "Ground";
        public const string Wall = "Wall";
        public const string Player = "Player";
        public const string Enemy = "Enemy";
        public const string Pickup = "Pickup";
        public const string Hazard = "Hazard";

        private static readonly string[] NewLayers = { Wall, Player, Enemy, Pickup, Hazard };
        private const int FirstUserLayer = 8;
        private const int LayerCount = 32;

        [MenuItem("Poinpy/Setup/Configure Layers", priority = 3)]
        public static void Configure()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");

            foreach (var name in NewLayers)
            {
                if (LayerMask.NameToLayer(name) >= 0) continue;
                var slot = FindFreeSlot(layers);
                if (slot < 0)
                {
                    Debug.LogError($"[LayerSetup] Hết slot layer cho '{name}'.");
                    continue;
                }
                layers.GetArrayElementAtIndex(slot).stringValue = name;
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();

            ApplyCollisionMatrix();
            AssetDatabase.SaveAssets();
            Debug.Log("[Poinpy] Đã cấu hình layer: " + string.Join(", ", NewLayers) + " + ma trận va chạm.");
        }

        public static int LayerOf(string name)
        {
            var layer = LayerMask.NameToLayer(name);
            if (layer < 0) throw new System.InvalidOperationException($"Chưa có layer '{name}' – chạy menu Poinpy/Setup/Configure Layers.");
            return layer;
        }

        public static LayerMask MaskOf(params string[] names)
        {
            var mask = 0;
            foreach (var n in names) mask |= 1 << LayerOf(n);
            return mask;
        }

        private static int FindFreeSlot(SerializedProperty layers)
        {
            for (var i = FirstUserLayer; i < LayerCount && i < layers.arraySize; i++)
            {
                if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) return i;
            }
            return -1;
        }

        /// <summary>Pickup và Hazard chỉ va Player; Enemy không va Enemy.</summary>
        private static void ApplyCollisionMatrix()
        {
            var player = LayerOf(Player);
            var enemy = LayerOf(Enemy);
            foreach (var triggerLayer in new[] { LayerOf(Pickup), LayerOf(Hazard) })
            {
                for (var other = 0; other < LayerCount; other++)
                    Physics2D.IgnoreLayerCollision(triggerLayer, other, other != player);
            }
            Physics2D.IgnoreLayerCollision(enemy, enemy, true);
        }
    }
}
