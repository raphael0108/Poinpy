using System.IO;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>Một dải animation ngang (1 dòng manifest), đã resolve ra asset path.</summary>
    public class StripEntry
    {
        public string AssetPath;
        public int Frames;
        public int CellWidth;
        public int CellHeight;
        /// <summary>Số cột trong ảnh (= strip_w / cell_w); tutorial = Frames.</summary>
        public int Columns;
        public SpriteAlignment Alignment;
        /// <summary>null khi manifest ghi "-" (không tạo clip, ví dụ trạng thái nút).</summary>
        public float? Fps;
        public bool Loop;
        /// <summary>null khi manifest không có cột ppu (tutorial) → lấy theo ArtImportRules.</summary>
        public float? PixelsPerUnit;

        public int Rows => Columns <= 0 ? 1 : (Frames + Columns - 1) / Columns;
        public int TextureHeight => Rows * CellHeight;
        public string FileName => Path.GetFileNameWithoutExtension(AssetPath);
        public bool HasClip => Fps.HasValue && Fps.Value > 0f;
    }
}
