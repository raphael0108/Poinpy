using System.Collections.Generic;
using System.IO;
using System.Linq;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>
    /// Quy tắc nhận diện quái: trong cùng một biome, hoa/cây trang trí (lớp parallax, đúng như người chơi thấy: palette swap + giảm bão hoà/sáng + tint lớp)
    /// KHÔNG được (a) dùng chung sprite với quái, (b) có màu chủ đạo trùng quái nào (<see cref="ColorDominance"/>).
    /// Menu <c>Poinpy/Art/Validate Decor vs Enemies</c> in bảng màu chủ đạo từng biome; test <c>DecorEnemyRulesTests</c> gọi <see cref="Check"/>.
    /// </summary>
    public static class DecorEnemyValidator
    {
        public readonly struct Entry
        {
            public readonly string Name;
            public readonly string AssetPath;
            public readonly Color Dominant;

            public Entry(string name, string assetPath, Color dominant)
            {
                Name = name;
                AssetPath = assetPath;
                Dominant = dominant;
            }
        }

        [MenuItem("Poinpy/Art/Validate Decor vs Enemies", priority = 18)]
        private static void Menu() => ValidateBatch();

        public static void ValidateBatch()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            var lines = new List<string>();
            var problems = new List<string>();
            foreach (var biome in catalog.biomes)
            {
                problems.AddRange(Check(biome, out var report));
                lines.AddRange(report);
            }
            Debug.Log("[DecorEnemyValidator]\n" + string.Join("\n", lines));
            if (problems.Count > 0) Debug.LogError("[DecorEnemyValidator] Vi phạm:\n" + string.Join("\n", problems));
        }

        /// <summary>Danh sách vi phạm của một biome (rỗng = đạt); <paramref name="report"/> = bảng màu chủ đạo để xem.</summary>
        public static List<string> Check(BiomeConfig biome, out List<string> report)
        {
            var enemies = EnemyEntries(biome);
            var decor = DecorEntries(biome);
            var problems = new List<string>();
            report = new List<string>();

            foreach (var e in enemies) report.Add($"{biome.biomeId} quái  {e.Name,-12} {Describe(e.Dominant)}");
            foreach (var d in decor) report.Add($"{biome.biomeId} decor  {d.Name,-34} {Describe(d.Dominant)}");

            foreach (var d in decor)
            foreach (var e in enemies)
            {
                if (d.AssetPath == e.AssetPath)
                    problems.Add($"{biome.biomeId}: decor '{d.Name}' dùng chung sprite với quái '{e.Name}' ({d.AssetPath}).");
                ColorDominance.Distance(d.Dominant, e.Dominant, out var h, out var s, out var v);
                if (ColorDominance.TooSimilar(d.Dominant, e.Dominant))
                    problems.Add($"{biome.biomeId}: decor '{d.Name}' trùng màu chủ đạo với quái '{e.Name}' (Δhue {h:0.00}, Δsat {s:0.00}, Δval {v:0.00}).");
            }
            return problems;
        }

        public static List<Entry> EnemyEntries(BiomeConfig biome)
        {
            var list = new List<Entry>();
            foreach (var prefab in biome.enemyPrefabs.Where(p => p != null))
            {
                var sr = prefab.GetComponentInChildren<SpriteRenderer>();
                if (sr == null || sr.sprite == null) continue;
                var pixels = ReadSprite(sr.sprite);
                Tint(pixels, sr.color);
                list.Add(new Entry(prefab.name, AssetDatabase.GetAssetPath(sr.sprite), ColorDominance.Dominant(pixels)));
            }
            return list;
        }

        public static List<Entry> DecorEntries(BiomeConfig biome)
        {
            var list = new List<Entry>();
            AddDecor(list, biome, biome.parallaxFar, biome.parallaxFarTint);
            AddDecor(list, biome, biome.parallaxNear, biome.parallaxNearTint);
            return list;
        }

        private static void AddDecor(List<Entry> list, BiomeConfig biome, Sprite[] sprites, Color layerTint)
        {
            if (sprites == null) return;
            foreach (var sprite in sprites.Where(s => s != null))
            {
                var pixels = ReadSprite(sprite);
                if (!DecorTone.IsIdentity(biome.tiles))
                {
                    var mapped = DecorTone.MapPixels(System.Array.ConvertAll(pixels, p => (Color)p), biome.tiles);
                    for (var i = 0; i < pixels.Length; i++) pixels[i] = mapped[i];
                }
                Tint(pixels, layerTint);
                list.Add(new Entry(sprite.name, AssetDatabase.GetAssetPath(sprite), ColorDominance.Dominant(pixels)));
            }
        }

        private static void Tint(Color32[] pixels, Color tint)
        {
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                pixels[i] = new Color32((byte)(p.r * tint.r), (byte)(p.g * tint.g), (byte)(p.b * tint.b), p.a);
            }
        }

        private static string Describe(Color c)
        {
            Color.RGBToHSV(c, out var h, out var s, out var v);
            return $"hue {h * 360f,3:0}°  sat {s:0.00}  val {v:0.00}";
        }

        /// <summary>Pixel của sprite (đọc PNG gốc, không cần Read/Write): vùng rect của sprite, hàng 0 ở dưới.</summary>
        public static Color32[] ReadSprite(Sprite sprite)
        {
            var path = AssetDatabase.GetAssetPath(sprite);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path))) throw new System.InvalidOperationException($"Không đọc được {path}");
                var scale = (float)tex.width / sprite.texture.width;
                var r = sprite.rect;
                var rect = new RectInt(Mathf.RoundToInt(r.x * scale), Mathf.RoundToInt(r.y * scale),
                    Mathf.RoundToInt(r.width * scale), Mathf.RoundToInt(r.height * scale));
                return tex.GetPixels(rect.x, rect.y, rect.width, rect.height).Select(c => (Color32)c).ToArray();
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }
    }
}
