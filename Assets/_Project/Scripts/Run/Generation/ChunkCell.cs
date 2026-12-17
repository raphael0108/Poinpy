using System;

namespace Poinpy.Run
{
    [Serializable]
    public struct ChunkCell
    {
        public int x;
        public int y;
        public TileKind kind;

        public ChunkCell(int x, int y, TileKind kind)
        {
            this.x = x;
            this.y = y;
            this.kind = kind;
        }
    }
}
