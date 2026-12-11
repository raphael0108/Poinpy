using System.Collections.Generic;
using Cinemachine;
using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Editor.Setup;
using Poinpy.Gameplay;
using Poinpy.Run;
using Poinpy.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Game Scene</c>: dựng <c>Game.unity</c> (ghi đè scene cũ) chỉ gồm hệ thống – camera, player, KillZone,
    /// <see cref="StageBuilder"/>, <see cref="RunDirector"/>, UI. Màn chơi KHÔNG nằm trong scene: <see cref="RunDirector"/> sinh từng ải
    /// bằng chunk lúc chạy. Sau khi dựng, builder sinh thử 4 loại ải Khu Vườn bằng <see cref="StageBuilder"/>
    /// để kiểm tra (validator + tilemap + item), rồi xoá ải thử khỏi scene.
    /// </summary>
    public static class GameSceneBuilder
    {
        internal static readonly Color SkyColor = new Color(0.62f, 0.85f, 0.98f);

        private const int WallLeftX = -6;
        private const int WallRightX = 5;
        private const float CameraBoundsHalfWidth = StageFraming.HalfWidth; // RunDirector đặt lại theo từng ải
        private const float InitialBoundsBottom = -6f;
        private const float InitialBoundsTop = 66f;
        private const float KillZoneY = -6f;
        private const int ValidationSeed = 123;
        internal static readonly Vector3 PlayerStart = new Vector3(-3f, 0f, 0f);

        [MenuItem("Poinpy/Build/Game Scene", priority = 21)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var path = SceneLoader.GetScenePath(SceneId.Game);
            if (!EditorUtility.DisplayDialog("Poinpy – Build Game Scene",
                    $"Sẽ ghi đè {path} (scene hệ thống + RunDirector; ải sinh lúc chạy).", "Ghi đè", "Huỷ"))
                return;

            Build();
            Debug.Log($"[Poinpy] Đã dựng {path}. Mở scene và bấm Play.");
        }

        public static void Build()
        {
            LayerSetup.Configure();
            if (!GameplayPrefabBuilder.AllExist()) GameplayPrefabBuilder.BuildAll();

            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            var pool = AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);
            if (catalog == null || pool == null || pool.chunks.Count == 0)
            {
                Debug.LogError("[GameSceneBuilder] Thiếu BiomeCatalog hoặc ChunkPool: chạy Poinpy/Build/Run Data, Poinpy/Build/Starter Chunks " +
                               "và Poinpy/Chunks/Bake Chunks trước. Không ghi đè Game.unity.");
                return;
            }

            AnimationGenerator.EnsureFolder(SceneLoader.ScenesFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene(Single) dọn asset không còn tham chiếu (ScriptableObject đã nạp bị huỷ) → nạp lại sau khi tạo scene.
            balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            pool = AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);

            var contextGo = new GameObject("GameContext");
            var gameContext = contextGo.AddComponent<GameContext>();
            EditorSerialized.Set(gameContext, "balance", balance);
            var skinCatalog = AssetDatabase.LoadAssetAtPath<Poinpy.Meta.SkinCatalog>(Poinpy.Meta.SkinCatalog.AssetPath);
            if (skinCatalog != null) EditorSerialized.Set(gameContext, "skinCatalog", skinCatalog);

            var cam = ProjectSetupMenu.CreateCamera(SkyColor, CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, 1080f / 1920f));
            cam.gameObject.AddComponent<CinemachineBrain>();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.PlayerPrefab));
            player.transform.position = PlayerStart;

            var vcam = BuildVirtualCamera(player.transform, balance, out var confiner, out var bounds);
            var killZone = BuildKillZone();
            var builder = BuildSystems(player, cam, vcam, confiner, bounds, killZone, catalog, pool);
            GameUiBuilder.AddToActiveScene();

            var ok = ValidatePlayerCollider(player);
            ok &= ValidateLevelWidth(balance);
            ok &= ValidateReferencesAssigned();
            ok &= ValidateGeneratedStages(builder, balance, catalog, pool);
            EditorSceneManager.SaveScene(scene, SceneLoader.GetScenePath(SceneId.Game));
            if (ok) Debug.Log("[GameSceneBuilder] Kiểm tra tự động: tất cả OK.");
            else Debug.LogError("[GameSceneBuilder] Scene đã lưu nhưng KIỂM TRA TỰ ĐỘNG THẤT BẠI – xem lỗi đỏ phía trên.");
        }

        private static bool ValidateLevelWidth(GameBalance balance)
        {
            var width = WallRightX + 1 - WallLeftX;
            var ok = true;
            if (!Mathf.Approximately(balance.levelWidth, width))
            {
                Debug.LogError($"[GameSceneBuilder] GameBalance.levelWidth = {balance.levelWidth} nhưng màn chơi (2 tường) rộng {width} – sửa GameBalance.asset.");
                ok = false;
            }
            if (balance.chunkWidthCells != width - 2)
            {
                Debug.LogError($"[GameSceneBuilder] GameBalance.chunkWidthCells = {balance.chunkWidthCells} nhưng lòng màn rộng {width - 2} ô.");
                ok = false;
            }
            return ok;
        }

        /// <summary>Mọi field object-reference của RunDirector/GameFlowController/HudView/GameCameraRig phải được gán (không missing lúc chạy).</summary>
        private static bool ValidateReferencesAssigned()
        {
            var ok = true;
            foreach (var behaviour in new Object[]
                     {
                         Object.FindObjectOfType<RunDirector>(), Object.FindObjectOfType<GameFlowController>(),
                         Object.FindObjectOfType<SpeedRushClock>(), Object.FindObjectOfType<FallDeathLine>(),
                         Object.FindObjectOfType<HudView>(), Object.FindObjectOfType<HeightProgressBar>(),
                         Object.FindObjectOfType<RunCompletePanel>(true), Object.FindObjectOfType<ScreenFader>(),
                     })
            {
                if (behaviour == null)
                {
                    Debug.LogError("[GameSceneBuilder] Thiếu RunDirector / GameFlowController / SpeedRushClock / FallDeathLine / HudView / HeightProgressBar / RunCompletePanel / ScreenFader trong scene.");
                    ok = false;
                    continue;
                }
                var prop = new SerializedObject(behaviour).GetIterator();
                for (var enter = true; prop.NextVisible(enter); enter = false)
                {
                    if (prop.propertyType != SerializedPropertyType.ObjectReference || prop.name == "m_Script") continue;
                    if (prop.objectReferenceValue != null) continue;
                    Debug.LogError($"[GameSceneBuilder] {behaviour.GetType().Name}.{prop.name} chưa được gán.", behaviour);
                    ok = false;
                }
            }
            return ok;
        }

        /// <summary>Sinh thử 4 loại ải Khu Vườn bằng đúng pipeline runtime rồi dọn đi: validator, collider tilemap, item không chồng đất.</summary>
        private static bool ValidateGeneratedStages(StageBuilder builder, GameBalance balance, BiomeCatalog catalog, ChunkPool pool)
        {
            var ok = true;
            var biome = catalog.Get(0);
            foreach (var type in (StageType[])System.Enum.GetValues(typeof(StageType)))
            {
                var rules = GenerationRules.FromBalance(balance, type);
                rules.EnemyBehaviors = biome.EnemyBehaviors();
                var layout = StageGenerator.Generate(pool.chunks, type, 0, rules, ValidationSeed);
                if (layout.Errors.Count > 0)
                {
                    Debug.LogError($"[GameSceneBuilder] Sinh ải {type} thất bại: {string.Join("; ", layout.Errors)}");
                    ok = false;
                    continue;
                }
                foreach (var error in StageLayoutValidator.Validate(layout, rules))
                {
                    Debug.LogError($"[GameSceneBuilder] Ải {type}: {error}");
                    ok = false;
                }

                builder.Build(layout, biome);
                var ground = builder.Root.Find("Grid/Ground").GetComponent<Tilemap>();
                var walls = builder.Root.Find("Grid/Walls").GetComponent<Tilemap>();
                ok &= ValidateTilemapColliders(new[] { ground, walls });
                ok &= ValidateGroundIsOneWay(ground);
                ok &= ValidateItemsClearOfGround(ground, walls);
                builder.Clear();
            }
            return ok;
        }

        private static bool ValidateGroundIsOneWay(Tilemap ground)
        {
            var effector = ground.GetComponent<PlatformEffector2D>();
            var composite = ground.GetComponent<CompositeCollider2D>();
            if (effector != null && effector.useOneWay && composite != null && composite.usedByEffector
                && ground.gameObject.layer == LayerSetup.LayerOf(LayerSetup.Ground)) return true;
            Debug.LogError("[GameSceneBuilder] Tilemap 'Ground' phải ở layer Ground, có PlatformEffector2D (useOneWay) và CompositeCollider2D.usedByEffector.", ground);
            return false;
        }

        /// <summary>Quả, coin, quái, checkpoint: collider không được chồng lên ô Ground/Wall; quả/coin phải là trigger tĩnh.</summary>
        private static bool ValidateItemsClearOfGround(Tilemap ground, Tilemap walls)
        {
            var ok = true;
            var count = 0;
            foreach (var col in Object.FindObjectsOfType<Collider2D>())
            {
                var go = col.gameObject;
                var isPickup = go.GetComponent<FruitPickup>() != null || go.GetComponent<CoinPickup>() != null;
                var isOther = go.GetComponent<EnemyBase>() != null || go.GetComponent<Checkpoint>() != null;
                if (!isPickup && !isOther) continue;
                count++;

                if (isPickup)
                {
                    var body = go.GetComponent<Rigidbody2D>();
                    if (!col.isTrigger || (body != null && body.bodyType == RigidbodyType2D.Dynamic))
                    {
                        ok = false;
                        Debug.LogError($"[GameSceneBuilder] {go.name} phải là trigger, không Rigidbody2D động.", go);
                    }
                }

                var rect = ColliderWorldRect(col);
                foreach (var map in new[] { ground, walls })
                {
                    var cell = FirstSolidCellIn(map, rect);
                    if (cell == null) continue;
                    ok = false;
                    Debug.LogError($"[GameSceneBuilder] {go.name} tại {go.transform.position} chồng lên ô {map.name} {cell.Value}.", go);
                }
            }
            if (ok) Debug.Log($"[GameSceneBuilder] {count} item/quái/checkpoint không chồng lên Ground/Walls.");
            return ok;
        }

        /// <summary>Collider player không trigger, đáy collider trùng đáy pixel đặc frame Idle.</summary>
        private static bool ValidatePlayerCollider(GameObject player)
        {
            var col = player.GetComponent<CapsuleCollider2D>();
            var expected = GameplayPrefabBuilder.PlayerBodyRect();
            var feetY = player.transform.position.y + expected.yMin;
            if (col == null || col.isTrigger)
            {
                Debug.LogError("[GameSceneBuilder] Player phải có CapsuleCollider2D không trigger.", player);
                return false;
            }
            var rect = ColliderWorldRect(col);
            const float tolerance = 0.01f;
            if (Mathf.Abs(rect.yMin - feetY) > tolerance || Mathf.Abs(rect.center.x - (player.transform.position.x + expected.center.x)) > tolerance)
            {
                Debug.LogError($"[GameSceneBuilder] Collider player lệch chân: đáy {rect.yMin:0.###} (cần {feetY:0.###}), tâm x {rect.center.x:0.###}.", player);
                return false;
            }
            Debug.Log($"[GameSceneBuilder] Collider player: size {col.size}, offset {col.offset}, đáy khớp chân (y={feetY:0.###}).");
            return true;
        }

        /// <summary>Hình chữ nhật thế giới của collider tính từ offset/size (không phụ thuộc physics world lúc edit).</summary>
        private static Rect ColliderWorldRect(Collider2D col)
        {
            var t = col.transform;
            var scale = new Vector2(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y));
            Vector2 size;
            switch (col)
            {
                case CircleCollider2D c: size = Vector2.one * (c.radius * 2f); scale = Vector2.one * Mathf.Max(scale.x, scale.y); break;
                case BoxCollider2D b: size = b.size; break;
                case CapsuleCollider2D cap: size = cap.size; break;
                default: return new Rect(col.bounds.min, col.bounds.size);
            }
            var center = (Vector2)t.TransformPoint(col.offset);
            var worldSize = Vector2.Scale(size, scale);
            return new Rect(center - worldSize * 0.5f, worldSize);
        }

        /// <summary>Ô đặc đầu tiên mà <paramref name="rect"/> (toạ độ thế giới) chạm; đổi sang toạ độ ô qua tilemap vì StageRoot bị dịch.</summary>
        private static Vector3Int? FirstSolidCellIn(Tilemap map, Rect rect)
        {
            const float eps = 0.001f;
            var min = map.WorldToCell(new Vector3(rect.xMin + eps, rect.yMin + eps, 0f));
            var max = map.WorldToCell(new Vector3(rect.xMax - eps, rect.yMax - eps, 0f));
            for (var x = min.x; x <= max.x; x++)
            for (var y = min.y; y <= max.y; y++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (map.HasTile(cell)) return cell;
            }
            return null;
        }

        private static int CountTiles(Tilemap map)
        {
            var count = 0;
            foreach (var pos in map.cellBounds.allPositionsWithin)
                if (map.HasTile(pos)) count++;
            return count;
        }

        /// <returns>false nếu có tilemap có ô nhưng CompositeCollider2D.shapeCount = 0 (đã log lỗi đỏ).</returns>
        private static bool ValidateTilemapColliders(IEnumerable<Tilemap> tilemaps)
        {
            var ok = true;
            foreach (var map in tilemaps)
            {
                var tileCollider = map.GetComponent<TilemapCollider2D>();
                var composite = map.GetComponent<CompositeCollider2D>();
                var tiles = CountTiles(map);
                if (composite == null || composite.shapeCount <= 0)
                {
                    ok = false;
                    Debug.LogError($"[GameSceneBuilder] Tilemap '{map.name}': {tiles} ô nhưng CompositeCollider2D.shapeCount = " +
                                   $"{(composite != null ? composite.shapeCount : -1)} (TilemapCollider2D.shapeCount = {tileCollider.shapeCount}). " +
                                   "Kiểm tra Tile.colliderType (phải Grid/Sprite) và physics shape của sprite.", map);
                }
                else
                {
                    Debug.Log($"[GameSceneBuilder] Tilemap '{map.name}': {tiles} ô, composite {composite.pathCount} path / {composite.shapeCount} shape, bounds {composite.bounds.size}.");
                }
            }
            return ok;
        }

        // ---------- Camera ----------

        internal static CinemachineVirtualCamera BuildVirtualCamera(Transform target, GameBalance balance,
            out CinemachineConfiner2D confiner, out PolygonCollider2D bounds)
        {
            var go = new GameObject("VCam");
            go.transform.position = new Vector3(0f, 3f, -10f);
            var vcam = go.AddComponent<CinemachineVirtualCamera>();
            vcam.Follow = target;
            vcam.m_Lens.Orthographic = true;
            vcam.m_Lens.OrthographicSize = CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, 1080f / 1920f);

            var framing = vcam.AddCinemachineComponent<CinemachineFramingTransposer>();
            framing.m_ScreenX = 0.5f;
            framing.m_ScreenY = 0.62f;
            framing.m_DeadZoneWidth = 0.2f;
            framing.m_DeadZoneHeight = 0.08f;
            framing.m_XDamping = 0.6f;
            framing.m_YDamping = 0.6f;

            var boundsGo = new GameObject("CameraBounds") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            var poly = boundsGo.AddComponent<PolygonCollider2D>();
            poly.isTrigger = true;
            poly.points = new[]
            {
                new Vector2(-CameraBoundsHalfWidth, InitialBoundsBottom), new Vector2(CameraBoundsHalfWidth, InitialBoundsBottom),
                new Vector2(CameraBoundsHalfWidth, InitialBoundsTop), new Vector2(-CameraBoundsHalfWidth, InitialBoundsTop),
            };
            confiner = go.AddComponent<CinemachineConfiner2D>();
            bounds = poly;
            confiner.m_BoundingShape2D = poly;
            confiner.m_Damping = 0f;
            return vcam;
        }

        // ---------- Đối tượng ----------

        internal static Transform BuildKillZone()
        {
            var go = new GameObject("KillZone") { layer = LayerSetup.LayerOf(LayerSetup.Hazard) };
            go.transform.position = new Vector3(0f, KillZoneY, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(14f, 2f);
            go.AddComponent<KillZone>();
            return go.transform;
        }

        // ---------- Hệ thống ----------

        private static StageBuilder BuildSystems(GameObject player, Camera cam, CinemachineVirtualCamera vcam, CinemachineConfiner2D confiner,
            PolygonCollider2D bounds, Transform killZone, BiomeCatalog catalog, ChunkPool pool)
        {
            var systems = new GameObject("Systems");

            var startPoint = new GameObject("StartPoint");
            startPoint.transform.SetParent(systems.transform, false);
            startPoint.transform.position = PlayerStart;

            var respawn = systems.AddComponent<RespawnService>();
            EditorSerialized.Set(respawn, "startPoint", startPoint.transform);

            var session = systems.AddComponent<StageSession>();
            EditorSerialized.Set(session, "player", player.transform);

            var rig = systems.AddComponent<GameCameraRig>();
            EditorSerialized.Set(rig, "vcam", vcam);
            EditorSerialized.Set(rig, "target", player.transform);
            EditorSerialized.SetFloat(rig, "levelCenterX", (WallLeftX + WallRightX + 1) * 0.5f);

            var stageGo = new GameObject("StageBuilder");
            var builder = stageGo.AddComponent<StageBuilder>();
            builder.Configure(GameplayPrefabBuilder.LoadStagePrefabs(),
                AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(GameplayPrefabBuilder.WallMaterial));
            EditorUtility.SetDirty(builder);

            var director = systems.AddComponent<RunDirector>();
            EditorSerialized.Set(director, "builder", builder);
            EditorSerialized.Set(director, "chunkPool", pool);
            EditorSerialized.Set(director, "catalog", catalog);
            EditorSerialized.Set(director, "life", player.GetComponent<PlayerLife>());
            EditorSerialized.Set(director, "launcher", player.GetComponent<PlayerLauncher>());
            EditorSerialized.Set(director, "respawn", respawn);
            EditorSerialized.Set(director, "session", session);
            EditorSerialized.Set(director, "cameraRig", rig);
            EditorSerialized.Set(director, "confiner", confiner);
            EditorSerialized.Set(director, "cameraBounds", bounds);
            EditorSerialized.Set(director, "killZone", killZone);

            var clock = systems.AddComponent<SpeedRushClock>();
            EditorSerialized.Set(clock, "life", player.GetComponent<PlayerLife>());
            EditorSerialized.Set(clock, "director", director);

            var fall = systems.AddComponent<FallDeathLine>();
            EditorSerialized.Set(fall, "life", player.GetComponent<PlayerLife>());
            EditorSerialized.Set(fall, "director", director);
            EditorSerialized.Set(fall, "viewCamera", cam);
            // fader do GameUiBuilder gán (Canvas được dựng sau).
            return builder;
        }
    }
}
