using Poinpy.Core;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Build
{
    /// <summary>Tạo <c>Data/Resources/AdConfig.asset</c> (ID test của Google, ID thật để trống). Không ghi đè asset đã có (giữ ID thật người dùng đã điền).</summary>
    internal static class AdConfigBuilder
    {
        public const string AssetPath = "Assets/_Project/Data/Resources/AdConfig.asset";

        [MenuItem("Poinpy/Build/Ad Config")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<AdConfig>(AssetPath) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AdConfig>(), AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AdConfigBuilder] Đã tạo {AssetPath} (ID test). Điền ID thật khi tích hợp AdMob.");
        }

        public static void BuildBatch() => Build();
    }
}
