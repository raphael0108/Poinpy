using Poinpy.Gameplay;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Run
{
    /// <summary>
    /// Biến <see cref="StageLayout"/> thành tilemap Ground/Walls + đối tượng + nền parallax dưới một object <c>StageRoot</c>.
    /// Ground = một tilemap platform một chiều, tường cứng suốt chiều cao.
    /// Cả ải dịch xuống <c>−StartY</c> để chân player xuất phát ở y = 0 như màn thử. <see cref="Clear"/> huỷ toàn bộ ải cũ.
    /// </summary>
    public class StageBuilder : MonoBehaviour
    {
        public const string GroundLayerName = "Ground";
        public const string WallLayerName = "Wall";
        private const int WallBelowStart = 12;
        private const int WallAboveTop = 12;

        [SerializeField] private StagePrefabs prefabs = new StagePrefabs();
        [SerializeField] private PhysicsMaterial2D wallMaterial;

        public StagePrefabs Prefabs => prefabs;
        public PhysicsMaterial2D WallMaterial { get => wallMaterial; set => wallMaterial = value; }
        public Transform Root { get; private set; }

        public void Configure(StagePrefabs stagePrefabs, PhysicsMaterial2D wall)
        {
            prefabs = stagePrefabs;
            wallMaterial = wall;
        }

        public void Clear()
        {
            if (Root == null) return;
            if (Application.isPlaying) Destroy(Root.gameObject);
            else DestroyImmediate(Root.gameObject);
            Root = null;
        }

        public StageBuildResult Build(StageLayout layout, BiomeConfig biome)
        {
            Clear();
            var offsetY = -layout.StartY;
            var root = new GameObject("StageRoot");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, offsetY, 0f);
            Root = root.transform;

            var result = new StageBuildResult
            {
                WallLeftX = layout.WallLeftX,
                WallRightX = layout.WallRightX,
                WorldMinY = -WallBelowStart,
                WorldMaxY = layout.TotalHeight + offsetY,
            };

            BuildTilemaps(layout, biome);
            BuildSpawns(layout, biome, result);
            BuildParallax(layout, biome, offsetY);

            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = biome.skyColor;
            return result;
        }

        private void BuildTilemaps(StageLayout layout, BiomeConfig biome)
        {
            var grid = new GameObject("Grid");
            grid.transform.SetParent(Root, false);
            grid.AddComponent<Grid>().cellSize = Vector3.one;

            var tiles = ThemedTiles(biome);
            var ground = CreateTilemap(grid.transform, "Ground", GroundLayerName, oneWay: true, tiles.tint);
            var walls = CreateTilemap(grid.transform, "Walls", WallLayerName, oneWay: false, tiles.tint);
            if (wallMaterial != null)
            {
                walls.GetComponent<TilemapCollider2D>().sharedMaterial = wallMaterial;
                walls.GetComponent<CompositeCollider2D>().sharedMaterial = wallMaterial;
            }

            foreach (var cell in layout.Ground)
                ground.SetTile(new Vector3Int(cell.X, cell.Y, 0), TileFor(tiles, cell.Kind));

            var yMin = -WallBelowStart + Mathf.RoundToInt(layout.StartY);
            for (var y = yMin; y < layout.TotalHeight + WallAboveTop; y++)
            {
                walls.SetTile(new Vector3Int(layout.WallLeftX, y, 0), tiles.wall);
                walls.SetTile(new Vector3Int(layout.WallRightX, y, 0), tiles.wall);
            }

            Bake(ground);
            Bake(walls);
        }

        /// <summary>Bộ tile đã palette-swap (nếu biome bật gradientMap), cache theo biome.</summary>
        private static TileTheme ThemedTiles(BiomeConfig biome)
        {
            var t = biome.tiles;
            if (!TileRecolor.IsActive(t)) return t;
            var id = biome.biomeId;
            return new TileTheme
            {
                groundTop = TileRecolor.Tile(t.groundTop, t, id),
                groundFill = TileRecolor.Tile(t.groundFill, t, id),
                platformTop = TileRecolor.Tile(t.platformTop, t, id),
                wall = TileRecolor.Tile(t.wall, t, id),
                tint = t.tint,
            };
        }

        private static Sprite[] Themed(BiomeConfig biome, Sprite[] sprites)
        {
            if (sprites == null || DecorTone.IsIdentity(biome.tiles)) return sprites;
            return System.Array.ConvertAll(sprites, s => TileRecolor.DecorSprite(s, biome.tiles, biome.biomeId));
        }

        private static TileBase TileFor(TileTheme tiles, TileKind kind)
        {
            switch (kind)
            {
                case TileKind.GroundTop: return tiles.groundTop;
                case TileKind.GroundFill: return tiles.groundFill;
                default: return tiles.platformTop;
            }
        }

        /// <summary>TilemapCollider2D chỉ xử lý thay đổi ô ở update kế tiếp; ép xử lý ngay để collider có trong cùng frame.</summary>
        private static void Bake(Tilemap map)
        {
            map.CompressBounds();
            map.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
            map.GetComponent<CompositeCollider2D>().GenerateGeometry();
        }

        private static Tilemap CreateTilemap(Transform parent, string name, string layerName, bool oneWay, Color tint)
        {
            var go = new GameObject(name) { layer = LayerMask.NameToLayer(layerName) };
            go.transform.SetParent(parent, false);
            var map = go.AddComponent<Tilemap>();
            map.color = tint;
            go.AddComponent<TilemapRenderer>().sortingOrder = 0;

            var tileCollider = go.AddComponent<TilemapCollider2D>();
            tileCollider.usedByComposite = true;
            var composite = go.AddComponent<CompositeCollider2D>(); // tự thêm Rigidbody2D
            go.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

            if (oneWay)
            {
                composite.usedByEffector = true;
                var effector = go.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.useOneWayGrouping = true;
                effector.surfaceArc = 170f;
                effector.useSideFriction = false;
                effector.useSideBounce = false;
            }
            return map;
        }

        private void BuildSpawns(StageLayout layout, BiomeConfig biome, StageBuildResult result)
        {
            var spawnsRoot = new GameObject("Spawns").transform;
            spawnsRoot.SetParent(Root, false);

            foreach (var spawn in layout.Spawns)
            {
                var local = new Vector3(spawn.Position.x, spawn.Position.y, 0f);
                var world = Root.TransformPoint(local);
                switch (spawn.Kind)
                {
                    case SpawnKind.PlayerStart:
                        result.PlayerStart = world;
                        continue;
                    case SpawnKind.Portal:
                        result.PortalPosition = world;
                        if (prefabs.portal == null)
                        {
                            PlacePortalPlaceholder(biome, spawnsRoot, local);
                            break;
                        }
                        var portal = Place(prefabs.portal, spawnsRoot, local, "Portal").GetComponent<Portal>();
                        if (portal != null)
                        {
                            // Ải Boss dùng Portal_Boss cho cả hai trạng thái (art chỉ có một ảnh).
                            var isBoss = layout.StageType == Poinpy.Core.StageType.Boss && biome.portalBoss != null;
                            portal.Configure(isBoss ? biome.portalBoss : biome.portalIdle, isBoss ? biome.portalBoss : biome.portalActive);
                        }
                        break;
                    case SpawnKind.Checkpoint:
                        result.Checkpoints.Add(world);
                        Place(prefabs.checkpoint, spawnsRoot, local, "Checkpoint");
                        break;
                    case SpawnKind.Fruit:
                        Place(prefabs.FruitOf(spawn.Fruit), spawnsRoot, local, "Fruit");
                        break;
                    case SpawnKind.Coin:
                        Place(prefabs.fruitCoin, spawnsRoot, local, "Coin");
                        break;
                    case SpawnKind.Enemy:
                        Place(Pick(biome.enemyPrefabs, spawn), spawnsRoot, local, "Enemy");
                        break;
                    case SpawnKind.StaticHazard:
                        Place(Pick(biome.staticHazardPrefabs, spawn), spawnsRoot, local, "StaticHazard");
                        break;
                    case SpawnKind.TutorialZone:
                        TutorialZone.Create(spawnsRoot, local, spawn.Tag, spawn.Travel);
                        break;
                    case SpawnKind.MovingHazard:
                        var moving = Place(Pick(biome.movingHazardPrefabs, spawn), spawnsRoot, local, "MovingHazard");
                        if (moving != null)
                        {
                            var mover = moving.GetComponent<MovingHazard>();
                            if (mover != null) mover.Configure(new Vector2(spawn.Travel.x, spawn.Travel.y), PhaseOf(spawn));
                        }
                        break;
                }
            }
        }

        /// <summary>Chọn prefab theo toạ độ ô (xác định, không dùng random mới → cùng layout cho cùng kết quả).</summary>
        private static GameObject Pick(GameObject[] options, LayoutSpawn spawn)
        {
            if (options == null || options.Length == 0) return null;
            if (spawn.Tag > 0) return options[(spawn.Tag - 1) % options.Length];
            var index = ((spawn.Cell.x * 31 + spawn.Cell.y) % options.Length + options.Length) % options.Length;
            return options[index];
        }

        /// <summary>Lệch pha 0–1 theo toạ độ ô (xác định) để các chướng ngại không đi cùng nhịp.</summary>
        private static float PhaseOf(LayoutSpawn spawn) =>
            (((spawn.Cell.x * 7 + spawn.Cell.y * 13) % 8 + 8) % 8) / 8f;

        private GameObject Place(GameObject prefab, Transform parent, Vector3 localPosition, string label)
        {
            if (prefab == null) return null;
            var go = Instantiate(prefab, parent);
            go.name = label;
            go.transform.localPosition = localPosition;
            return go;
        }

        private static void PlacePortalPlaceholder(BiomeConfig biome, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject("Portal (placeholder)");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = Vector3.one * 0.8f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = biome.portalIdle;
            sr.sortingOrder = 4;
        }

        // ---------- Parallax ----------

        private void BuildParallax(StageLayout layout, BiomeConfig biome, float offsetY)
        {
            var height = layout.TotalHeight + offsetY;
            BuildParallaxLayer("BG_Far", Themed(biome, biome.parallaxFar), 0.8f, -100, 2f, biome.parallaxFarTint, 6f, height);
            BuildParallaxLayer("BG_Near", Themed(biome, biome.parallaxNear), 0.4f, -50, 1.5f, biome.parallaxNearTint, 7f, height);
        }

        /// <summary>Lớp nền dịch theo camera × factor nên phải phủ tới (1 − factor) × chiều cao ải.</summary>
        private void BuildParallaxLayer(string name, Sprite[] sprites, float factor, int sortingOrder, float scale,
            Color tint, float step, float height)
        {
            if (sprites == null || sprites.Length == 0) return;
            var layer = new GameObject(name);
            layer.transform.SetParent(Root, false);
            layer.transform.position = Vector3.zero;
            layer.AddComponent<ParallaxLayer>().SetFactor(factor);

            var xs = new[] { -3.5f, 2.5f, -1f, 3.5f, -4f, 0.5f };
            var top = (1f - factor) * height + 22f;
            var i = 0;
            for (var y = -10f; y <= top; y += step, i++)
            {
                var go = new GameObject($"{name}_{i}");
                go.transform.SetParent(layer.transform, false);
                go.transform.position = new Vector3(xs[i % xs.Length], y, 0f);
                go.transform.localScale = Vector3.one * scale;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprites[i % sprites.Length];
                sr.color = tint;
                sr.sortingOrder = sortingOrder;
            }
        }
    }
}
