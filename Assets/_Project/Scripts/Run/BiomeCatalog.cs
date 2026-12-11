using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>Danh sách biome theo thứ tự mở khoá: Khu Vườn → Băng Tuyết → Dung Nham.</summary>
    [CreateAssetMenu(menuName = "Poinpy/Biome Catalog", fileName = "BiomeCatalog")]
    public class BiomeCatalog : ScriptableObject
    {
        public const string AssetPath = "Assets/_Project/Data/Biomes/BiomeCatalog.asset";

        public BiomeConfig[] biomes;

        public int Count => biomes != null ? biomes.Length : 0;

        /// <summary>Biome ở chỉ số <paramref name="index"/> (kẹp vào khoảng hợp lệ); null nếu catalog rỗng.</summary>
        public BiomeConfig Get(int index)
        {
            if (Count == 0) return null;
            return biomes[Mathf.Clamp(index, 0, Count - 1)];
        }
    }
}
