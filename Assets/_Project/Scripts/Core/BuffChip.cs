using UnityEngine;

namespace Poinpy.Core
{
    public readonly struct BuffChip
    {
        public readonly Sprite Icon;
        public readonly int Count;
        public readonly bool Spent;

        public BuffChip(Sprite icon, int count, bool spent)
        {
            Icon = icon;
            Count = count;
            Spent = spent;
        }
    }
}
