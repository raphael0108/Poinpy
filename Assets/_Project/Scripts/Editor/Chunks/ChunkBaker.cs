using System.Collections.Generic;
using System.IO;
using System.Linq;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Editor.Chunks
{
    /// <summary>
    /// Menu <c>Poinpy/Chunks/Bake Chunks</c>: đọc mọi prefab trong <see cref="PrefabDir"/> (tilemap Ground + marker) và ghi
    /// <see cref="ChunkDefinition"/> vào <see cref="DataDir"/> + cập nhật <see cref="ChunkPool"/>.
    /// Chunk sai luật (<see cref="ChunkDefinition.Validate"/>) bị log đỏ và bỏ qua; asset cũ của nó được giữ nguyên.
    /// </summary>
    public static class ChunkBaker
    {
        public const string PrefabDir = "Assets/_Project/Prefabs/Chunks";
        public const string DataDir = "Assets/_Project/Data/Chunks";

        [MenuItem("Poinpy/Chunks/Bake Chunks", priority = 20)]
        public static void BakeAll()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            var rules = new GenerationRules { ChunkWidthCells = balance != null ? balance.chunkWidthCells : 10 };
            Directory.CreateDirectory(DataDir);

            var baked = new List<ChunkDefinition>();
            var failed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var temp = ScriptableObject.CreateInstance<ChunkDefinition>();
                    var errors = Read(root, temp);
                    errors.AddRange(temp.Validate(rules.MinX, rules.MaxX));
                    if (errors.Count > 0)
                    {
                        failed++;
                        foreach (var error in errors) Debug.LogError($"[ChunkBaker] {path}: {error}");
                        Object.DestroyImmediate(temp);
                        continue;
                    }
                    baked.Add(Save(temp));
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            baked = baked.OrderBy(c => c.Id).ToList();
            var pool = AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);
            if (pool == null)
            {
                pool = ScriptableObject.CreateInstance<ChunkPool>();
                AssetDatabase.CreateAsset(pool, ChunkPool.AssetPath);
            }
            pool.chunks = baked;
            EditorUtility.SetDirty(pool);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ChunkBaker] Bake {baked.Count} chunk, {failed} lỗi (xem log đỏ).");
        }

        /// <summary>Đọc prefab chunk vào <paramref name="target"/>. Trả danh sách lỗi đọc (tile lạ, thiếu component…).</summary>
        public static List<string> Read(GameObject root, ChunkDefinition target)
        {
            var errors = new List<string>();
            var authoring = root.GetComponent<ChunkAuthoring>();
            if (authoring == null)
            {
                errors.Add("thiếu component ChunkAuthoring ở gốc prefab.");
                return errors;
            }

            target.name = root.name;
            target.chunkId = root.name;
            target.role = authoring.role;
            target.stageMask = authoring.stageMask;
            target.biomeMask = authoring.biomeMask;
            target.difficulty = authoring.difficulty;
            target.weight = authoring.weight;
            target.height = authoring.height;
            target.requiresWallBounce = authoring.requiresWallBounce;
            target.cells = new List<ChunkCell>();
            target.markers = new List<ChunkMarker>();

            var kinds = TileKinds();
            var map = root.GetComponentInChildren<Tilemap>();
            if (map == null) errors.Add("thiếu Tilemap 'Ground'.");
            else
            {
                map.CompressBounds();
                foreach (var pos in map.cellBounds.allPositionsWithin)
                {
                    var tile = map.GetTile(pos);
                    if (tile == null) continue;
                    var world = map.CellToWorld(pos);
                    var local = root.transform.InverseTransformPoint(world + map.cellSize * 0.5f);
                    var cell = new Vector2Int(Mathf.FloorToInt(local.x), Mathf.FloorToInt(local.y));
                    if (!kinds.TryGetValue(AssetDatabase.GetAssetPath(tile), out var kind))
                    {
                        errors.Add($"ô {cell} dùng tile '{tile.name}' không phải tile Khu Vườn (GroundTop/GroundFill/PlatformTop).");
                        continue;
                    }
                    target.cells.Add(new ChunkCell(cell.x, cell.y, kind));
                }
                target.cells = target.cells.OrderBy(c => c.y).ThenBy(c => c.x).ToList();
            }

            foreach (var marker in root.GetComponentsInChildren<ChunkMarkerAuthoring>())
            {
                var local = root.transform.InverseTransformPoint(marker.transform.position);
                var cell = new Vector2Int(Mathf.FloorToInt(local.x), Mathf.FloorToInt(local.y));
                target.markers.Add(new ChunkMarker(marker.kind, cell, marker.anchor, marker.travel, marker.tag));
            }
            return errors;
        }

        private static Dictionary<string, TileKind> TileKinds() => new Dictionary<string, TileKind>
        {
            { GameplayPrefabBuilder.TileGroundTop, TileKind.GroundTop },
            { GameplayPrefabBuilder.TileGroundFill, TileKind.GroundFill },
            { GameplayPrefabBuilder.TilePlatformTop, TileKind.Platform },
        };

        /// <summary>Ghi <paramref name="temp"/> vào asset <c>Chunk_&lt;Id&gt;.asset</c> (giữ GUID nếu đã có).</summary>
        private static ChunkDefinition Save(ChunkDefinition temp)
        {
            var path = $"{DataDir}/Chunk_{temp.Id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<ChunkDefinition>(path);
            if (existing == null)
            {
                temp.name = $"Chunk_{temp.Id}";
                AssetDatabase.CreateAsset(temp, path);
                return temp;
            }
            temp.name = existing.name;
            EditorUtility.CopySerialized(temp, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(temp);
            return existing;
        }
    }
}
