namespace Poinpy.Run
{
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
