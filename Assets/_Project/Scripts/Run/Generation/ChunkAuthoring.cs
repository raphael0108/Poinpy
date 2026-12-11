using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Gắn ở gốc prefab chunk (<c>Prefabs/Chunks/&lt;Id&gt;.prefab</c>): thẻ của chunk. Menu <c>Poinpy/Chunks/Bake Chunks</c>
    /// đọc prefab này (tilemap Ground + <see cref="ChunkMarkerAuthoring"/> con) rồi ghi <see cref="ChunkDefinition"/>.
    /// Gốc prefab = góc dưới-giữa chunk: ô (x, y) nằm ở [x, x+1] × [y, y+1].
    /// </summary>
    public class ChunkAuthoring : MonoBehaviour
    {
        public ChunkRole role = ChunkRole.Normal;
        public StageMask stageMask = StageMask.All;
        [Tooltip("Bit i = biome thứ i được dùng; 0 = mọi biome.")]
        public int biomeMask;
        [Range(1, 3)] public int difficulty = 1;
        public float weight = 1f;
        [Tooltip("Chiều cao chunk (ô).")]
        public int height = 8;
        [Tooltip("Cần nảy tường mới tới được tầng kế (tick tay).")]
        public bool requiresWallBounce;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 1f, 1f, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, height * 0.5f, 0f), new Vector3(10f, height, 0f));
        }
#endif
    }
}
