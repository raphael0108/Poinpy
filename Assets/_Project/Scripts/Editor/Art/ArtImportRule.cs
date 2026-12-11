using UnityEngine;

namespace Poinpy.Editor.Art
{
    public enum ArtImportMode
    {
        /// <summary>Sprite Mode Single.</summary>
        Single,
        /// <summary>Dải trong Animation_Strips – ppu/pivot/cắt theo Strips_Manifest.</summary>
        Strip,
        /// <summary>Dải tutorial – pivot/cắt theo Tutorial_Animation_Manifest, ppu theo rule.</summary>
        TutorialStrip
    }

    /// <summary>1 dòng ArtImportRules.csv: quy tắc import cho 1 thư mục (tính từ Assets/Art/Poinpy).</summary>
    public class ArtImportRule
    {
        public string Folder;
        /// <summary>null = lấy từ manifest.</summary>
        public float? PixelsPerUnit;
        /// <summary>null = lấy từ manifest.</summary>
        public SpriteAlignment? Alignment;
        public ArtImportMode Mode;
    }
}
