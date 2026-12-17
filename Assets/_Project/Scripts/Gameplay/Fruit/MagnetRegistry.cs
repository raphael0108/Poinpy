using System.Collections.Generic;

namespace Poinpy.Gameplay
{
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
