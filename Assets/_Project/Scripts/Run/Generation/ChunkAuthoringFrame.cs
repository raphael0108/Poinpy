using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Gắn ở gốc scene <c>ChunkAuthoring.unity</c> cùng <see cref="ChunkAuthoring"/>: thông tin riêng của khung vẽ
    /// (biome đang vẽ, bề rộng) + vẽ khung viền / lưới ô / ô lỗi trong Scene view. Menu <c>Poinpy/Chunk/</c> đọc/ghi component này.
    /// Gốc = góc dưới-giữa chunk, ô (x, y) nằm ở [x, x+1] × [y, y+1].
    /// </summary>
    [RequireComponent(typeof(ChunkAuthoring))]
    public class ChunkAuthoringFrame : MonoBehaviour
    {
        public string chunkId = "MyChunk";
        [Tooltip("Chỉ số biome trong BiomeCatalog (0 Garden, 1 Ice, 2 Lava…): quyết định tile hiển thị và tên quái.")]
        public int biomeIndex;
        [Tooltip("Bật = chunk dùng cho MỌI biome (không được đặt quái chỉ định loại).")]
        public bool allBiomes;
        [Tooltip("Số cột chơi (= GameBalance.chunkWidthCells). Đừng sửa tay.")]
        public int widthCells = 10;
        [Tooltip("Đường dẫn prefab chunk đang sửa (rỗng = chunk mới).")]
        public string sourcePrefab;
        /// <summary>Các ô lỗi của lần Validate gần nhất (vẽ khung đỏ).</summary>
        [HideInInspector] public List<Vector2Int> errorCells = new List<Vector2Int>();

        public int MinX => -(widthCells / 2);
        public int MaxX => MinX + widthCells - 1;
        public int Height => GetComponent<ChunkAuthoring>().height;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var h = Height;
            var left = MinX;
            var right = MaxX + 1;
            Gizmos.matrix = transform.localToWorldMatrix;

            Gizmos.color = new Color(1f, 1f, 1f, 0.12f);
            for (var x = left; x <= right; x++) Gizmos.DrawLine(new Vector3(x, 0f), new Vector3(x, h));
            for (var y = 0; y <= h; y++) Gizmos.DrawLine(new Vector3(left, y), new Vector3(right, y));

            Gizmos.color = new Color(0.6f, 0.6f, 0.65f, 0.25f); // cột tường (ngoài khung chơi)
            Gizmos.DrawCube(new Vector3(left - 0.5f, h * 0.5f), new Vector3(1f, h, 0f));
            Gizmos.DrawCube(new Vector3(right + 0.5f, h * 0.5f), new Vector3(1f, h, 0f));

            Gizmos.color = Color.cyan; // khung chunk chuẩn
            Gizmos.DrawWireCube(new Vector3((left + right) * 0.5f, h * 0.5f), new Vector3(right - left, h, 0f));

            Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.9f);
            foreach (var c in errorCells)
                Gizmos.DrawWireCube(new Vector3(c.x + 0.5f, c.y + 0.5f), new Vector3(0.95f, 0.95f, 0f));

            for (var y = 0; y < h; y++)
                UnityEditor.Handles.Label(transform.TransformPoint(new Vector3(left - 1.4f, y + 0.8f)), y.ToString());
            UnityEditor.Handles.Label(transform.TransformPoint(new Vector3(left, h + 0.8f)), $"{chunkId}  {widthCells}×{h} ô");
        }
#endif
    }
}
