using System.IO;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Editor.Chunks
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Starter Chunks</c>: ghi bộ chunk khởi đầu (<see cref="StarterChunkLibrary"/>) thành prefab trong
    /// <see cref="ChunkBaker.PrefabDir"/> rồi Bake. Prefab đã có thì GIỮ NGUYÊN (không ghi đè chỉnh tay), trừ khi nó không còn hợp lệ.
    /// </summary>
    public static class StarterChunkBuilder
    {
        [MenuItem("Poinpy/Build/Starter Chunks", priority = 21)]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ChunkBaker.PrefabDir);
            var created = 0;
            foreach (var def in StarterChunkLibrary.Build())
            {
                var path = $"{ChunkBaker.PrefabDir}/{def.Id}.prefab";
                if (!File.Exists(path) || IsStale(path))
                {
                    WritePrefab(def, path);
                    created++;
                }
                Object.DestroyImmediate(def);
            }
            AssetDatabase.Refresh();
            Debug.Log($"[StarterChunkBuilder] Ghi {created} prefab chunk (mới hoặc cũ không hợp lệ; còn lại giữ nguyên).");
            ChunkBaker.BakeAll();
        }

        /// <summary>Prefab cũ vi phạm luật chunk hiện tại (vd khe hẹp 1 ô) → ghi đè bằng bản thư viện đã sửa (giữ GUID).</summary>
        private static bool IsStale(string path)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var temp = ScriptableObject.CreateInstance<ChunkDefinition>();
                var errors = ChunkBaker.Read(root, temp);
                errors.AddRange(temp.Validate(-5, 4));
                Object.DestroyImmediate(temp);
                return errors.Count > 0;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Ghi <paramref name="def"/> thành prefab: Grid + tilemap Ground (tile Khu Vườn) + marker con.</summary>
        public static GameObject WritePrefab(ChunkDefinition def, string path)
        {
            var root = new GameObject(def.Id);
            root.AddComponent<Grid>().cellSize = Vector3.one;
            var authoring = root.AddComponent<ChunkAuthoring>();
            authoring.role = def.role;
            authoring.stageMask = def.stageMask;
            authoring.biomeMask = def.biomeMask;
            authoring.difficulty = def.difficulty;
            authoring.weight = def.weight;
            authoring.height = def.height;
            authoring.requiresWallBounce = def.requiresWallBounce;

            var groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(root.transform, false);
            var map = groundGo.AddComponent<Tilemap>();
            groundGo.AddComponent<TilemapRenderer>();
            foreach (var cell in def.cells)
                map.SetTile(new Vector3Int(cell.x, cell.y, 0), LoadTile(cell.kind));

            foreach (var marker in def.markers)
            {
                var go = new GameObject($"{marker.kind}_{marker.cell.x}_{marker.cell.y}");
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(marker.cell.x + 0.5f, marker.cell.y + 0.5f, 0f);
                var m = go.AddComponent<ChunkMarkerAuthoring>();
                m.kind = marker.kind;
                m.anchor = marker.anchor;
                m.travel = marker.travel;
                m.tag = marker.tag;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static TileBase LoadTile(TileKind kind)
        {
            switch (kind)
            {
                case TileKind.GroundTop: return AssetDatabase.LoadAssetAtPath<TileBase>(GameplayPrefabBuilder.TileGroundTop);
                case TileKind.GroundFill: return AssetDatabase.LoadAssetAtPath<TileBase>(GameplayPrefabBuilder.TileGroundFill);
                default: return AssetDatabase.LoadAssetAtPath<TileBase>(GameplayPrefabBuilder.TilePlatformTop);
            }
        }
    }
}
