using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Run
{
    /// <summary>
    /// Một đối tượng đã được quyết định trong ải. <see cref="Position"/>: đối tượng đứng trên mặt
    /// (<see cref="MarkerAnchor.Surface"/>) = giữa đáy ô (pivot chân); lơ lửng = tâm ô.
    /// </summary>
    public class LayoutSpawn
    {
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
                : new Vector2(cell.x + 0.5f, cell.y + 0.5f);
        }

        /// <summary>Quái / bẫy chiếm ô thân trên mặt platform (tính vào luật "ô đáp an toàn").</summary>
        public bool OccupiesSurface =>
            Anchor == MarkerAnchor.Surface && (Kind == SpawnKind.Enemy || Kind == SpawnKind.StaticHazard || Kind == SpawnKind.MovingHazard);
    }
}
