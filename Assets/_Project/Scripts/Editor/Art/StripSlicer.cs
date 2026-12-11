using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Cắt các dải animation theo lưới trong manifest. Tên frame "&lt;file&gt;_&lt;i&gt;",
    /// spriteID sinh từ tên → cắt lại không làm mất reference trong AnimationClip.
    /// </summary>
    public static class StripSlicer
    {
        [MenuItem("Poinpy/Art/Slice Strips", priority = 11)]
        private static void SliceMenu()
        {
            var (sliced, skipped, failed) = SliceAll();
            Debug.Log($"[StripSlicer] Đã cắt {sliced} dải, {skipped} dải đã đúng sẵn, {failed} lỗi.");
        }

        public static (int sliced, int skipped, int failed) SliceAll()
        {
            PoinpyAssetPostprocessor.InvalidateCache();
            var strips = StripManifest.LoadAll();
            int sliced = 0, skipped = 0, failed = 0;

            var factory = new SpriteDataProviderFactories();
            factory.Init();

            try
            {
                AssetDatabase.StartAssetEditing();
                for (var i = 0; i < strips.Count; i++)
                {
                    var strip = strips[i];
                    if (EditorUtility.DisplayCancelableProgressBar("Poinpy – Slice Strips", strip.AssetPath, (float)i / strips.Count))
                        break;

                    switch (Slice(factory, strip))
                    {
                        case SliceResult.Sliced: sliced++; break;
                        case SliceResult.AlreadyCorrect: skipped++; break;
                        default: failed++; break;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }
            return (sliced, skipped, failed);
        }

        private enum SliceResult { Sliced, AlreadyCorrect, Failed }

        /// <summary>Cắt một dải ngoài pipeline manifest (ví dụ variant quái): alignment lấy từ <paramref name="strip"/>.</summary>
        public static bool SliceOne(StripEntry strip)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            return Slice(factory, strip, strip.Alignment) != SliceResult.Failed;
        }

        private static SliceResult Slice(SpriteDataProviderFactories factory, StripEntry strip) =>
            Slice(factory, strip, PoinpyAssetPostprocessor.Rules.Resolve(strip.AssetPath).Alignment);

        private static SliceResult Slice(SpriteDataProviderFactories factory, StripEntry strip, SpriteAlignment alignment)
        {
            if (!(AssetImporter.GetAtPath(strip.AssetPath) is TextureImporter importer))
            {
                Debug.LogError($"[StripSlicer] Không thấy texture {strip.AssetPath} (manifest lệch với thư mục?).");
                return SliceResult.Failed;
            }
            if (strip.Frames <= 0 || strip.CellWidth <= 0 || strip.CellHeight <= 0)
            {
                Debug.LogError($"[StripSlicer] Dòng manifest không hợp lệ: {strip.AssetPath}");
                return SliceResult.Failed;
            }

            var wanted = BuildRects(strip, alignment);

            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var current = provider.GetSpriteRects();

            if (importer.spriteImportMode == SpriteImportMode.Multiple && SameRects(current, wanted))
                return SliceResult.AlreadyCorrect;

            importer.spriteImportMode = SpriteImportMode.Multiple;
            provider.SetSpriteRects(wanted);
            var nameIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameIds?.SetNameFileIdPairs(wanted.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
            return SliceResult.Sliced;
        }

        /// <summary>Rect từng frame (gốc toạ độ texture ở góc dưới trái, frame 0 ở góc trên trái).</summary>
        public static SpriteRect[] BuildRects(StripEntry strip, SpriteAlignment alignment)
        {
            var columns = strip.Columns > 0 ? strip.Columns : strip.Frames;
            var textureHeight = strip.TextureHeight;
            var rects = new SpriteRect[strip.Frames];
            for (var i = 0; i < strip.Frames; i++)
            {
                var col = i % columns;
                var row = i / columns;
                var name = FrameName(strip.FileName, i);
                rects[i] = new SpriteRect
                {
                    name = name,
                    spriteID = StableSpriteId(name),
                    rect = new Rect(col * strip.CellWidth, textureHeight - (row + 1) * strip.CellHeight, strip.CellWidth, strip.CellHeight),
                    alignment = alignment,
                    pivot = StripManifest.PivotOf(alignment),
                    border = Vector4.zero,
                };
            }
            return rects;
        }

        public static string FrameName(string fileName, int index) => $"{fileName}_{index}";

        /// <summary>GUID cố định suy ra từ tên frame (MD5).</summary>
        public static GUID StableSpriteId(string name)
        {
            using (var md5 = MD5.Create())
            {
                var hash = md5.ComputeHash(Encoding.UTF8.GetBytes("Poinpy.Sprite:" + name));
                var sb = new StringBuilder(32);
                foreach (var b in hash) sb.Append(b.ToString("x2"));
                return new GUID(sb.ToString());
            }
        }

        private static bool SameRects(IReadOnlyList<SpriteRect> a, IReadOnlyList<SpriteRect> b)
        {
            if (a == null || a.Count != b.Count) return false;
            for (var i = 0; i < a.Count; i++)
            {
                if (a[i].name != b[i].name || a[i].rect != b[i].rect || a[i].alignment != b[i].alignment
                    || a[i].pivot != b[i].pivot || a[i].spriteID != b[i].spriteID)
                    return false;
            }
            return true;
        }
    }
}
