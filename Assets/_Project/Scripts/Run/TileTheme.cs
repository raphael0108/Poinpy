using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Run
{
    /// <summary>
    /// Bộ tile của một biome. Biome mới ban đầu dùng tile Khu Vườn + <see cref="tint"/> (đổi màu trước);
    /// khi có tile riêng chỉ cần gán vào đây.
    /// </summary>
    [Serializable]
    public class TileTheme
    {
        public TileBase groundTop;
        public TileBase groundFill;
        public TileBase platformTop;
        public TileBase wall;
        [Tooltip("Màu nhân vào Tilemap.color (trắng = giữ nguyên).")]
        public Color tint = Color.white;
        [Tooltip("Palette swap: chuyển tile + nền sang thang xám rồi ánh xạ shadow→light (nhân màu không đổi được xanh lá thành băng).")]
        public bool gradientMap;
        public Color gradientShadow = new Color(0.3f, 0.5f, 0.78f);
        public Color gradientLight = new Color(0.95f, 0.99f, 1f);

        [Header("Trang trí (lớp parallax) lùi về nền – xem DecorTone")]
        [Tooltip("1 = giữ màu gốc, 0 = xám. Giảm để hoa/cây trang trí không tranh nổi với quái.")]
        [Range(0f, 1f)] public float decorSaturation = 0.5f;
        [Tooltip("Nhân độ sáng (1 = giữ). < 1 = tối nhẹ.")]
        [Range(0.3f, 1f)] public float decorBrightness = 0.8f;
    }
}
