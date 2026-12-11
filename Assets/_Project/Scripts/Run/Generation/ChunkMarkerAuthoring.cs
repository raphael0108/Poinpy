using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Marker trong prefab chunk. Ô của marker = floor(localPosition) (đặt tâm object ở giữa ô). Với
    /// <see cref="MarkerKind.MovingHazard"/>, <see cref="travel"/> là biên độ di chuyển (ô, mỗi phía).
    /// </summary>
    public class ChunkMarkerAuthoring : MonoBehaviour
    {
        public MarkerKind kind = MarkerKind.Slot;
        public MarkerAnchor anchor = MarkerAnchor.Surface;
        public Vector2Int travel;
        [Tooltip("TutorialZone: zoneId. Enemy/Hazard: chỉ số prefab biome + 1 (0 = tự chọn).")]
        public int tag;

        public Vector2Int Cell => new Vector2Int(Mathf.FloorToInt(transform.localPosition.x), Mathf.FloorToInt(transform.localPosition.y));

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = GizmoColor(kind);
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            if (kind == MarkerKind.MovingHazard && travel != Vector2Int.zero)
                Gizmos.DrawWireCube(transform.position, new Vector3(travel.x * 2f + 1f, travel.y * 2f + 1f, 0f));
        }

        private static Color GizmoColor(MarkerKind k)
        {
            switch (k)
            {
                case MarkerKind.Slot: return Color.white;
                case MarkerKind.Fruit: return new Color(1f, 0.6f, 0.2f);
                case MarkerKind.Coin: return Color.yellow;
                case MarkerKind.Enemy: return Color.magenta;
                case MarkerKind.StaticHazard:
                case MarkerKind.MovingHazard: return Color.red;
                case MarkerKind.Checkpoint: return Color.cyan;
                case MarkerKind.Portal: return new Color(0.6f, 0.3f, 1f);
                case MarkerKind.TutorialZone: return new Color(0.2f, 1f, 0.4f);
                default: return Color.green;
            }
        }
#endif
    }
}
