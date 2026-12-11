using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Tạo ảnh lưới (contact sheet) cho các thư mục sprite chưa có tên rõ
    /// vào ContactSheets~/ và tạo/gộp _Manifests/sprite_roles.csv để người dùng điền vai trò.
    /// </summary>
    public static class ContactSheetBuilder
    {
        public static readonly string[] Folders =
        {
            "Items_Fruits",
            "HUD/Kit",
            "Popups",
            "Portals",
            "VFX/InGame_Effects",
            "Tiles_Environment/Tiles_32x32",
            "Tiles_Environment/Props",
        };

        private const int Columns = 8;
        private const int CellSize = 160;
        private const int Padding = 4;
        private const int FontScale = 2;
        private const int LabelLines = 2;
        private const int MaxUpscale = 4;

        private static readonly Color32 CheckerA = new Color32(70, 70, 78, 255);
        private static readonly Color32 CheckerB = new Color32(90, 90, 100, 255);
        private static readonly Color32 LabelBg = new Color32(20, 20, 24, 255);
        private static readonly Color32 LabelFg = new Color32(255, 230, 120, 255);

        [MenuItem("Poinpy/Art/Build Contact Sheets", priority = 13)]
        private static void Menu()
        {
            var written = BuildAll();
            var rows = UpdateSpriteRoles();
            Debug.Log($"[ContactSheetBuilder] {written} contact sheet trong {Path.GetFullPath(ArtPaths.ContactSheetDir)}; sprite_roles.csv có {rows} dòng.");
            EditorUtility.RevealInFinder(ArtPaths.ContactSheetDir);
        }

        public static int BuildAll()
        {
            Directory.CreateDirectory(ArtPaths.ContactSheetDir);
            var count = 0;
            foreach (var folder in Folders)
            {
                var files = ListPngs(folder);
                if (files.Count == 0)
                {
                    Debug.LogWarning($"[ContactSheetBuilder] Không có PNG trong {folder}.");
                    continue;
                }
                var output = Path.Combine(ArtPaths.ContactSheetDir, folder.Replace('/', '_') + ".png");
                File.WriteAllBytes(output, BuildSheet(files));
                count++;
            }
            return count;
        }

        public static List<string> ListPngs(string folder)
        {
            var dir = ArtPaths.ArtRoot + "/" + folder;
            if (!Directory.Exists(dir)) return new List<string>();
            return Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories)
                .Select(ArtPaths.Normalize)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>Ghép các PNG thành một ảnh lưới; <paramref name="labels"/> (nếu có, cùng thứ tự) thay cho tên file làm nhãn.</summary>
        public static byte[] BuildSheet(List<string> files, IList<string> labels = null)
        {
            var labelHeight = PixelFont.LineHeight(FontScale) * LabelLines + Padding;
            var cellH = CellSize + labelHeight;
            var rows = (files.Count + Columns - 1) / Columns;
            var width = Columns * CellSize;
            var height = rows * cellH;
            var pixels = new Color32[width * height];

            for (var i = 0; i < files.Count; i++)
            {
                var cx = (i % Columns) * CellSize;
                var cellTop = height - (i / Columns) * cellH; // exclusive
                DrawCell(pixels, width, height, files[i], labels != null ? labels[i] : null, cx, cellTop, labelHeight);
            }

            var sheet = new Texture2D(width, height, TextureFormat.RGBA32, false);
            sheet.SetPixels32(pixels);
            sheet.Apply();
            var png = sheet.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(sheet);
            return png;
        }

        private static void DrawCell(Color32[] pixels, int width, int height, string file, string label, int cx, int cellTop, int labelHeight)
        {
            // Nền ô ảnh (ô cờ để thấy vùng trong suốt) + dải nhãn.
            var imageBottom = cellTop - labelHeight - CellSize;
            for (var y = imageBottom; y < cellTop; y++)
            for (var x = cx; x < cx + CellSize; x++)
            {
                var inLabel = y >= cellTop - labelHeight;
                pixels[y * width + x] = inLabel ? LabelBg : (((x / 8) + (y / 8)) % 2 == 0 ? CheckerA : CheckerB);
            }

            var name = label ?? Path.GetFileNameWithoutExtension(file);
            var perLine = (CellSize - Padding) / PixelFont.Advance(FontScale);
            for (var line = 0; line < LabelLines; line++)
            {
                var start = line * perLine;
                if (start >= name.Length) break;
                var text = name.Substring(start, Math.Min(perLine, name.Length - start));
                PixelFont.Draw(pixels, width, height, text, cx + Padding / 2, cellTop - Padding / 2 - line * PixelFont.LineHeight(FontScale) - 1, FontScale, LabelFg);
            }

            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!src.LoadImage(File.ReadAllBytes(file))) return;
                var srcPixels = src.GetPixels32();
                var area = CellSize - Padding * 2;
                var scale = Mathf.Min((float)area / src.width, (float)area / src.height, MaxUpscale);
                var w = Mathf.Max(1, Mathf.RoundToInt(src.width * scale));
                var h = Mathf.Max(1, Mathf.RoundToInt(src.height * scale));
                var ox = cx + (CellSize - w) / 2;
                var oy = imageBottom + (CellSize - h) / 2;

                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var sx = Mathf.Min(src.width - 1, (int)(x / scale));
                    var sy = Mathf.Min(src.height - 1, (int)(y / scale));
                    var c = srcPixels[sy * src.width + sx];
                    if (c.a == 0) continue;
                    var idx = (oy + y) * width + ox + x;
                    pixels[idx] = Color32.Lerp(pixels[idx], new Color32(c.r, c.g, c.b, 255), c.a / 255f);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(src);
            }
        }

        /// <summary>Thêm mọi file của các thư mục contact sheet vào sprite_roles.csv, giữ nguyên role/notes đã điền.</summary>
        public static int UpdateSpriteRoles()
        {
            var existing = new Dictionary<string, (string role, string notes)>(StringComparer.OrdinalIgnoreCase);
            var csv = ArtPaths.ReadIfExists(ArtPaths.SpriteRolesCsv);
            if (csv != null)
            {
                foreach (var row in CsvReader.ParseWithHeader(csv))
                {
                    row.TryGetValue("folder", out var folder);
                    row.TryGetValue("file", out var file);
                    row.TryGetValue("role", out var role);
                    row.TryGetValue("notes", out var notes);
                    if (!string.IsNullOrEmpty(file)) existing[folder + "/" + file] = (role, notes);
                }
            }

            var keys = new SortedSet<string>(existing.Keys, StringComparer.OrdinalIgnoreCase);
            foreach (var folder in Folders)
            foreach (var path in ListPngs(folder))
                keys.Add(folder + "/" + Path.GetFileNameWithoutExtension(path));

            var sb = new StringBuilder("folder,file,role,notes\n");
            foreach (var key in keys)
            {
                var slash = key.LastIndexOf('/');
                existing.TryGetValue(key, out var value);
                sb.Append(CsvReader.Escape(key.Substring(0, slash))).Append(',')
                  .Append(CsvReader.Escape(key.Substring(slash + 1))).Append(',')
                  .Append(CsvReader.Escape(value.role)).Append(',')
                  .Append(CsvReader.Escape(value.notes)).Append('\n');
            }

            File.WriteAllText(ArtPaths.SpriteRolesCsv, sb.ToString(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(ArtPaths.SpriteRolesCsv);
            return keys.Count;
        }
    }
}
