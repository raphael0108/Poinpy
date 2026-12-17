using System;
using UnityEngine;

namespace Poinpy.Run
{
    [Serializable]
    public struct ChunkMarker
    {
        public MarkerKind kind;
        public Vector2Int cell;
        public MarkerAnchor anchor;
        public Vector2Int travel;
        public int tag;

        public ChunkMarker(MarkerKind kind, Vector2Int cell, MarkerAnchor anchor = MarkerAnchor.Surface, Vector2Int travel = default, int tag = 0)
        {
            this.kind = kind;
            this.cell = cell;
            this.anchor = anchor;
            this.travel = travel;
            this.tag = tag;
        }
    }
}
