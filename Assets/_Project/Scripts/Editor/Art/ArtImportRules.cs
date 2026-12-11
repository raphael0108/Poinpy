using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Quy tắc import theo thư mục (ArtImportRules.csv) + tra manifest dải.
    /// Rule có thư mục dài nhất khớp sẽ thắng.
    /// </summary>
    public class ArtImportRules
    {
        public const float FallbackPixelsPerUnit = 100f;

        private readonly List<ArtImportRule> rules;
        private readonly Dictionary<string, StripEntry> strips;

        public ArtImportRules(List<ArtImportRule> rules, IEnumerable<StripEntry> strips)
        {
            this.rules = rules;
            this.strips = new Dictionary<string, StripEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in strips) this.strips[s.AssetPath] = s;
        }

        public IReadOnlyList<ArtImportRule> Rules => rules;

        /// <summary>
        /// Thư mục toàn sprite UI nhỏ (icon/nút/HUD/khung) → Bilinear.
        /// QUY TẮC: Bilinear chỉ cho icon UI nhỏ (nút, coin, vương miện, hộp bí ẩn…). Pixel-art lớn – máy Gacha, thẻ skin/thẻ gacha,
        /// mọi thứ trong <c>Gacha_Shop/</c>, pose, quái, quả, tile, VFX – luôn Point (không mờ). Đừng thêm thư mục pixel-art lớn vào đây.
        /// </summary>
        private static readonly string[] UiFolders =
        {
            "UI_Buttons", "HUD", "Joystick", "Popups", "Menus", "Panels", "Icons", "Extra_v1/UI_Icons",
        };

        /// <summary>Tiền tố role (sprite_roles.csv) của sprite dùng làm icon UI dù nằm trong thư mục vật phẩm thế giới.</summary>
        private const string UiRolePrefix = "UI_Icon_";

        private HashSet<string> uiIconPaths;

        /// <summary>
        /// Sprite UI (Bilinear) hay sprite pixel-art thế giới (Point). UI = thư mục <see cref="UiFolders"/> hoặc file có role <c>UI_Icon_*</c>
        /// (vd. vương miện, hộp bí ẩn trong thư mục vật phẩm).
        /// </summary>
        public bool IsUiSprite(string assetPath)
        {
            var normalized = ArtPaths.Normalize(assetPath);
            var rel = ArtPaths.RelativeToArtRoot(normalized);
            foreach (var folder in UiFolders)
                if (rel.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase)) return true;

            if (uiIconPaths == null)
            {
                uiIconPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(ArtPaths.SpriteRolesCsv))
                    foreach (var path in SpriteRoles.LoadPaths())
                        if (path.Key.StartsWith(UiRolePrefix, StringComparison.Ordinal)) uiIconPaths.Add(ArtPaths.Normalize(path.Value));
            }
            return uiIconPaths.Contains(normalized);
        }

        public static List<ArtImportRule> ParseRules(string csv)
        {
            var list = new List<ArtImportRule>();
            foreach (var row in CsvReader.ParseWithHeader(csv))
            {
                if (!row.TryGetValue("folder", out var folder) || string.IsNullOrEmpty(folder)) continue;

                var rule = new ArtImportRule { Folder = ArtPaths.Normalize(folder).Trim('/') };

                var ppu = row.TryGetValue("ppu", out var p) ? p : string.Empty;
                if (!ppu.Equals("manifest", StringComparison.OrdinalIgnoreCase))
                    rule.PixelsPerUnit = float.Parse(ppu, CultureInfo.InvariantCulture);

                var pivot = row.TryGetValue("pivot", out var pv) ? pv : string.Empty;
                if (!pivot.Equals("manifest", StringComparison.OrdinalIgnoreCase))
                    rule.Alignment = StripManifest.ParseAlignment(pivot);

                rule.Mode = Enum.TryParse(row.TryGetValue("mode", out var m) ? m : "Single", true, out ArtImportMode mode)
                    ? mode
                    : ArtImportMode.Single;
                list.Add(rule);
            }
            return list;
        }

        /// <summary>Đọc ArtImportRules.csv + 2 manifest từ đĩa.</summary>
        public static ArtImportRules Load()
        {
            var csv = ArtPaths.ReadIfExists(ArtPaths.ImportRulesCsv);
            if (csv == null) Debug.LogError($"[ArtImportRules] Không tìm thấy {ArtPaths.ImportRulesCsv}");
            return new ArtImportRules(ParseRules(csv ?? string.Empty), StripManifest.LoadAll());
        }

        public ArtImportRule FindRule(string assetPath)
        {
            var rel = ArtPaths.RelativeToArtRoot(assetPath);
            ArtImportRule best = null;
            foreach (var rule in rules)
            {
                var matches = rel.Equals(rule.Folder, StringComparison.OrdinalIgnoreCase)
                              || rel.StartsWith(rule.Folder + "/", StringComparison.OrdinalIgnoreCase);
                if (matches && (best == null || rule.Folder.Length > best.Folder.Length)) best = rule;
            }
            return best;
        }

        public bool TryGetStrip(string assetPath, out StripEntry strip) =>
            strips.TryGetValue(ArtPaths.Normalize(assetPath), out strip);

        /// <summary>Thông số import cho 1 PNG trong Assets/Art/Poinpy. Không bao giờ null.</summary>
        public ArtImportSettings Resolve(string assetPath)
        {
            var settings = ResolveGeometry(assetPath);
            settings.Filter = IsUiSprite(assetPath) ? FilterMode.Bilinear : FilterMode.Point;
            return settings;
        }

        private ArtImportSettings ResolveGeometry(string assetPath)
        {
            assetPath = ArtPaths.Normalize(assetPath);
            var rule = FindRule(assetPath);
            if (rule == null)
            {
                Debug.LogWarning($"[ArtImportRules] Không có rule cho {assetPath} – dùng {FallbackPixelsPerUnit} PPU, Center. Thêm dòng vào ArtImportRules.csv.");
                return new ArtImportSettings { PixelsPerUnit = FallbackPixelsPerUnit, Alignment = SpriteAlignment.Center };
            }

            var result = new ArtImportSettings
            {
                RuleFolder = rule.Folder,
                PixelsPerUnit = rule.PixelsPerUnit ?? FallbackPixelsPerUnit,
                Alignment = rule.Alignment ?? SpriteAlignment.Center,
            };

            if (rule.Mode == ArtImportMode.Single) return result;

            if (!TryGetStrip(assetPath, out var strip))
            {
                // Ảnh không nằm trong manifest (ví dụ ảnh tham chiếu) → Single theo rule.
                if (Path.GetFileName(assetPath).Contains("_Strip_"))
                    Debug.LogWarning($"[ArtImportRules] {assetPath} trông như dải animation nhưng không có trong manifest.");
                return result;
            }

            result.Strip = strip;
            result.Multiple = true;
            result.Alignment = rule.Alignment ?? strip.Alignment;
            result.PixelsPerUnit = rule.Mode == ArtImportMode.Strip
                ? strip.PixelsPerUnit ?? rule.PixelsPerUnit ?? FallbackPixelsPerUnit
                : rule.PixelsPerUnit ?? strip.PixelsPerUnit ?? FallbackPixelsPerUnit;
            return result;
        }
    }
}
