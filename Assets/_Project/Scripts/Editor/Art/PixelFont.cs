using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>Font bitmap 3×5 (A–Z, 0–9, _ - .) để ghi tên file lên contact sheet, không cần font asset.</summary>
    public static class PixelFont
    {
        public const int GlyphWidth = 3;
        public const int GlyphHeight = 5;

        private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            { '0', "111101101101111" }, { '1', "010110010010111" }, { '2', "111001111100111" },
            { '3', "111001111001111" }, { '4', "101101111001001" }, { '5', "111100111001111" },
            { '6', "111100111101111" }, { '7', "111001001001001" }, { '8', "111101111101111" },
            { '9', "111101111001111" },
            { 'A', "010101111101101" }, { 'B', "110101110101110" }, { 'C', "011100100100011" },
            { 'D', "110101101101110" }, { 'E', "111100110100111" }, { 'F', "111100110100100" },
            { 'G', "011100101101011" }, { 'H', "101101111101101" }, { 'I', "111010010010111" },
            { 'J', "001001001101010" }, { 'K', "101101110101101" }, { 'L', "100100100100111" },
            { 'M', "101111111101101" }, { 'N', "110101101101101" }, { 'O', "010101101101010" },
            { 'P', "110101110100100" }, { 'Q', "010101101110011" }, { 'R', "110101110101101" },
            { 'S', "011100010001110" }, { 'T', "111010010010010" }, { 'U', "101101101101111" },
            { 'V', "101101101101010" }, { 'W', "101101111111101" }, { 'X', "101101010101101" },
            { 'Y', "101101010010010" }, { 'Z', "111001010100111" },
            { '_', "000000000000111" }, { '-', "000000111000000" }, { '.', "000000000000010" },
        };

        /// <summary>Số pixel ngang của 1 ký tự (kể cả khoảng cách) ở tỉ lệ <paramref name="scale"/>.</summary>
        public static int Advance(int scale) => (GlyphWidth + 1) * scale;

        public static int LineHeight(int scale) => (GlyphHeight + 1) * scale;

        /// <summary>Vẽ chữ (in hoa) vào buffer, (x, yTop) là góc trên trái, gốc buffer ở dưới trái.</summary>
        public static void Draw(Color32[] pixels, int width, int height, string text, int x, int yTop, int scale, Color32 color)
        {
            foreach (var raw in text.ToUpperInvariant())
            {
                if (Glyphs.TryGetValue(raw, out var glyph))
                {
                    for (var gy = 0; gy < GlyphHeight; gy++)
                    for (var gx = 0; gx < GlyphWidth; gx++)
                    {
                        if (glyph[gy * GlyphWidth + gx] != '1') continue;
                        for (var sy = 0; sy < scale; sy++)
                        for (var sx = 0; sx < scale; sx++)
                        {
                            var px = x + gx * scale + sx;
                            var py = yTop - (gy * scale + sy);
                            if (px >= 0 && px < width && py >= 0 && py < height)
                                pixels[py * width + px] = color;
                        }
                    }
                }
                x += Advance(scale);
            }
        }
    }
}
