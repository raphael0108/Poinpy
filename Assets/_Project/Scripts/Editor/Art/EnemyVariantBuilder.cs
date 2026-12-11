using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Poinpy.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Menu <c>Poinpy/Art/Build Enemy Variants</c>: sinh bản sprite quái dùng trong game, GIỮ NGUYÊN bản gốc trong Assets/Art/Poinpy.
    /// Mọi quái có viền tối 1px; Bird (Băng Tuyết) tô lại tông băng + viền xanh đậm; Flower (Khu Vườn) tô đỏ thẫm "nguy hiểm" + viền tím đen.
    /// Đầu ra: PNG cùng tên/bố cục dải ở <see cref="VariantRoot"/> (Point, cùng PPU/pivot với gốc), clip + AnimatorOverrideController riêng
    /// (<see cref="OverridePath"/>) – <c>GameplayPrefabBuilder</c> dùng chúng. Chạy lại luôn xử lý từ bản gốc (xác định).
    /// Batchmode: <c>-executeMethod Poinpy.Editor.Art.EnemyVariantBuilder.BuildBatch</c>.
    /// </summary>
    public static class EnemyVariantBuilder
    {
        public const string VariantRoot = "Assets/_Project/Art/Enemies";
        public const string ClipRoot = ArtPaths.AnimationsRoot + "/EnemyVariants";

        public enum Recolor { None, IceBird, DangerFlower }

        public readonly struct Spec
        {
            public readonly string Name;
            public readonly Recolor Recolor;
            public readonly Color32 Outline;

            public Spec(string name, Recolor recolor, Color32 outline)
            {
                Name = name;
                Recolor = recolor;
                Outline = outline;
            }
        }

        public static readonly Spec[] Specs =
        {
            new Spec("Slime", Recolor.None, EnemyArtPainter.DefaultOutline),
            new Spec("Snail", Recolor.None, EnemyArtPainter.DefaultOutline),
            new Spec("Flower", Recolor.DangerFlower, EnemyArtPainter.DangerFlowerOutline),
            new Spec("Bat", Recolor.None, EnemyArtPainter.DefaultOutline),
            new Spec("Ghost", Recolor.None, EnemyArtPainter.DefaultOutline),
            new Spec("Bird", Recolor.IceBird, EnemyArtPainter.IceBirdOutline),
            new Spec("Mushroom", Recolor.None, EnemyArtPainter.DefaultOutline),
            new Spec("Cactus", Recolor.None, EnemyArtPainter.DefaultOutline),
        };

        public static string OverridePath(string enemy) => $"{AnimationGenerator.OverridesDir}/EnemyVar_{enemy}.overrideController";

        /// <summary>Đường dẫn PNG variant của dải gốc (cùng tên file).</summary>
        public static string VariantPathOf(string originalAssetPath) =>
            $"{VariantRoot}/{ArtPaths.Normalize(originalAssetPath).Substring(ArtPaths.StripsRoot.Length + "/Enemies/".Length)}";

        public static bool AllExist() => Specs.All(s => File.Exists(OverridePath(s.Name)));

        /// <summary>Frame của dải variant (theo thứ tự frame).</summary>
        public static Sprite[] Frames(string variantAssetPath) =>
            AssetDatabase.LoadAllAssetsAtPath(variantAssetPath).OfType<Sprite>()
                .OrderBy(s => s.rect.x).ThenBy(s => s.name, StringComparer.Ordinal).ToArray();

        /// <summary>Frame Idle đầu của quái, bản variant (hình hiển thị trong prefab).</summary>
        public static Sprite IdleSprite(string enemy)
        {
            var original = OriginalStrips(enemy).First(e => e.AssetPath.Contains("_Idle_"));
            var frames = Frames(VariantPathOf(original.AssetPath));
            if (frames.Length == 0) throw new InvalidOperationException($"Variant Idle của {enemy} chưa được cắt – chạy Poinpy/Art/Build Enemy Variants.");
            return frames[0];
        }

        /// <summary>Các dải gốc của một quái theo manifest.</summary>
        public static List<StripEntry> OriginalStrips(string enemy) =>
            StripManifest.LoadAll().Where(s => s.AssetPath.Contains($"/Animation_Strips/Enemies/{enemy}/")).ToList();

        [MenuItem("Poinpy/Art/Build Enemy Variants", priority = 17)]
        private static void Menu() => BuildBatch();

        public static void BuildBatch()
        {
            AnimationGenerator.EnsureFolder(VariantRoot);
            var report = new List<string>();
            foreach (var spec in Specs) report.Add(Build(spec));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            BuildSheet();
            Debug.Log("[EnemyVariantBuilder]\n" + string.Join("\n", report));
        }

        private static string Build(Spec spec)
        {
            var strips = OriginalStrips(spec.Name);
            if (strips.Count == 0) throw new InvalidOperationException($"Manifest không có dải của quái {spec.Name}.");
            var variants = new List<StripEntry>();
            var outlinePixels = 0;
            foreach (var original in strips)
            {
                var target = VariantPathOf(original.AssetPath);
                AnimationGenerator.EnsureFolder(Path.GetDirectoryName(target));
                outlinePixels += Paint(original, spec, target);
                var entry = new StripEntry
                {
                    AssetPath = target, Frames = original.Frames, CellWidth = original.CellWidth, CellHeight = original.CellHeight,
                    Columns = original.Columns, Alignment = original.Alignment, Fps = original.Fps, Loop = original.Loop,
                    PixelsPerUnit = original.PixelsPerUnit,
                };
                Import(entry);
                variants.Add(entry);
            }
            BuildController(spec.Name, variants);
            return $"{spec.Name}: {variants.Count} dải, {spec.Recolor}, viền +{outlinePixels}px.";
        }

        /// <summary>Đọc PNG gốc → tô lại + viền từng frame → ghi PNG variant. Trả số pixel viền.</summary>
        private static int Paint(StripEntry original, Spec spec, string target)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(original.AssetPath))) throw new InvalidOperationException($"Không đọc được {original.AssetPath}");
                var pixels = tex.GetPixels32();
                var added = 0;
                foreach (var frame in BossEdgeCleaner.FrameRects(original.AssetPath, tex.width, tex.height))
                {
                    Recolour(pixels, tex.width, frame, spec.Recolor);
                    added += EnemyArtPainter.Outline(pixels, tex.width, frame, spec.Outline);
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(target, tex.EncodeToPNG());
                return added;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        /// <summary>Tô lại một frame theo kiểu của spec (thuần; test dùng lại).</summary>
        public static void Recolour(Color32[] pixels, int width, RectInt frame, Recolor recolor)
        {
            if (recolor == Recolor.IceBird) EnemyArtPainter.GradientMap(pixels, width, frame, EnemyArtPainter.IceBirdStops);
            else if (recolor == Recolor.DangerFlower) EnemyArtPainter.DangerFlower(pixels, width, frame);
        }

        private static void Import(StripEntry entry)
        {
            AssetDatabase.ImportAsset(entry.AssetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(entry.AssetPath);
            PoinpyAssetPostprocessor.Apply(importer, new ArtImportSettings
            {
                PixelsPerUnit = entry.PixelsPerUnit ?? 38f,
                Filter = FilterMode.Point,
                Alignment = entry.Alignment,
                Multiple = true,
            });
            importer.SaveAndReimport();
            if (!StripSlicer.SliceOne(entry)) throw new InvalidOperationException($"Không cắt được {entry.AssetPath}");
        }

        /// <summary>Clip variant + override controller (gốc: Enemy_Base) – ánh xạ theo tên hành động (Idle/Move/Attack/Hurt/Die).</summary>
        private static void BuildController(string enemy, List<StripEntry> variants)
        {
            var baseController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimationGenerator.Enemy.ControllerPath);
            if (baseController == null) throw new InvalidOperationException("Chưa có Enemy_Base.controller – chạy Poinpy/Art/Generate Animations.");

            var clips = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
            foreach (var strip in variants.Where(v => v.HasClip))
            {
                var path = $"{ClipRoot}/{enemy}/{AnimationGenerator.ClipName(strip.FileName)}.anim";
                var clip = AnimationGenerator.BuildClipAt(strip, path);
                if (clip != null) clips[AnimationGenerator.ActionName(clip.name)] = clip;
            }

            var overridePath = OverridePath(enemy);
            AnimationGenerator.EnsureFolder(Path.GetDirectoryName(overridePath));
            var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
            var isNew = aoc == null;
            if (isNew) aoc = new AnimatorOverrideController(baseController);
            else aoc.runtimeAnimatorController = baseController;

            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            foreach (var original in baseController.animationClips.Distinct())
                if (original != null && clips.TryGetValue(AnimationGenerator.ActionName(original.name), out var replacement))
                    pairs.Add(new KeyValuePair<AnimationClip, AnimationClip>(original, replacement));
            aoc.ApplyOverrides(pairs);
            if (isNew) AssetDatabase.CreateAsset(aoc, overridePath);
            else EditorUtility.SetDirty(aoc);
        }

        /// <summary>Contact sheet trước/sau (frame Idle 0, ×3, nền xanh trời + nền sáng) để người dùng duyệt.</summary>
        public static void BuildSheet()
        {
            const int Scale = 3;
            const int Cell = 96 * Scale;
            var backgrounds = new[] { new Color32(115, 158, 217, 255), new Color32(160, 214, 120, 255) };
            var width = Specs.Length * 2 * Cell;
            var height = backgrounds.Length * Cell;
            var sheet = new Color32[width * height];
            for (var b = 0; b < backgrounds.Length; b++)
            for (var s = 0; s < Specs.Length; s++)
            {
                var original = OriginalStrips(Specs[s].Name).First(e => e.AssetPath.Contains("_Idle_"));
                var rowBottom = (backgrounds.Length - 1 - b) * Cell;
                Draw(sheet, width, original.AssetPath, (s * 2) * Cell, rowBottom, Cell, Scale, backgrounds[b]);
                Draw(sheet, width, VariantPathOf(original.AssetPath), (s * 2 + 1) * Cell, rowBottom, Cell, Scale, backgrounds[b]);
            }
            var png = new Texture2D(width, height, TextureFormat.RGBA32, false);
            png.SetPixels32(sheet);
            png.Apply();
            Directory.CreateDirectory(ArtPaths.DocsContactSheetDir);
            File.WriteAllBytes($"{ArtPaths.DocsContactSheetDir}/7h_enemy_variants.png", png.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(png);
        }

        private static void Draw(Color32[] sheet, int sheetWidth, string file, int x0, int y0, int cell, int scale, Color32 background)
        {
            for (var y = 0; y < cell; y++)
            for (var x = 0; x < cell; x++) sheet[(y0 + y) * sheetWidth + x0 + x] = background;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(file))) return;
                var frame = BossEdgeCleaner.FrameRects(file, tex.width, tex.height)[0];
                var pixels = tex.GetPixels32();
                for (var y = 0; y < Mathf.Min(cell, frame.height * scale); y++)
                for (var x = 0; x < Mathf.Min(cell, frame.width * scale); x++)
                {
                    var p = pixels[(frame.yMin + y / scale) * tex.width + frame.xMin + x / scale];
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
