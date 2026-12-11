using System;

namespace Poinpy.Run
{
    /// <summary>Một ô Ground trong chunk, toạ độ ô cục bộ: x trong lòng màn, y từ 0 (đáy chunk) lên.</summary>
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
