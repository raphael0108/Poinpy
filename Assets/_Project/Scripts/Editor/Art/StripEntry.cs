using System.IO;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    public class StripEntry
    {
        public string AssetPath;
        public int Frames;
        public int CellWidth;
        public int CellHeight;
        public int Columns;
        public SpriteAlignment Alignment;
        public float? Fps;
        public bool Loop;
        public float? PixelsPerUnit;

        public int Rows => Columns <= 0 ? 1 : (Frames + Columns - 1) / Columns;
        public int TextureHeight => Rows * CellHeight;
        public string FileName => Path.GetFileNameWithoutExtension(AssetPath);
        public bool HasClip => Fps.HasValue && Fps.Value > 0f;
    }
}
