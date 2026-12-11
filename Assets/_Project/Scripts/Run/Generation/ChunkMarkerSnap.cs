using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Đi kèm <see cref="ChunkMarkerAuthoring"/> trên prefab marker: kéo thả trong Scene view tự bắt dính vào giữa ô lưới
    /// (chỉ chạy trong Editor, ngoài Play Mode). <see cref="enemyPrefab"/>: quái chỉ định (tag được tính lúc Save theo biome).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(ChunkMarkerAuthoring))]
    public class ChunkMarkerSnap : MonoBehaviour
    {
        [Tooltip("Chỉ Enemy: prefab quái trong Prefabs/Gameplay (rỗng = tự chọn theo ô).")]
        public GameObject enemyPrefab;

        public static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Floor(p.x) + 0.5f, Mathf.Floor(p.y) + 0.5f, 0f);

#if UNITY_EDITOR
        private void Update()
        {
            if (Application.isPlaying || !transform.hasChanged) return;
            transform.hasChanged = false;
            var snapped = Snap(transform.position);
            if (snapped != transform.position) transform.position = snapped;
        }
#endif
    }
}
