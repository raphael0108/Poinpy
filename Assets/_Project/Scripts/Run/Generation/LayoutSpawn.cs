using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Một đối tượng đã được quyết định trong ải. <see cref="Position"/>: đối tượng đứng trên mặt
    /// (<see cref="MarkerAnchor.Surface"/>) = giữa đáy ô (pivot chân); lơ lửng = tâm ô (bẫy di động lơ lửng: pivot hạ xuống để tâm collider = tâm ô).
    /// </summary>
    public class LayoutSpawn
    {
        /// <summary>
        /// Prefab MovingHazard_* đã dịch collider lên 12/19 u so với pivot (chân) → bẫy lơ lửng phải hạ pivot đúng
        /// bằng đó để tâm collider trùng tâm ô.
        /// </summary>
        public const float MovingHazardColliderOffsetY = 12f / 19f;

        public SpawnKind Kind;
        public Vector2Int Cell;
        public MarkerAnchor Anchor;
        public Vector2 Position;
        /// <summary>Biên độ di chuyển (ô, mỗi phía) – chỉ MovingHazard.</summary>
        public Vector2Int Travel;
        public FruitType Fruit;
        /// <summary>TutorialZone = zoneId; quái/bẫy = chỉ số prefab biome + 1 (0 = tự chọn).</summary>
        public int Tag;
        /// <summary>Hành vi của quái đã chọn (chỉ Enemy; mặc định đi tuần). Đặt bởi <see cref="SpawnResolver"/> khi biết biome.</summary>
        public EnemyBehavior Behavior;

        public LayoutSpawn(SpawnKind kind, Vector2Int cell, MarkerAnchor anchor)
        {
            Kind = kind;
            Cell = cell;
            Anchor = anchor;
            Position = anchor == MarkerAnchor.Surface
                ? new Vector2(cell.x + 0.5f, cell.y)
                : new Vector2(cell.x + 0.5f, cell.y + 0.5f - (kind == SpawnKind.MovingHazard ? MovingHazardColliderOffsetY : 0f));
        }

        /// <summary>Quái / bẫy chiếm ô thân trên mặt platform (tính vào luật "ô đáp an toàn").</summary>
        public bool OccupiesSurface =>
            Anchor == MarkerAnchor.Surface && (Kind == SpawnKind.Enemy || Kind == SpawnKind.StaticHazard || Kind == SpawnKind.MovingHazard);
    }
}
