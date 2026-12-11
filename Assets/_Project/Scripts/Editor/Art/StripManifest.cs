using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Đọc Strips_Manifest.csv (đường dẫn tính từ Animation_Strips/) và Tutorial_Animation_Manifest.csv
    /// (khớp file theo tiền tố "&lt;asset&gt;_Strip_").
    /// </summary>
    public static class StripManifest
    {
        public static List<StripEntry> ParseStrips(string csv, string stripsRoot)
        {
            var list = new List<StripEntry>();
            foreach (var row in CsvReader.ParseWithHeader(csv))
            {
                var file = Get(row, "file");
                if (string.IsNullOrEmpty(file)) continue;

                var frames = ParseInt(row, "frames");
                var cellW = ParseInt(row, "cell_w");
                var stripW = ParseInt(row, "strip_w");
                list.Add(new StripEntry
                {
                    AssetPath = ArtPaths.Normalize(stripsRoot + "/" + file),
                    Frames = frames,
                    CellWidth = cellW,
                    CellHeight = ParseInt(row, "cell_h"),
                    Columns = cellW > 0 && stripW > 0 ? stripW / cellW : frames,
                    Alignment = ParseAlignment(Get(row, "pivot")),
                    Fps = ParseOptionalFloat(Get(row, "fps")),
                    Loop = ParseLoop(Get(row, "loop")),
                    PixelsPerUnit = ParseOptionalFloat(Get(row, "ppu")),
                });
            }
            return list;
        }

        /// <param name="stripFiles">Asset path các PNG trong thư mục tutorial strips.</param>
        public static List<StripEntry> ParseTutorial(string csv, IEnumerable<string> stripFiles)
        {
            var files = new List<string>(stripFiles);
            var list = new List<StripEntry>();
            foreach (var row in CsvReader.ParseWithHeader(csv))
            {
                var asset = Get(row, "asset");
                if (string.IsNullOrEmpty(asset)) continue;

                var path = files.Find(f => Path.GetFileName(f).StartsWith(asset + "_Strip_", StringComparison.OrdinalIgnoreCase));
                if (path == null)
                {
                    Debug.LogWarning($"[StripManifest] Tutorial manifest có '{asset}' nhưng không thấy file {asset}_Strip_*.png.");
                    continue;
                }

                var cell = ParseInt(row, "cell_px");
                var frames = ParseInt(row, "frames");
                list.Add(new StripEntry
                {
                    AssetPath = ArtPaths.Normalize(path),
                    Frames = frames,
                    CellWidth = cell,
                    CellHeight = cell,
                    Columns = frames,
                    Alignment = ParseAlignment(Get(row, "pivot")),
                    Fps = ParseOptionalFloat(Get(row, "fps")),
                    Loop = ParseLoop(Get(row, "loop")),
                    PixelsPerUnit = null,
                });
            }
            return list;
        }

        /// <summary>Đọc cả hai manifest từ đĩa (đường dẫn tương đối gốc project).</summary>
        public static List<StripEntry> LoadAll()
        {
            var result = new List<StripEntry>();

            var stripsCsv = ArtPaths.ReadIfExists(ArtPaths.StripsManifest) ?? ArtPaths.ReadIfExists(ArtPaths.StripsManifestFallback);
            if (stripsCsv == null) Debug.LogError($"[StripManifest] Không tìm thấy {ArtPaths.StripsManifest}");
            else result.AddRange(ParseStrips(stripsCsv, ArtPaths.StripsRoot));

            var tutorialCsv = ArtPaths.ReadIfExists(ArtPaths.TutorialManifest);
            if (tutorialCsv != null && Directory.Exists(ArtPaths.TutorialStripsRoot))
            {
                var files = Directory.GetFiles(ArtPaths.TutorialStripsRoot, "*.png", SearchOption.AllDirectories);
                for (var i = 0; i < files.Length; i++) files[i] = ArtPaths.Normalize(files[i]);
                result.AddRange(ParseTutorial(tutorialCsv, files));
            }
            return result;
        }

        public static SpriteAlignment ParseAlignment(string value)
        {
            var key = (value ?? string.Empty).Replace(" ", string.Empty);
            if (Enum.TryParse(key, true, out SpriteAlignment alignment)) return alignment;
            Debug.LogWarning($"[StripManifest] Pivot không hợp lệ '{value}', dùng Center.");
            return SpriteAlignment.Center;
        }

        public static Vector2 PivotOf(SpriteAlignment alignment)
        {
            switch (alignment)
            {
                case SpriteAlignment.TopLeft: return new Vector2(0f, 1f);
                case SpriteAlignment.TopCenter: return new Vector2(0.5f, 1f);
                case SpriteAlignment.TopRight: return new Vector2(1f, 1f);
                case SpriteAlignment.LeftCenter: return new Vector2(0f, 0.5f);
                case SpriteAlignment.RightCenter: return new Vector2(1f, 0.5f);
                case SpriteAlignment.BottomLeft: return new Vector2(0f, 0f);
                case SpriteAlignment.BottomCenter: return new Vector2(0.5f, 0f);
                case SpriteAlignment.BottomRight: return new Vector2(1f, 0f);
                default: return new Vector2(0.5f, 0.5f);
            }
        }

        private static string Get(Dictionary<string, string> row, string key) =>
            row.TryGetValue(key, out var v) ? v : string.Empty;

        private static int ParseInt(Dictionary<string, string> row, string key) =>
            int.TryParse(Get(row, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;

        private static float? ParseOptionalFloat(string value) =>
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : (float?)null;

        private static bool ParseLoop(string value)
        {
            var v = (value ?? string.Empty).Trim().ToLowerInvariant();
            return v == "loop" || v == "true" || v == "yes" || v == "1";
        }
    }
}
