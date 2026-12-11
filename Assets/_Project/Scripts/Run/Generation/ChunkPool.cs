using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>Danh sách chunk dùng để sinh ải (ghi bởi <c>Poinpy/Chunks/Bake Chunks</c>).</summary>
    [CreateAssetMenu(menuName = "Poinpy/Chunk Pool", fileName = "ChunkPool")]
    public class ChunkPool : ScriptableObject
    {
        public const string AssetPath = "Assets/_Project/Data/Chunks/ChunkPool.asset";

        public List<ChunkDefinition> chunks = new List<ChunkDefinition>();
    }
}
