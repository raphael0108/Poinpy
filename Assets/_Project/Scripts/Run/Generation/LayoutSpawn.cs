using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Run
{
    public class LayoutSpawn
    {
        public const float MovingHazardColliderOffsetY = 12f / 19f;

        public SpawnKind Kind;
        public Vector2Int Cell;
        public MarkerAnchor Anchor;
        public Vector2 Position;
        public Vector2Int Travel;
        public FruitType Fruit;
        public int Tag;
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

        public bool OccupiesSurface =>
            Anchor == MarkerAnchor.Surface && (Kind == SpawnKind.Enemy || Kind == SpawnKind.StaticHazard || Kind == SpawnKind.MovingHazard);
    }
}
