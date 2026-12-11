using System.Collections.Generic;
using System.Linq;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Editor.Chunks
{
    /// <summary>
    /// Scene <c>ChunkAuthoring.unity</c> ↔ <see cref="ChunkDefinition"/>. Lớp Tilemap: Ground (GroundTop/GroundFill), OneWay (bục),
    /// Wall (viền tường, tự điền, không lưu), Hazard (mỗi ô = 1 bẫy tĩnh). Marker (quái, quả, xu…) là prefab kéo thả, bắt dính ô.
    /// </summary>
    public static class ChunkAuthoringScene
    {
        public const string ScenePath = "Assets/_Project/Scenes/Debug/ChunkAuthoring.unity";
        public const string RootName = "ChunkRoot";
        public const string GroundLayer = "Ground", OneWayLayer = "OneWay", WallLayer = "Wall", HazardLayer = "Hazard";

        public static ChunkAuthoringFrame FindFrame() => Object.FindObjectOfType<ChunkAuthoringFrame>();

        // ---------- Dữ liệu dùng chung ----------

        public static BiomeCatalog Catalog() => AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);

        public static GenerationRules Rules()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            return new GenerationRules
            {
                ChunkWidthCells = balance != null ? balance.chunkWidthCells : 10,
                MaxPlatformGap = balance != null ? balance.maxPlatformGap : 5f,
                SafeLandingCells = balance != null ? balance.safeLandingCells : 3,
                ItemClearance = balance != null ? balance.itemClearance : 1,
                StationaryExtraLandingCells = balance != null ? balance.stationaryExtraLandingCells : 1,
                MovingHazardTravelCells = balance != null ? balance.movingHazardTravelCells : 2,
            };
        }

        public static ChunkPool Pool() => AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);

        /// <summary>Tile → loại ô, gom của mọi biome (vẽ bằng palette biome nào cũng nhận).</summary>
        private static Dictionary<TileBase, TileKind> TileKinds()
        {
            var map = new Dictionary<TileBase, TileKind>();
            void Add(TileBase t, TileKind k) { if (t != null && !map.ContainsKey(t)) map.Add(t, k); }
            var catalog = Catalog();
            for (var i = 0; catalog != null && i < catalog.Count; i++)
            {
                var t = catalog.biomes[i].tiles;
                Add(t.groundTop, TileKind.GroundTop);
                Add(t.groundFill, TileKind.GroundFill);
                Add(t.platformTop, TileKind.Platform);
            }
            Add(AssetDatabase.LoadAssetAtPath<TileBase>(GameplayPrefabBuilder.TileGroundTop), TileKind.GroundTop);
            Add(AssetDatabase.LoadAssetAtPath<TileBase>(GameplayPrefabBuilder.TileGroundFill), TileKind.GroundFill);
            Add(AssetDatabase.LoadAssetAtPath<TileBase>(GameplayPrefabBuilder.TilePlatformTop), TileKind.Platform);
            return map;
        }

        public static TileBase TileFor(BiomeConfig biome, TileKind kind)
        {
            switch (kind)
            {
                case TileKind.GroundTop: return biome.tiles.groundTop;
                case TileKind.GroundFill: return biome.tiles.groundFill;
                default: return biome.tiles.platformTop;
            }
        }

        // ---------- Scene ----------

        /// <summary>Mở scene vẽ chunk (tạo nếu chưa có). Trả null nếu người dùng huỷ lưu scene hiện tại.</summary>
        public static ChunkAuthoringFrame OpenScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;
            if (!System.IO.File.Exists(ScenePath)) CreateSceneAsset();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return FindFrame();
        }

        public static void CreateSceneAsset()
        {
            ChunkAuthoringAssets.BuildAll();
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera", typeof(Camera));
            cam.tag = "MainCamera";
            var camera = cam.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 8f;
            cam.transform.position = new Vector3(0f, 5f, -10f);

            var root = new GameObject(RootName);
            root.AddComponent<Grid>().cellSize = Vector3.one;
            root.AddComponent<ChunkAuthoring>();
            root.AddComponent<ChunkAuthoringFrame>().widthCells = Rules().ChunkWidthCells;
            var order = 0;
            foreach (var name in new[] { WallLayer, GroundLayer, OneWayLayer, HazardLayer })
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<Tilemap>();
                go.AddComponent<TilemapRenderer>().sortingOrder = order++;
            }
            RefreshFrame(root.GetComponent<ChunkAuthoringFrame>());
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        public static Tilemap Layer(ChunkAuthoringFrame frame, string name)
        {
            var t = frame.transform.Find(name);
            return t != null ? t.GetComponent<Tilemap>() : null;
        }

        /// <summary>Điền lại viền tường + đổi tile Ground/OneWay/Hazard sang biome đang chọn, nền camera theo biome.</summary>
        public static void RefreshFrame(ChunkAuthoringFrame frame)
        {
            var biome = Catalog().Get(frame.biomeIndex);
            var kinds = TileKinds();
            foreach (var name in new[] { GroundLayer, OneWayLayer })
            {
                var map = Layer(frame, name);
                map.color = biome.tiles.tint;
                foreach (var pos in new List<Vector3Int>(AllPositions(map)))
                    if (map.GetTile(pos) is TileBase tile && kinds.TryGetValue(tile, out var kind))
                        map.SetTile(pos, TileFor(biome, kind));
            }
            var hazard = Layer(frame, HazardLayer);
            var hazardTile = ChunkAuthoringAssets.HazardTile(biome.biomeId);
            foreach (var pos in new List<Vector3Int>(AllPositions(hazard)))
                if (hazard.GetTile(pos) != null) hazard.SetTile(pos, hazardTile);

            var wall = Layer(frame, WallLayer);
            wall.ClearAllTiles();
            wall.color = biome.tiles.tint;
            for (var y = 0; y < frame.Height; y++)
            {
                wall.SetTile(new Vector3Int(frame.MinX - 1, y, 0), biome.tiles.wall);
                wall.SetTile(new Vector3Int(frame.MaxX + 1, y, 0), biome.tiles.wall);
            }
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = biome.skyColor;
            EditorUtility.SetDirty(frame);
        }

        private static IEnumerable<Vector3Int> AllPositions(Tilemap map)
        {
            foreach (var pos in map.cellBounds.allPositionsWithin) yield return pos;
        }

        public static void Clear(ChunkAuthoringFrame frame)
        {
            foreach (var name in new[] { GroundLayer, OneWayLayer, HazardLayer }) Layer(frame, name).ClearAllTiles();
            foreach (var m in Object.FindObjectsOfType<ChunkMarkerAuthoring>()) Object.DestroyImmediate(m.gameObject);
            frame.errorCells.Clear();
        }

        // ---------- Scene → ChunkDefinition ----------

        /// <summary>Đọc scene thành chunk. <paramref name="errors"/>: lỗi đọc (tile lạ, sai lớp, tường vẽ lạc…) kèm ô.</summary>
        public static ChunkDefinition ToDefinition(ChunkAuthoringFrame frame, List<ChunkAuthoringValidator.Issue> errors)
        {
            var authoring = frame.GetComponent<ChunkAuthoring>();
            var def = ScriptableObject.CreateInstance<ChunkDefinition>();
            def.chunkId = frame.chunkId;
            def.name = frame.chunkId;
            def.role = authoring.role;
            def.stageMask = authoring.stageMask;
            def.difficulty = authoring.difficulty;
            def.weight = authoring.weight;
            def.height = authoring.height;
            def.requiresWallBounce = authoring.requiresWallBounce;
            def.biomeMask = frame.allBiomes ? 0 : 1 << frame.biomeIndex;
            var biome = Catalog().Get(frame.biomeIndex);
            var kinds = TileKinds();

            void Error(string text, params Vector2Int[] cells)
            {
                var issue = new ChunkAuthoringValidator.Issue { Message = text };
                issue.Cells.AddRange(cells);
                errors.Add(issue);
            }

            var seen = new HashSet<Vector2Int>();
            foreach (var layerName in new[] { GroundLayer, OneWayLayer })
            {
                var map = Layer(frame, layerName);
                foreach (var pos in map.cellBounds.allPositionsWithin)
                {
                    var tile = map.GetTile(pos);
                    if (tile == null) continue;
                    var cell = CellOf(frame, map, pos);
                    if (!kinds.TryGetValue(tile, out var kind))
                    {
                        Error($"Ô {cell} dùng tile '{tile.name}' không phải tile nền của game (hãy vẽ bằng Tile Palette Garden/Ice/Lava).", cell);
                        continue;
                    }
                    if (layerName == GroundLayer && kind == TileKind.Platform)
                        Error($"Ô {cell} là tile bục 1 chiều nhưng nằm ở lớp Ground. Hãy vẽ bục ở lớp OneWay.", cell);
                    else if (layerName == OneWayLayer && kind != TileKind.Platform)
                        Error($"Ô {cell} là tile đất nhưng nằm ở lớp OneWay. Hãy vẽ đất ở lớp Ground.", cell);
                    if (!seen.Add(cell)) Error($"Ô {cell} bị vẽ ở cả Ground và OneWay.", cell);
                    else def.cells.Add(new ChunkCell(cell.x, cell.y, kind));
                }
            }
            def.cells = def.cells.OrderBy(c => c.y).ThenBy(c => c.x).ToList();

            var wall = Layer(frame, WallLayer);
            foreach (var pos in wall.cellBounds.allPositionsWithin)
            {
                if (wall.GetTile(pos) == null) continue;
                var cell = CellOf(frame, wall, pos);
                if (cell.x != frame.MinX - 1 && cell.x != frame.MaxX + 1)
                    Error($"Ô {cell} vẽ tường giữa màn: chunk không lưu tường, tường chỉ là viền hai bên. Xoá ô này hoặc vẽ bằng Ground.", cell);
            }

            var hazard = Layer(frame, HazardLayer);
            foreach (var pos in hazard.cellBounds.allPositionsWithin)
                if (hazard.GetTile(pos) != null)
                {
                    var cell = CellOf(frame, hazard, pos);
                    def.markers.Add(new ChunkMarker(MarkerKind.StaticHazard, cell));
                }

            foreach (var m in Object.FindObjectsOfType<ChunkMarkerAuthoring>())
            {
                var local = frame.transform.InverseTransformPoint(m.transform.position);
                var cell = new Vector2Int(Mathf.FloorToInt(local.x), Mathf.FloorToInt(local.y));
                var tag = m.tag;
                var snap = m.GetComponent<ChunkMarkerSnap>();
                if (m.kind == MarkerKind.Enemy && snap != null && snap.enemyPrefab != null)
                {
                    if (frame.allBiomes)
                        Error($"Quái '{snap.enemyPrefab.name}' ở {cell} chỉ định loại nên chunk phải gắn với 1 biome (tắt 'allBiomes') hoặc dùng marker Enemy_Auto.", cell);
                    var index = System.Array.IndexOf(biome.enemyPrefabs ?? new GameObject[0], snap.enemyPrefab);
                    if (index < 0) Error($"Quái '{snap.enemyPrefab.name}' ở {cell} không có trong biome {biome.biomeId}. Dùng quái của biome này hoặc đổi biome.", cell);
                    else tag = index + 1;
                }
                def.markers.Add(new ChunkMarker(m.kind, cell, m.anchor, m.travel, tag));
            }
            return def;
        }

        private static Vector2Int CellOf(ChunkAuthoringFrame frame, Tilemap map, Vector3Int pos)
        {
            var local = frame.transform.InverseTransformPoint(map.CellToWorld(pos) + map.cellSize * 0.5f);
            return new Vector2Int(Mathf.FloorToInt(local.x), Mathf.FloorToInt(local.y));
        }

        // ---------- ChunkDefinition → scene ----------

        public static void Fill(ChunkAuthoringFrame frame, ChunkDefinition def, string sourcePrefab)
        {
            var authoring = frame.GetComponent<ChunkAuthoring>();
            authoring.role = def.role;
            authoring.stageMask = def.stageMask;
            authoring.difficulty = def.difficulty;
            authoring.weight = def.weight;
            authoring.height = def.height;
            authoring.requiresWallBounce = def.requiresWallBounce;
            frame.chunkId = def.Id;
            frame.sourcePrefab = sourcePrefab;
            frame.allBiomes = def.biomeMask == 0;
            if (def.biomeMask != 0) frame.biomeIndex = Mathf.Max(0, (int)System.Math.Log(def.biomeMask & -def.biomeMask, 2));

            Clear(frame);
            RefreshFrame(frame);
            var biome = Catalog().Get(frame.biomeIndex);
            foreach (var c in def.cells)
                Layer(frame, c.kind == TileKind.Platform ? OneWayLayer : GroundLayer).SetTile(new Vector3Int(c.x, c.y, 0), TileFor(biome, c.kind));

            foreach (var m in def.markers)
            {
                if (m.kind == MarkerKind.StaticHazard && m.tag == 0)
                {
                    Layer(frame, HazardLayer).SetTile(new Vector3Int(m.cell.x, m.cell.y, 0), ChunkAuthoringAssets.HazardTile(biome.biomeId));
                    continue;
                }
                var prefab = ChunkAuthoringAssets.MarkerPrefab(m.kind, m.anchor, m.tag > 0 && m.kind == MarkerKind.Enemy && biome.enemyPrefabs != null
                    && m.tag - 1 < biome.enemyPrefabs.Length ? biome.enemyPrefabs[m.tag - 1] : null);
                if (prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.position = frame.transform.TransformPoint(new Vector3(m.cell.x + 0.5f, m.cell.y + 0.5f, 0f));
                var auth = go.GetComponent<ChunkMarkerAuthoring>();
                auth.anchor = m.anchor;
                auth.travel = m.travel;
                auth.tag = m.tag;
            }
            EditorUtility.SetDirty(frame);
        }
    }
}
