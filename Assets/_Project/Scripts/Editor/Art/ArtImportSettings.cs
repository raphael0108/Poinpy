using UnityEngine;

namespace Poinpy.Editor.Art
{
    public class ArtImportSettings
    {
        public float PixelsPerUnit;
        public FilterMode Filter = FilterMode.Point;
        public SpriteAlignment Alignment;
        public bool Multiple;
        public StripEntry Strip;
        public string RuleFolder;
    }
}
