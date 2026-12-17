using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Menu <c>Poinpy/Art/Build Hazard Glow</c>: sinh bản sprite bẫy Khu Vườn có viền sáng để nổi trên cỏ, GIỮ NGUYÊN PNG gốc trong Assets/Art/Poinpy.
    /// Đầu ra <see cref="GardenGlowPath"/> (Point, cùng PPU với gốc, đệm <see cref="Pad"/>px mỗi cạnh, pivot dời đúng <see cref="Pad"/>px nên hình gốc
    /// nằm đúng chỗ cũ). Chỉ dùng để HIỂN THỊ: hộp va chạm của Hazard_Garden / MovingHazard_Garden vẫn tính từ sprite GỐC
    /// (<see cref="GardenOriginal"/>) – viền không làm bẫy dễ chết hơn. Chạy lại luôn xử lý từ bản gốc (xác định).
    /// Batchmode: <c>-executeMethod Poinpy.Editor.Art.HazardGlowBuilder.BuildBatch</c>.
    /// </summary>
    public static class HazardGlowBuilder
    {
        public const string Root = "Assets/_Project/Art/Hazards";
        public const string GardenRole = "Hazard_Garden";
        public const string GardenGlowPath = Root + "/Hazard_Garden_Glow.png";
        public const int Pad = 3;

        /// <summary>Sprite GỐC của bẫy Khu Vườn (nguồn của hộp va chạm).</summary>
        public static Sprite GardenOriginal() => SpriteRoles.Require(GardenRole);

        /// <summary>Sprite có viền sáng (chỉ để hiển thị); null nếu chưa dựng.</summary>
        public static Sprite GardenGlow() => AssetDatabase.LoadAssetAtPath<Sprite>(GardenGlowPath);

        /// <summary>Dựng nếu chưa có, rồi trả sprite có viền.</summary>
        public static Sprite EnsureGardenGlow()
        {
            if (GardenGlow() == null) BuildBatch();
            var sprite = GardenGlow();
            if (sprite == null) throw new InvalidOperationException($"Không dựng được {GardenGlowPath} – chạy Poinpy/Art/Build Hazard Glow.");
            return sprite;
        }

        [MenuItem("Poinpy/Art/Build Hazard Glow", priority = 18)]
        private static void Menu() => BuildBatch();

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

        /// <summary>Pivot (chuẩn hoá 0..1) của bản có đệm sao cho cùng điểm hình gốc với pivot gốc (tính bằng pixel).</summary>
        public static Vector2 PivotOf(Vector2 originalPivotPixels, int pad, int paddedWidth, int paddedHeight) =>
            new Vector2((originalPivotPixels.x + pad) / paddedWidth, (originalPivotPixels.y + pad) / paddedHeight);
    }
}
