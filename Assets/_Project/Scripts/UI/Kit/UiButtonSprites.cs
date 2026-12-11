using System;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Ba trạng thái của một nút (Sprite Swap). Hover bỏ vì mobile.</summary>
    [Serializable]
    public struct UiButtonSprites
    {
        public Sprite normal;
        public Sprite pressed;
        public Sprite disabled;

        public bool IsComplete => normal != null && pressed != null && disabled != null;
    }
}
