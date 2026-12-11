using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>Thông số import cuối cùng cho 1 texture (rule + manifest đã gộp).</summary>
    public class ArtImportSettings
    {
        public float PixelsPerUnit;
        /// <summary>Point cho pixel-art trong thế giới game; Bilinear cho sprite icon UI (không răng cưa khi scale).</summary>
        public FilterMode Filter = FilterMode.Point;
        public SpriteAlignment Alignment;
        public bool Multiple;
        /// <summary>Khác null khi là dải animation.</summary>
        public StripEntry Strip;
        public string RuleFolder;
    }
}
