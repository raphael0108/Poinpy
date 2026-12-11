using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Áp import settings cho mọi PNG trong Assets/Art/Poinpy theo ArtImportRules.csv + manifest:
    /// Sprite, Point (icon UI: Bilinear – xem <see cref="ArtImportRules.IsUiSprite"/>), không nén, không mipmap, Clamp, PPU/pivot theo rule; dải animation → Multiple.
    /// Việc cắt dải (sprite rects) do <see cref="StripSlicer"/> làm (menu Poinpy/Art/Slice Strips).
    /// </summary>
    public class PoinpyAssetPostprocessor : AssetPostprocessor
    {
        // Tăng khi đổi logic → Unity tự reimport các texture bị ảnh hưởng.
        private const uint Version = 3; // 2: sprite icon UI dùng Bilinear; 3: Gacha_Shop (máy, thẻ) trả về Point
        private const int MaxTextureSize = 4096;

        private static ArtImportRules cachedRules;
        private static DateTime cachedStamp;

        public override uint GetVersion() => Version;

        public override int GetPostprocessOrder() => 0;

        /// <summary>Rule + manifest, đọc lại khi một trong các file CSV thay đổi.</summary>
        public static ArtImportRules Rules
        {
            get
            {
                var stamp = Stamp(ArtPaths.ImportRulesCsv);
                var s2 = Stamp(ArtPaths.StripsManifest);
                var s3 = Stamp(ArtPaths.TutorialManifest);
                if (s2 > stamp) stamp = s2;
                if (s3 > stamp) stamp = s3;
                var s4 = Stamp(ArtPaths.SpriteRolesCsv);
                if (s4 > stamp) stamp = s4;

                if (cachedRules == null || stamp != cachedStamp)
                {
                    cachedRules = ArtImportRules.Load();
                    cachedStamp = stamp;
                }
                return cachedRules;
            }
        }

        public static void InvalidateCache() => cachedRules = null;

        private void OnPreprocessTexture()
        {
            if (!ArtPaths.IsUnderArtRoot(assetPath)) return;
            if (!assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return;

            var importer = (TextureImporter)assetImporter;
            Apply(importer, Rules.Resolve(assetPath));
        }

        public static void Apply(TextureImporter importer, ArtImportSettings settings)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = settings.Multiple ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            importer.spritePixelsPerUnit = settings.PixelsPerUnit;
            importer.filterMode = settings.Filter;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.maxTextureSize = MaxTextureSize;

            var ts = new TextureImporterSettings();
            importer.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.FullRect;
            ts.spriteExtrude = 0;
            ts.spriteAlignment = (int)settings.Alignment;
            ts.spritePivot = StripManifest.PivotOf(settings.Alignment);
            importer.SetTextureSettings(ts);
        }

        private static DateTime Stamp(string path) => File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
    }
}
