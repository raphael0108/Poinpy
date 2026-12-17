using UnityEngine;

namespace Poinpy.Editor.Art
{
    public enum ArtImportMode
    {
        Single,
        Strip,
        TutorialStrip
    }

    public class ArtImportRule
    {
        public string Folder;
        public float? PixelsPerUnit;
        public SpriteAlignment? Alignment;
        public ArtImportMode Mode;
    }
}
