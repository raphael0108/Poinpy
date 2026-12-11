namespace Poinpy.Run
{
    /// <summary>Một ô Ground trong ải đã dựng, toạ độ ô thế giới.</summary>
    public readonly struct LayoutCell
    {
        public readonly int X;
        public readonly int Y;
        public readonly TileKind Kind;

        public LayoutCell(int x, int y, TileKind kind)
        {
            X = x;
            Y = y;
            Kind = kind;
        }
    }
}
