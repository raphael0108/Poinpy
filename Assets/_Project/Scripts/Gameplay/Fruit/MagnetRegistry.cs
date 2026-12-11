using System.Collections.Generic;

namespace Poinpy.Gameplay
{
    /// <summary>Danh sách vật nhặt đang sống; <see cref="FruitMagnet"/> duyệt thay vì quét vật lý mỗi khung.</summary>
    public static class MagnetRegistry
    {
        public static readonly List<IMagnetic> Items = new List<IMagnetic>();

        public static void Register(IMagnetic item)
        {
            if (!Items.Contains(item)) Items.Add(item);
        }

        public static void Unregister(IMagnetic item) => Items.Remove(item);
    }
}
