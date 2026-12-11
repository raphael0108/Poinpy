namespace Poinpy.Run
{
    /// <summary>Một chunk đã được xếp vào ải: <see cref="OriginY"/> = y thế giới của đáy chunk.</summary>
    public class ChunkPlacement
    {
        public ChunkDefinition Chunk;
        public int OriginY;

        public ChunkPlacement(ChunkDefinition chunk, int originY)
        {
            Chunk = chunk;
            OriginY = originY;
        }
    }
}
