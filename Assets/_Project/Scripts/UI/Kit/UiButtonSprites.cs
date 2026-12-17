using System;
using UnityEngine;

namespace Poinpy.UI
{
    [Serializable]
    public struct UiButtonSprites
    {
        public Sprite normal;
        public Sprite pressed;
        public Sprite disabled;

        public bool IsComplete => normal != null && pressed != null && disabled != null;
    }
}
