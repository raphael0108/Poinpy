using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Menu <c>Poinpy/Art/Clean Boss Edges</c>: dọn viền lem + chấm rời của Bat_King và Lava_Golem bằng <see cref="EdgeCleanup"/>.
    /// Ghi ĐÈ PNG gốc (giữ nguyên <c>.meta</c> → GUID + cách cắt frame không đổi); bản gốc sao lưu một lần ở <see cref="ArtPaths.BossBackupDir"/>.
    /// Chạy lại luôn xử lý từ bản sao lưu (đổi số liệu → kết quả xác định). Hitbox boss tính từ hình chữ nhật đặc nên được bảo toàn.
    /// Batchmode: <c>-executeMethod Poinpy.Editor.Art.BossEdgeCleaner.CleanBatch</c>.
    /// </summary>
    public static class BossEdgeCleaner
    {
        public static readonly string[] Bosses = { "Bat_King", "Lava_Golem" };

        /// <summary>Alpha dưới ngưỡng này (đều &lt; <see cref="OpaqueBounds.SolidAlpha"/>) → trong suốt hẳn.</summary>
        public const byte AlphaCutoff = 48;
        /// <summary>Cụm pixel rời nhỏ hơn số này (và không phải cụm lớn nhất của frame) → xoá.</summary>
        public const int MinIslandPixels = 16;

        private const int PreviewScale = 2;
        private static readonly Regex StripName = new Regex(@"_(\d+)f_(\d+)px\.png$", RegexOptions.IgnoreCase);

        [MenuItem("Poinpy/Art/Clean Boss Edges", priority = 14)]
        private static void Menu()
        {
            if (!EditorUtility.DisplayDialog("Poinpy – Clean Boss Edges",
                    "Ghi đè PNG của Bat_King + Lava_Golem (giữ .meta). Bản gốc sao lưu vào ArtSource~/BossOriginal/ (nếu chưa có).", "Dọn", "Huỷ"))
                return;
            CleanBatch();
        }

        public static void CleanBatch()
        {
            var report = new List<string>();
            foreach (var path in StripPaths())
                report.Add(CleanFile(path));
            AssetDatabase.Refresh();
            BuildBeforeAfterSheet();
            Debug.Log("[BossEdgeCleaner]\n" + string.Join("\n", report));
        }

        /// <summary>Mọi dải animation của các boss cần dọn (PNG hiện tại trong Assets).</summary>
        public static IEnumerable<string> StripPaths()
        {
            foreach (var boss in Bosses)
            {
                var dir = $"{ArtPaths.StripsRoot}/Bosses/{boss}";
                if (!Directory.Exists(dir)) continue;
                foreach (var file in Directory.GetFiles(dir, "BOSS_*_Strip_*.png").OrderBy(f => f, StringComparer.Ordinal))
                    yield return ArtPaths.Normalize(file);
            }
        }

        public static string BackupPathOf(string assetPath) =>
            $"{ArtPaths.BossBackupDir}/{ArtPaths.Normalize(assetPath).Substring(ArtPaths.StripsRoot.Length + 1)}";

        /// <summary>Các frame (hình chữ nhật pixel) của một dải theo tên file "…_Nf_Mpx.png".</summary>
        public static List<RectInt> FrameRects(string assetPath, int textureWidth, int textureHeight)
        {
            var match = StripName.Match(assetPath);
            if (!match.Success) throw new InvalidOperationException($"Tên dải không có dạng *_Nf_Mpx.png: {assetPath}");
            var frames = int.Parse(match.Groups[1].Value);
            var cell = int.Parse(match.Groups[2].Value);
            var columns = Mathf.Max(1, textureWidth / cell);
            var rects = new List<RectInt>();
            for (var i = 0; i < frames; i++)
            {
                var col = i % columns;
                var row = i / columns;
                rects.Add(new RectInt(col * cell, textureHeight - (row + 1) * cell, cell, cell)); // hàng 0 của dải ở trên cùng
            }
            return rects;
        }

        private static string CleanFile(string assetPath)
        {
            var backup = BackupPathOf(assetPath);
            if (!File.Exists(backup))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                File.Copy(assetPath, backup);
            }

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(backup))) throw new InvalidOperationException($"Không đọc được {backup}");
                var pixels = tex.GetPixels32();
                int faded = 0, islands = 0, islandPixels = 0, kept = 0;
                foreach (var frame in FrameRects(assetPath, tex.width, tex.height))
                {
                    var r = EdgeCleanup.Clean(pixels, tex.width, frame, AlphaCutoff, MinIslandPixels);
                    faded += r.FadedPixels;
                    islands += r.IslandsRemoved;
                    islandPixels += r.IslandPixels;
                    kept += r.ProtectedIslands;
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(assetPath, tex.EncodeToPNG());
                return $"{Path.GetFileName(assetPath)}: viền mờ {faded}px, chấm rời {islands} cụm ({islandPixels}px), giữ {kept} cụm (định hình hitbox).";
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        /// <summary>Ảnh trước/sau (frame Idle đầu của từng boss, phóng ×2, trên nền tối và nền sáng) cho người dùng duyệt.</summary>
        public static void BuildBeforeAfterSheet()
        {
            const int Cell = 160 * PreviewScale;
            var backgrounds = new[] { new Color32(34, 30, 52, 255), new Color32(236, 236, 224, 255) };
            var columns = backgrounds.Length * 2; // mỗi nền: trước | sau
            var width = columns * Cell;
            var height = Bosses.Length * Cell;
            var sheet = new Color32[width * height];

            for (var b = 0; b < Bosses.Length; b++)
            {
                var current = StripPaths().First(p => p.Contains($"/{Bosses[b]}/") && p.Contains("_Idle_"));
                var rowBottom = (Bosses.Length - 1 - b) * Cell;
                for (var bg = 0; bg < backgrounds.Length; bg++)
                {
                    DrawFrame(sheet, width, BackupPathOf(current), (bg * 2) * Cell, rowBottom, Cell, backgrounds[bg]);
                    DrawFrame(sheet, width, current, (bg * 2 + 1) * Cell, rowBottom, Cell, backgrounds[bg]);
                }
            }

            var png = new Texture2D(width, height, TextureFormat.RGBA32, false);
            png.SetPixels32(sheet);
            png.Apply();
            Directory.CreateDirectory(ArtPaths.DocsContactSheetDir);
            File.WriteAllBytes($"{ArtPaths.DocsContactSheetDir}/7h_boss_edges_before_after.png", png.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(png);
        }

        private static void DrawFrame(Color32[] sheet, int sheetWidth, string file, int x0, int y0, int cell, Color32 background)
        {
            for (var y = 0; y < cell; y++)
            for (var x = 0; x < cell; x++) sheet[(y0 + y) * sheetWidth + x0 + x] = background;

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(file))) return;
                var frame = FrameRects(file, tex.width, tex.height)[0];
                var pixels = tex.GetPixels32();
                for (var y = 0; y < cell; y++)
                for (var x = 0; x < cell; x++)
                {
                    var p = pixels[(frame.yMin + y / PreviewScale) * tex.width + frame.xMin + x / PreviewScale];
                    if (p.a == 0) continue;
                    var index = (y0 + y) * sheetWidth + x0 + x;
                    sheet[index] = Color32.Lerp(sheet[index], new Color32(p.r, p.g, p.b, 255), p.a / 255f);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
    }
}
