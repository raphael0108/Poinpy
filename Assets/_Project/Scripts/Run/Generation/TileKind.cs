namespace Poinpy.Run
{
    /// <summary>Loại ô Ground: chỉ quyết định tile vẽ; về vật lý mọi ô Ground đều là platform một chiều.</summary>
    public enum TileKind
    {
        GroundTop = 0,
        GroundFill = 1,
        Platform = 2,
    }
}
