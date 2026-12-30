using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    public static class HazardGlowBuilder
    {
        public const string Root = "Assets/_Project/Art/Hazards";
        public const string GardenRole = "Hazard_Garden";
        public const string GardenGlowPath = Root + "/Hazard_Garden_Glow.png";
        public const int Pad = 3;

        public static Sprite GardenOriginal() => SpriteRoles.Require(GardenRole);

        public static Sprite GardenGlow() => AssetDatabase.LoadAssetAtPath<Sprite>(GardenGlowPath);

        public static string TrapArtPath(string biome) => biome == "Garden" ? GardenGlowPath : $"{Root}/Hazard_{biome}_Trap.png";

        public static Sprite TrapArt(string biome)
        {
            var path = TrapArtPath(biome);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException($"Thiếu hình bẫy {path} – khôi phục file này từ Git.");
            return sprite;
        }

        public static void BuildBatch()
        {
            AnimationGenerator.EnsureFolder(Root);
            var original = GardenOriginal();
            var source = AssetDatabase.GetAssetPath(original);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(source))) throw new InvalidOperationException($"Không đọc được {source}");
                if (tex.width != original.texture.width || tex.height != original.texture.height)
                    throw new InvalidOperationException($"{source} bị thu nhỏ khi import (Max Size) – pivot/PPU của bản viền sẽ lệch.");
                var glowPixels = HazardGlowPainter.Paint(tex.GetPixels32(), tex.width, tex.height, Pad, HazardGlowPainter.GardenGlow, out var w, out var h);
                var glowTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                try
                {
                    glowTex.SetPixels32(glowPixels);
                    glowTex.Apply();
                    File.WriteAllBytes(GardenGlowPath, glowTex.EncodeToPNG());
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(glowTex);
                }
                Import(original, w, h);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[HazardGlowBuilder] {GardenGlowPath} (đệm {Pad}px; PNG gốc không đổi).");
        }

        private static void Import(Sprite original, int width, int height)
        {
            AssetDatabase.ImportAsset(GardenGlowPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(GardenGlowPath);
            PoinpyAssetPostprocessor.Apply(importer, new ArtImportSettings
            {
                PixelsPerUnit = original.pixelsPerUnit,
                Filter = FilterMode.Point,
                Alignment = SpriteAlignment.Custom,
            });
            var ts = new TextureImporterSettings();
            importer.ReadTextureSettings(ts);
            ts.spriteAlignment = (int)SpriteAlignment.Custom;
            ts.spritePivot = PivotOf(original.pivot, Pad, width, height);
            importer.SetTextureSettings(ts);
            importer.SaveAndReimport();
        }

        public static Vector2 PivotOf(Vector2 originalPivotPixels, int pad, int paddedWidth, int paddedHeight) =>
            new Vector2((originalPivotPixels.x + pad) / paddedWidth, (originalPivotPixels.y + pad) / paddedHeight);
    }
}
