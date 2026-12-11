using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/UI Font</c>: tạo TMP Font Asset (Dynamic) từ file .ttf/.otf trong
    /// <see cref="FontFolder"/>, nạp sẵn dải ký tự tiếng Việt và đặt làm font mặc định của TMP.
    /// </summary>
    public static class UiFontBuilder
    {
        public const string FontFolder = "Assets/_Project/Fonts";

        private const string UppercaseVietnamese =
            "ÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴĐ";

        private const string ExtraPunctuation = "…–—“”‘’•·×°";

        /// <summary>ASCII in được + toàn bộ chữ cái tiếng Việt có dấu (hoa + thường) + vài dấu câu.</summary>
        public static readonly string VietnameseCharacters = BuildCharset();

        [MenuItem("Poinpy/Build/UI Font", priority = 20)]
        private static void BuildMenu() => Build();

        /// <summary>Trả về font asset mặc định (hoặc null + log lỗi). Các builder UI dùng hàm này.</summary>
        public static TMP_FontAsset Build()
        {
            if (!TryFindSourceFont(out var font, out var fontPath))
            {
                Fail($"Không thấy file font (.ttf/.otf) trong {FontFolder}. Chép Be Vietnam Pro Bold vào đó rồi chạy lại.");
                return null;
            }

            var assetPath = $"{FontFolder}/{font.name} SDF.asset";
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (asset == null)
            {
                asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic, true);
                if (asset == null)
                {
                    Fail($"TMP không tạo được font asset từ {fontPath}.");
                    return null;
                }

                asset.name = $"{font.name} SDF";
                AssetDatabase.CreateAsset(asset, assetPath);
                asset.material.name = $"{font.name} SDF Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
                foreach (var tex in asset.atlasTextures)
                {
                    tex.name = $"{font.name} SDF Atlas";
                    AssetDatabase.AddObjectToAsset(tex, asset);
                }
            }

            asset.TryAddCharacters(VietnameseCharacters, out var missing);
            EditorUtility.SetDirty(asset);
            foreach (var tex in asset.atlasTextures) EditorUtility.SetDirty(tex);
            AssetDatabase.SaveAssets();

            if (!string.IsNullOrEmpty(missing))
                Debug.LogError($"[UiFont] Font {font.name} thiếu {missing.Length} ký tự cần dùng: \"{missing}\" – chọn font khác có đủ tiếng Việt.");
            else
                Debug.Log($"[UiFont] {assetPath}: đủ {VietnameseCharacters.Length} ký tự (gồm tiếng Việt).");

            SetAsTmpDefault(asset);
            return asset;
        }

        /// <summary>Font asset đã tạo (null nếu chưa chạy menu).</summary>
        public static TMP_FontAsset LoadDefaultFont()
        {
            var guid = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { FontFolder }).FirstOrDefault();
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
        }

        private static bool TryFindSourceFont(out Font font, out string path)
        {
            font = null;
            path = null;
            if (!AssetDatabase.IsValidFolder(FontFolder)) return false;

            var paths = AssetDatabase.FindAssets("t:Font", new[] { FontFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".ttf", System.StringComparison.OrdinalIgnoreCase)
                            || p.EndsWith(".otf", System.StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (paths.Count == 0) return false;

            path = paths.FirstOrDefault(p => p.IndexOf("Vietnam", System.StringComparison.OrdinalIgnoreCase) >= 0
                                             && p.IndexOf("Bold", System.StringComparison.OrdinalIgnoreCase) >= 0)
                   ?? paths.FirstOrDefault(p => p.IndexOf("Vietnam", System.StringComparison.OrdinalIgnoreCase) >= 0)
                   ?? paths[0];
            font = AssetDatabase.LoadAssetAtPath<Font>(path);
            return font != null;
        }

        private static void SetAsTmpDefault(TMP_FontAsset asset)
        {
            var settings = TMP_Settings.instance;
            if (settings == null)
            {
                Debug.LogError("[UiFont] Chưa có TMP Settings (Window > TextMeshPro > Import TMP Essential Resources).");
                return;
            }

            var so = new SerializedObject(settings);
            var prop = so.FindProperty("m_defaultFontAsset");
            if (prop == null) { Debug.LogError("[UiFont] Không tìm thấy m_defaultFontAsset trong TMP Settings."); return; }
            prop.objectReferenceValue = asset;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UiFont] Đã đặt {asset.name} làm font mặc định của TMP.");
        }

        private static void Fail(string message)
        {
            Debug.LogError($"[UiFont] {message}");
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Poinpy – UI Font", message, "OK");
        }

        private static string BuildCharset()
        {
            var sb = new StringBuilder();
            for (var c = 32; c < 127; c++) sb.Append((char)c);
            sb.Append(UppercaseVietnamese);
            sb.Append(UppercaseVietnamese.ToLowerInvariant());
            sb.Append(ExtraPunctuation);
            return new string(sb.ToString().Distinct().ToArray());
        }
    }
}
