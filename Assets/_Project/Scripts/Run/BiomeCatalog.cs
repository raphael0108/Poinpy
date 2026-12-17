using UnityEngine;

namespace Poinpy.Run
{
    [CreateAssetMenu(menuName = "Poinpy/Biome Catalog", fileName = "BiomeCatalog")]
    public class BiomeCatalog : ScriptableObject
    {
        public const string AssetPath = "Assets/_Project/Data/Biomes/BiomeCatalog.asset";

        public BiomeConfig[] biomes;

        public int Count => biomes != null ? biomes.Length : 0;

        public BiomeConfig Get(int index)
        {
            if (Count == 0) return null;
            return biomes[Mathf.Clamp(index, 0, Count - 1)];
        }
    }
}
