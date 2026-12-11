using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>Một icon buff trên HUD: hình, số lần cộng dồn (hoặc mạng còn lại), đã dùng hết (mờ đi).</summary>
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
