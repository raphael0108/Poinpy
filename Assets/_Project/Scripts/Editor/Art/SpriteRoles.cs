using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    /// <summary>Tra sprite theo cột <c>role</c> trong sprite_roles.csv, và lấy frame của dải (strip).</summary>
    public static class SpriteRoles
    {
        public static Dictionary<string, string> LoadPaths()
        {
            var text = File.ReadAllText(ArtPaths.SpriteRolesCsv);
            var map = new Dictionary<string, string>();
            foreach (var row in CsvReader.ParseWithHeader(text))
            {
                if (!row.TryGetValue("role", out var role) || string.IsNullOrEmpty(role)) continue;
                map[role] = $"{ArtPaths.ArtRoot}/{row["folder"]}/{row["file"]}.png";
            }
            return map;
        }

        public static Sprite Require(string role)
        {
            var paths = LoadPaths();
            if (!paths.TryGetValue(role, out var path))
                throw new InvalidOperationException($"sprite_roles.csv chưa có role '{role}'.");
            return LoadSprite(path, role);
        }

        public static Sprite RequireAt(IReadOnlyDictionary<string, string> paths, string role)
        {
            if (!paths.TryGetValue(role, out var path))
                throw new InvalidOperationException($"sprite_roles.csv chưa có role '{role}'.");
            return LoadSprite(path, role);
        }

        private static Sprite LoadSprite(string path, string role)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                throw new InvalidOperationException($"Role '{role}' trỏ tới {path} nhưng không load được Sprite (đã import chưa?).");
            return sprite;
        }

        /// <summary>Các frame của dải, ví dụ "Enemies/Slime/ENM_Slime_Idle_Strip_4f_64px.png", theo thứ tự frame.</summary>
        public static Sprite[] RequireStrip(string relativeStripPath)
        {
            var path = $"{ArtPaths.StripsRoot}/{relativeStripPath}";
            var frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => s.rect.x).ThenBy(s => s.name, StringComparer.Ordinal).ToArray();
            if (frames.Length == 0)
                throw new InvalidOperationException($"Dải {path} chưa được cắt frame – chạy Poinpy/Art/Reapply Import Settings.");
            return frames;
        }
    }
}
