using System.Collections.Generic;
using System.IO;
using System.Linq;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Editor.Chunks
{
    /// <summary>
    /// Tạo tài nguyên cho công cụ vẽ chunk: Tile Palette từng biome (<see cref="PaletteDir"/>), tile bẫy, và prefab marker
    /// (<see cref="MarkerDir"/>) lấy hình từ prefab thật của game. Chạy lại = cập nhật đè.
    /// </summary>
    public static class ChunkAuthoringAssets
    {
        public const string PaletteDir = "Assets/_Project/Art/Palettes";
        public const string MarkerDir = "Assets/_Project/Prefabs/ChunkMarkers";
        public const string HazardTileDir = "Assets/_Project/Data/Tiles/ChunkAuthoring";

        [MenuItem("Poinpy/Chunk/Rebuild Palettes && Markers", priority = 50)]
        public static void BuildAll()
        {
            Directory.CreateDirectory(PaletteDir);
            Directory.CreateDirectory(MarkerDir);
            Directory.CreateDirectory(HazardTileDir);
            AssetDatabase.Refresh();
            var catalog = ChunkAuthoringScene.Catalog();
            for (var i = 0; i < catalog.Count; i++) BuildHazardTile(catalog.biomes[i]);
            AssetDatabase.SaveAssets();
            for (var i = 0; i < catalog.Count; i++) BuildPalette(catalog.biomes[i]);
            BuildMarkers(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ChunkAuthoring] Đã tạo palette ({PaletteDir}) và marker ({MarkerDir}).");
        }

        public static string PalettePath(string biomeId) => $"{PaletteDir}/Palette_{biomeId}.prefab";

        public static TileBase HazardTile(string biomeId) =>
            AssetDatabase.LoadAssetAtPath<TileBase>($"{HazardTileDir}/Tile_Hazard_{biomeId}.asset");

        private static Sprite SpriteOf(GameObject prefab)
        {
            var r = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
            return r != null ? r.sprite : null;
        }

        private static void BuildHazardTile(BiomeConfig biome)
        {
            var path = $"{HazardTileDir}/Tile_Hazard_{biome.biomeId}.asset";
            var sprite = biome.staticHazardPrefabs != null && biome.staticHazardPrefabs.Length > 0 ? SpriteOf(biome.staticHazardPrefabs[0]) : null;
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.color = new Color(1f, 0.55f, 0.55f, 1f);
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
        }

        private static void BuildPalette(BiomeConfig biome)
        {
            var path = PalettePath(biome.biomeId);
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var prefab = GridPaletteUtility.CreateNewPalette(PaletteDir, $"Palette_{biome.biomeId}", GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
            // Sửa trực tiếp asset prefab (SaveAsPrefabAsset sẽ làm mất sub-asset GridPalette → palette không hiện trong Tile Palette).
            var map = prefab.GetComponentInChildren<Tilemap>();
            map.SetTile(new Vector3Int(0, 0, 0), biome.tiles.groundTop);
            map.SetTile(new Vector3Int(1, 0, 0), biome.tiles.groundFill);
            map.SetTile(new Vector3Int(2, 0, 0), biome.tiles.platformTop);
            map.SetTile(new Vector3Int(3, 0, 0), HazardTile(biome.biomeId));
            map.color = biome.tiles.tint;
            EditorUtility.SetDirty(map);
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssets();
        }

        // ---------- Marker ----------

        private struct Spec
        {
            public string Name;
            public MarkerKind Kind;
            public MarkerAnchor Anchor;
            public Vector2Int Travel;
            public Sprite Sprite;
            public Color Tint;
            public GameObject Enemy;
        }

        public static string MarkerName(MarkerKind kind, MarkerAnchor anchor, GameObject enemy)
        {
            if (kind == MarkerKind.Enemy) return enemy != null ? $"Marker_Enemy_{enemy.name}" : "Marker_Enemy_Auto";
            if (kind == MarkerKind.Slot && anchor == MarkerAnchor.Air) return "Marker_Slot_Air";
            return $"Marker_{kind}";
        }

        public static GameObject MarkerPrefab(MarkerKind kind, MarkerAnchor anchor, GameObject enemy) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{MarkerDir}/{MarkerName(kind, anchor, enemy)}.prefab");

        private static void BuildMarkers(BiomeCatalog catalog)
        {
            var square = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite Of(string path) => SpriteOf(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var garden = catalog.biomes[0];
            var specs = new List<Spec>
            {
                new Spec { Name = "Marker_PlayerStart", Kind = MarkerKind.PlayerStart, Sprite = Of(GameplayPrefabBuilder.PrefabDir + "/Player_ClassicCat.prefab") ?? square, Tint = Color.white },
                new Spec { Name = "Marker_Portal", Kind = MarkerKind.Portal, Sprite = Of(GameplayPrefabBuilder.PortalPrefab) ?? square, Tint = Color.white },
                new Spec { Name = "Marker_Checkpoint", Kind = MarkerKind.Checkpoint, Sprite = Of(GameplayPrefabBuilder.CheckpointPrefab) ?? square, Tint = Color.white },
                new Spec { Name = "Marker_Fruit", Kind = MarkerKind.Fruit, Anchor = MarkerAnchor.Air, Sprite = Of(GameplayPrefabBuilder.PrefabDir + "/Fruit_Orange.prefab") ?? square, Tint = Color.white },
                new Spec { Name = "Marker_Coin", Kind = MarkerKind.Coin, Anchor = MarkerAnchor.Air, Sprite = Of(GameplayPrefabBuilder.FruitCoinPrefab) ?? square, Tint = Color.white },
                new Spec { Name = "Marker_Slot", Kind = MarkerKind.Slot, Sprite = square, Tint = new Color(1f, 1f, 1f, 0.5f) },
                new Spec { Name = "Marker_Slot_Air", Kind = MarkerKind.Slot, Anchor = MarkerAnchor.Air, Sprite = square, Tint = new Color(0.6f, 0.9f, 1f, 0.5f) },
                new Spec { Name = "Marker_StaticHazard", Kind = MarkerKind.StaticHazard, Sprite = SpriteOf(garden.staticHazardPrefabs.FirstOrDefault()) ?? square, Tint = new Color(1f, 0.6f, 0.6f) },
                new Spec { Name = "Marker_MovingHazard", Kind = MarkerKind.MovingHazard, Travel = new Vector2Int(2, 0), Sprite = SpriteOf(garden.movingHazardPrefabs.FirstOrDefault()) ?? square, Tint = new Color(1f, 0.6f, 0.6f) },
                new Spec { Name = "Marker_Enemy_Auto", Kind = MarkerKind.Enemy, Sprite = square, Tint = new Color(1f, 0f, 1f, 0.5f) },
            };
            var enemies = new List<GameObject>();
            for (var i = 0; i < catalog.Count; i++)
                foreach (var e in catalog.biomes[i].enemyPrefabs ?? new GameObject[0])
                    if (e != null && !enemies.Contains(e)) enemies.Add(e);
            foreach (var e in enemies)
                specs.Add(new Spec { Name = $"Marker_Enemy_{e.name}", Kind = MarkerKind.Enemy, Sprite = SpriteOf(e) ?? square, Tint = Color.white, Enemy = e });

            foreach (var s in specs) WriteMarker(s);
        }

        private static void WriteMarker(Spec s)
        {
            var go = new GameObject(s.Name);
            var m = go.AddComponent<ChunkMarkerAuthoring>();
            m.kind = s.Kind;
            m.anchor = s.Anchor;
            m.travel = s.Travel;
            var snap = go.AddComponent<ChunkMarkerSnap>();
            snap.enemyPrefab = s.Enemy;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = s.Sprite;
            sr.color = s.Tint;
            sr.sortingOrder = 50;
            var size = s.Sprite != null ? s.Sprite.bounds.size : Vector3.one;
            var scale = 0.9f / Mathf.Max(size.x, size.y, 0.01f); // vừa 1 ô
            visual.transform.localScale = new Vector3(scale, scale, 1f);
            go.transform.position = new Vector3(0.5f, 0.5f, 0f);

            PrefabUtility.SaveAsPrefabAsset(go, $"{MarkerDir}/{s.Name}.prefab");
            Object.DestroyImmediate(go);
        }
    }
}
