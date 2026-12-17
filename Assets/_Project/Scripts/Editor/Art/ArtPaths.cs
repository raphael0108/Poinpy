using System;
using System.IO;

namespace Poinpy.Editor.Art
{
    public static class ArtPaths
    {
        public const string ArtRoot = "Assets/Art/Poinpy";
        public const string StripsRoot = ArtRoot + "/Animation_Strips";
        public const string ManifestDir = ArtRoot + "/_Manifests";
        public const string StripsManifest = ManifestDir + "/Strips_Manifest.csv";
        public const string StripsManifestFallback = StripsRoot + "/Strips_Manifest.csv";
        public const string TutorialRoot = ArtRoot + "/Tutorial";
        public const string TutorialStripsRoot = TutorialRoot + "/Animations";
        public const string TutorialManifest = TutorialRoot + "/Tutorial_Animation_Manifest.csv";
        public const string SpriteRolesCsv = ManifestDir + "/sprite_roles.csv";
        public const string ImportRulesCsv = "Assets/_Project/Scripts/Editor/Art/ArtImportRules.csv";
        public const string AnimationsRoot = "Assets/_Project/Animations";
        public const string ContactSheetDir = "ContactSheets~";
        public const string DocsContactSheetDir = "docs/contact_sheets";
        public const string BossBackupDir = "ArtSource~/BossOriginal";

        public static string Normalize(string path) => path.Replace('\\', '/');

        public static bool IsUnderArtRoot(string assetPath) =>
            Normalize(assetPath).StartsWith(ArtRoot + "/", StringComparison.OrdinalIgnoreCase);

        public static string RelativeToArtRoot(string assetPath)
        {
            var p = Normalize(assetPath);
            return IsUnderArtRoot(p) ? p.Substring(ArtRoot.Length + 1) : p;
        }

        public static string ReadIfExists(string path) => File.Exists(path) ? File.ReadAllText(path) : null;
    }
}
