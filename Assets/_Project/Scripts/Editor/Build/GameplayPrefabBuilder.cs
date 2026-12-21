using System;
using System.IO;
using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Editor.Setup;
using Poinpy.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Editor.Build
{
    public static class GameplayPrefabBuilder
    {
        public const string PrefabDir = "Assets/_Project/Prefabs/Gameplay";
        public const string TileDir = "Assets/_Project/Data/Tiles/Garden";
        public const string WallMaterial = "Assets/_Project/Data/Physics/Wall.physicsMaterial2D";
        public const string BaseSkin = "Classic_Cat";
        public static readonly string PlayerPrefab = PlayerPrefabPath(BaseSkin);
        public const string FruitCoinPrefab = PrefabDir + "/FruitCoin.prefab";
        public const string SlimePrefab = PrefabDir + "/Slime.prefab";
        public const string KingSlimePrefab = PrefabDir + "/Boss_King_Slime.prefab";
        public static readonly string[] BossNames = { "King_Slime", "Bat_King", "Lava_Golem" };
        public static string BossPrefab(string bossId) => $"{PrefabDir}/Boss_{bossId}.prefab";
        public const string CheckpointPrefab = PrefabDir + "/Checkpoint.prefab";
        public const string PortalPrefab = PrefabDir + "/Portal.prefab";
        public static readonly string[] HazardBiomes = { "Garden", "Ice", "Lava" };
        public static string HazardPrefab(string biome, bool moving) => $"{PrefabDir}/{(moving ? "MovingHazard" : "Hazard")}_{biome}.prefab";

        public const string TileGroundTop = TileDir + "/Tile_Garden_GroundTop.asset";
        public const string TileGroundFill = TileDir + "/Tile_Garden_GroundFill.asset";
        public const string TilePlatformTop = TileDir + "/Tile_Garden_PlatformTop.asset";
        public const string TileWall = TileDir + "/Tile_Garden_Wall.asset";

        private const float FruitScale = 0.7f;
        private const float CoinScale = 1.8f;
        private const float CheckpointScale = 0.6f;
        private const float PortalScale = 0.8f;
        private const float PortalTriggerShrink = 0.7f;
        private const float SlimeMass = 5f;
        private const float BossTargetWidth = 3f;
        private const float EnemyColliderShrink = 0.85f;
        private const float HazardTriggerShrink = 0.75f;
        private const float MovingLavaScale = 0.6f;

        public static string FruitPrefab(FruitType type) => $"{PrefabDir}/Fruit_{type}.prefab";

        public static string PlayerPrefabPath(string skinId) => $"{PrefabDir}/Player_{skinId.Replace("_", "")}.prefab";

        public static Sprite IdleSprite(string skinId)
        {
            var dir = $"{ArtPaths.StripsRoot}/Player/{skinId}";
            var files = Directory.Exists(dir) ? Directory.GetFiles(dir, $"PLR_{skinId}_Idle_Strip_*.png") : Array.Empty<string>();
            if (files.Length == 0) throw new InvalidOperationException($"Không thấy dải Idle của skin {skinId} trong {dir}.");
            return SpriteRoles.RequireStrip($"Player/{skinId}/{Path.GetFileName(files[0])}")[0];
        }

        public static Sprite[] IdleFrames(string skinId)
        {
            var dir = $"{ArtPaths.StripsRoot}/Player/{skinId}";
            var files = Directory.Exists(dir) ? Directory.GetFiles(dir, $"PLR_{skinId}_Idle_Strip_*.png") : Array.Empty<string>();
            if (files.Length == 0) throw new InvalidOperationException($"Không thấy dải Idle của skin {skinId} trong {dir}.");
            return SpriteRoles.RequireStrip($"Player/{skinId}/{Path.GetFileName(files[0])}");
        }

        public static Rect PlayerBodyRect() => OpaqueBounds.ComputeLocalRect(IdleSprite(BaseSkin));

        public static Run.StagePrefabs LoadStagePrefabs() => new Run.StagePrefabs
        {
            fruits = Array.ConvertAll((FruitType[])Enum.GetValues(typeof(FruitType)),
                t => AssetDatabase.LoadAssetAtPath<GameObject>(FruitPrefab(t))),
            fruitCoin = AssetDatabase.LoadAssetAtPath<GameObject>(FruitCoinPrefab),
            checkpoint = AssetDatabase.LoadAssetAtPath<GameObject>(CheckpointPrefab),
            portal = AssetDatabase.LoadAssetAtPath<GameObject>(PortalPrefab),
        };

        [MenuItem("Poinpy/Build/Gameplay Prefabs", priority = 20)]
        private static void Menu()
        {
            BuildAll();
            EditorUtility.DisplayDialog("Poinpy", $"Đã tạo prefab trong {PrefabDir}\nvà tile trong {TileDir}.", "OK");
        }

        public static void BuildAllBatch() => BuildAll();

        public static bool AllExist() =>
            File.Exists(WallMaterial) && File.Exists(PlayerPrefab) && File.Exists(FruitCoinPrefab) && File.Exists(SlimePrefab) && EnemyPrefabsExist() && Array.TrueForAll(BossNames, n => File.Exists(BossPrefab(n)))
            && File.Exists(CheckpointPrefab) && File.Exists(PortalPrefab) && HazardPrefabsExist() && File.Exists(TileGroundTop) && File.Exists(TileWall)
            && Array.TrueForAll((FruitType[])Enum.GetValues(typeof(FruitType)), t => File.Exists(FruitPrefab(t)));

        private static bool HazardPrefabsExist()
        {
            foreach (var biome in HazardBiomes)
                if (!File.Exists(HazardPrefab(biome, false)) || !File.Exists(HazardPrefab(biome, true))) return false;
            return true;
        }

        public static void BuildAll()
        {
            LayerSetup.Configure();
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            var roles = SpriteRoles.LoadPaths();

            AnimationGenerator.EnsureFolder(PrefabDir);
            AnimationGenerator.EnsureFolder(TileDir);
            EnsureAnimationControllers();

            BuildWallMaterial();
            BuildTiles(roles);
            var body = PlayerBodyRect();
            Debug.Log($"[GameplayPrefabBuilder] Collider player từ pixel đặc Idle {BaseSkin}: size {body.size}, đáy y={body.yMin:0.###}, tâm {body.center}.");
            foreach (var skin in balance.skinRarities)
            {
                if (skin == null || string.IsNullOrEmpty(skin.skinId)) continue;
                if (!File.Exists(AnimationGenerator.Player.OverridePath(skin.skinId)))
                {
                    Debug.LogWarning($"[GameplayPrefabBuilder] Bỏ qua skin {skin.skinId}: chưa có override controller.");
                    continue;
                }
                BuildPlayer(balance, skin.skinId, body);
            }
            foreach (FruitType type in Enum.GetValues(typeof(FruitType))) BuildFruit(type, roles);
            BuildCoin();
            BuildEnemies();
            foreach (var boss in BossNames) BuildBoss(boss);
            BuildCheckpoint(roles);
            BuildPortal(roles);
            BuildHazards(roles);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Poinpy] Đã build gameplay prefab + tile ({PrefabDir}, {TileDir}).");
        }

        private static void EnsureAnimationControllers()
        {
            if (File.Exists(AnimationGenerator.Player.OverridePath("Classic_Cat"))
                && File.Exists(AnimationGenerator.Enemy.OverridePath("Slime"))) return;
            Debug.Log("[GameplayPrefabBuilder] Chưa có override controller – chạy Generate Animations.");
            AnimationGenerator.GenerateAll();
        }

        public static PhysicsMaterial2D BuildWallMaterial()
        {
            AnimationGenerator.EnsureFolder(Path.GetDirectoryName(WallMaterial));
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(WallMaterial);
            if (mat == null)
            {
                mat = new PhysicsMaterial2D("Wall") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(mat, WallMaterial);
            }
            else
            {
                mat.friction = 0f;
                mat.bounciness = 0f;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static void BuildTiles(System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            SaveTile(TileGroundTop, SpriteRoles.RequireAt(roles, "Tile_Garden_GroundTop"));
            SaveTile(TileGroundFill, SpriteRoles.RequireAt(roles, "Tile_Garden_GroundFill"));
            SaveTile(TilePlatformTop, SpriteRoles.RequireAt(roles, "Tile_Garden_PlatformTop"));
            SaveTile(TileWall, SpriteRoles.RequireAt(roles, "Tile_Garden_Wall"));
        }

        private static void SaveTile(string path, Sprite sprite)
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            var isNew = tile == null;
            if (isNew) tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.Grid;
            if (isNew) AssetDatabase.CreateAsset(tile, path);
            else EditorUtility.SetDirty(tile);
        }

        private static void BuildPlayer(GameBalance balance, string skinId, Rect body)
        {
            var root = new GameObject("Player") { layer = LayerSetup.LayerOf(LayerSetup.Player) };
            try
            {
                var rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = balance.playerGravityScale;
                rb.mass = balance.playerMass;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.freezeRotation = true;

                var collider = root.AddComponent<CapsuleCollider2D>();
                collider.isTrigger = false;
                collider.direction = body.height >= body.width ? CapsuleDirection2D.Vertical : CapsuleDirection2D.Horizontal;
                collider.size = body.size;
                collider.offset = body.center;

                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = IdleSprite(skinId);
                sr.sortingOrder = 10;
                var animator = visual.AddComponent<Animator>();
                animator.runtimeAnimatorController =
                    AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimationGenerator.Player.OverridePath(skinId));

                var aim = BuildAimView(root.transform);

                var mask = LayerSetup.MaskOf(LayerSetup.Ground);
                var sensor = root.AddComponent<PlayerGroundSensor>();
                EditorSerialized.SetMask(sensor, "groundMask", mask);
                EditorSerialized.Set(sensor, "bodyCollider", collider);

                var life = root.AddComponent<PlayerLife>();
                EditorSerialized.Set(life, "spriteRenderer", sr);

                root.AddComponent<PlayerDive>();

                var launcher = root.AddComponent<PlayerLauncher>();
                EditorSerialized.Set(launcher, "aimView", aim);
                EditorSerialized.Set(launcher, "bodyCollider", collider);

                var anim = root.AddComponent<PlayerAnimator>();
                EditorSerialized.Set(anim, "animator", animator);
                EditorSerialized.Set(anim, "spriteRenderer", sr);

                root.AddComponent<PlayerStomp>();

                var wallBounce = root.AddComponent<PlayerWallBounce>();
                EditorSerialized.SetMask(wallBounce, "wallMask", LayerSetup.MaskOf(LayerSetup.Wall));

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath(skinId));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static AimTrajectoryView BuildAimView(Transform parent)
        {
            var go = new GameObject("Aim");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<AimTrajectoryView>();
            EditorSerialized.Set(view, "trajectory", CreateLine(go.transform, "Trajectory", 0.12f));
            EditorSerialized.Set(view, "rangeCircle", CreateLine(go.transform, "RangeCircle", 0.05f));
            EditorSerialized.Set(view, "dragLine", CreateLine(go.transform, "DragLine", 0.08f));
            return view;
        }

        private static LineRenderer CreateLine(Transform parent, string name, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.numCapVertices = 4;
            line.sortingOrder = 100;
            line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            line.enabled = false;
            return line;
        }

        private static void BuildFruit(FruitType type, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var sprite = SpriteRoles.RequireAt(roles, $"Fruit_{type}");
            var root = new GameObject($"Fruit_{type}") { layer = LayerSetup.LayerOf(LayerSetup.Pickup) };
            try
            {
                root.transform.localScale = Vector3.one * FruitScale;
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = 5;
                AddTriggerCircle(root, sprite);
                var pickup = root.AddComponent<FruitPickup>();
                EditorSerialized.SetEnum(pickup, "type", (int)type);
                PrefabUtility.SaveAsPrefabAsset(root, FruitPrefab(type));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildCoin()
        {
            var frames = SpriteRoles.RequireStrip("HUD/Coin/HUD_Coin_Spin_Strip_5f_48px.png");
            var root = new GameObject("FruitCoin") { layer = LayerSetup.LayerOf(LayerSetup.Pickup) };
            try
            {
                root.transform.localScale = Vector3.one * CoinScale;
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = frames[0];
                sr.sortingOrder = 5;
                AddTriggerCircle(root, frames[0]);
                var flip = root.AddComponent<SpriteFlipbook>();
                EditorSerialized.SetSprites(flip, "sprites", frames);
                root.AddComponent<CoinPickup>();
                PrefabUtility.SaveAsPrefabAsset(root, FruitCoinPrefab);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void AddTriggerCircle(GameObject go, Sprite sprite)
        {
            var c = go.AddComponent<CircleCollider2D>();
            c.isTrigger = true;
            c.radius = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y) * 0.5f * 0.9f;
            c.offset = sprite.bounds.center;
        }

        public static readonly EnemySpec[] Enemies =
        {
            new EnemySpec("Slime", EnemyBehavior.Patrol, Color.white),
            new EnemySpec("Snail", EnemyBehavior.Patrol, Color.white),
            new EnemySpec("Flower", EnemyBehavior.Stationary, Color.white),
            new EnemySpec("Bat", EnemyBehavior.Flyer, Color.white),
            new EnemySpec("Ghost", EnemyBehavior.Flyer, Color.white),
            new EnemySpec("Bird", EnemyBehavior.Flyer, Color.white),
            new EnemySpec("Mushroom", EnemyBehavior.Patrol, new Color(1f, 0.55f, 0.5f, 1f)),
            new EnemySpec("Cactus", EnemyBehavior.Patrol, Color.white),
        };

        public readonly struct EnemySpec
        {
            public readonly string Name;
            public readonly EnemyBehavior Behavior;
            public readonly Color Tint;

            public EnemySpec(string name, EnemyBehavior behavior, Color tint)
            {
                Name = name;
                Behavior = behavior;
                Tint = tint;
            }

            public bool Flying => Behavior == EnemyBehavior.Flyer;

            public string PrefabPath => $"{PrefabDir}/{Name}.prefab";
        }

        public static string EnemyPrefabPath(string name) => $"{PrefabDir}/{name}.prefab";

        [MenuItem("Poinpy/Build/Apply Enemy Kind Ids", priority = 31)]
        public static void ApplyEnemyKindIds()
        {
            foreach (var spec in Enemies)
            {
                var root = PrefabUtility.LoadPrefabContents(spec.PrefabPath);
                try
                {
                    var enemy = root.GetComponent<EnemyBase>()
                                ?? throw new InvalidOperationException($"{spec.PrefabPath} thiếu EnemyBase.");
                    EditorSerialized.SetString(enemy, "kindId", spec.Name);
                    PrefabUtility.SaveAsPrefabAsset(root, spec.PrefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Poinpy] Đã ghi kindId cho prefab quái.");
        }

        private static bool EnemyPrefabsExist() => Array.TrueForAll(Enemies, e => File.Exists(e.PrefabPath)) && EnemyVariantBuilder.AllExist();

        private static void BuildEnemies()
        {
            if (!EnemyVariantBuilder.AllExist()) EnemyVariantBuilder.BuildBatch();
            foreach (var spec in Enemies) BuildEnemy(spec);
        }

        private static void BuildEnemy(EnemySpec spec)
        {
            var root = new GameObject(spec.Name) { layer = LayerSetup.LayerOf(LayerSetup.Enemy) };
            try
            {
                var rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = spec.Behavior == EnemyBehavior.Patrol ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;
                rb.mass = SlimeMass;
                rb.freezeRotation = true;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;

                var idleDir = $"{ArtPaths.StripsRoot}/Enemies/{spec.Name}";
                var idleFiles = Directory.Exists(idleDir) ? Directory.GetFiles(idleDir, $"ENM_{spec.Name}_Idle_Strip_*.png") : Array.Empty<string>();
                if (idleFiles.Length == 0) throw new InvalidOperationException($"Không thấy dải Idle của quái {spec.Name} trong {idleDir}.");
                var idle = SpriteRoles.RequireStrip($"Enemies/{spec.Name}/{Path.GetFileName(idleFiles[0])}")[0];

                var collider = root.AddComponent<CapsuleCollider2D>();
                collider.direction = CapsuleDirection2D.Horizontal;
                if (spec.Name == "Slime")
                {
                    collider.size = new Vector2(1.0f, 0.7f);
                    collider.offset = new Vector2(0f, 0.35f);
                }
                else
                {
                    var body = OpaqueBounds.ComputeLocalRect(idle);
                    var size = body.size * EnemyColliderShrink;
                    collider.size = size;
                    collider.offset = new Vector2(body.center.x, body.yMin + size.y * 0.5f);
                }

                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = EnemyVariantBuilder.IdleSprite(spec.Name);
                sr.color = spec.Tint;
                sr.sortingOrder = 8;
                var animator = visual.AddComponent<Animator>();
                animator.runtimeAnimatorController =
                    AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(EnemyVariantBuilder.OverridePath(spec.Name));

                EnemyBase enemy;
                switch (spec.Behavior)
                {
                    case EnemyBehavior.Flyer:
                        enemy = root.AddComponent<FlyingEnemy>();
                        if (spec.Name == "Bird") EditorSerialized.SetBool(enemy, "useBirdStats", true);
                        break;
                    case EnemyBehavior.Stationary:
                        enemy = root.AddComponent<StationaryEnemy>();
                        break;
                    default:
                        enemy = root.AddComponent<PatrolEnemy>();
                        break;
                }
                if (spec.Behavior != EnemyBehavior.Stationary) EditorSerialized.SetMask(enemy, "groundMask", LayerSetup.MaskOf(LayerSetup.Ground, LayerSetup.Wall));
                EditorSerialized.Set(enemy, "bodyCollider", collider);
                EditorSerialized.Set(enemy, "animator", animator);
                EditorSerialized.Set(enemy, "spriteRenderer", sr);
                EditorSerialized.SetString(enemy, "kindId", spec.Name);

                PrefabUtility.SaveAsPrefabAsset(root, spec.PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildBoss(string name)
        {
            var idleDir = $"{ArtPaths.StripsRoot}/Bosses/{name}";
            var idleFiles = Directory.Exists(idleDir) ? Directory.GetFiles(idleDir, $"BOSS_{name}_Idle_Strip_*.png") : Array.Empty<string>();
            if (idleFiles.Length == 0) throw new InvalidOperationException($"Không thấy dải Idle của boss {name} trong {idleDir}.");
            var idle = SpriteRoles.RequireStrip($"Bosses/{name}/{Path.GetFileName(idleFiles[0])}")[0];
            var opaque = OpaqueBounds.ComputeLocalRect(idle);
            var scale = BossTargetWidth / opaque.width;
            var size = opaque.size * scale;

            var root = new GameObject($"Boss_{name}") { layer = LayerSetup.LayerOf(LayerSetup.Enemy) };
            try
            {
                var rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;

                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = Vector3.one * scale;
                visual.transform.localPosition = new Vector3(-opaque.center.x * scale, -opaque.center.y * scale, 0f);
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = idle;
                sr.sortingOrder = 9;
                var animator = visual.AddComponent<Animator>();
                animator.runtimeAnimatorController =
                    AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimationGenerator.Boss.OverridePath(name));

                var body = root.AddComponent<BoxCollider2D>();
                body.size = size;
                body.offset = Vector2.zero;

                var boss = root.AddComponent<BossController>();
                EditorSerialized.Set(boss, "animator", animator);
                EditorSerialized.Set(boss, "spriteRenderer", sr);
                EditorSerialized.SetVector2(boss, "bodyExtents", size * 0.5f);
                var so = new SerializedObject(boss);
                var arr = so.FindProperty("colliders");
                arr.arraySize = 1;
                arr.GetArrayElementAtIndex(0).objectReferenceValue = body;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, BossPrefab(name));
                Debug.Log($"[GameplayPrefabBuilder] {name}: thân đặc {opaque.size}, scale {scale:0.###}, kích thước {size}.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildCheckpoint(System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var inactive = SpriteRoles.RequireAt(roles, "Checkpoint_Inactive");
            var active = SpriteRoles.RequireAt(roles, "Checkpoint_Active");
            var root = new GameObject("Checkpoint") { layer = LayerSetup.LayerOf(LayerSetup.Pickup) };
            try
            {
                root.transform.localScale = Vector3.one * CheckpointScale;
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = inactive;
                sr.sortingOrder = 4;

                var box = root.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                var size = active.bounds.size;
                box.size = new Vector2(size.x * 1.5f, size.y);
                box.offset = new Vector2(0f, size.y * 0.5f);

                var cp = root.AddComponent<Checkpoint>();
                EditorSerialized.Set(cp, "spriteRenderer", sr);
                EditorSerialized.Set(cp, "inactiveSprite", inactive);
                EditorSerialized.Set(cp, "activeSprite", active);

                PrefabUtility.SaveAsPrefabAsset(root, CheckpointPrefab);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildPortal(System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var idle = SpriteRoles.RequireAt(roles, "Portal_Garden_Idle");
            var active = SpriteRoles.RequireAt(roles, "Portal_Garden_Active");
            var root = new GameObject("Portal") { layer = LayerSetup.LayerOf(LayerSetup.Pickup) };
            try
            {
                var bounds = idle.bounds;
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = Vector3.one * PortalScale;
                visual.transform.localPosition = new Vector3(-bounds.center.x * PortalScale, -bounds.min.y * PortalScale, 0f);
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = idle;
                sr.sortingOrder = 4;

                var size = (Vector2)bounds.size * PortalScale;
                var box = root.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = size * PortalTriggerShrink;
                box.offset = new Vector2(0f, size.y * 0.5f);

                var portal = root.AddComponent<Portal>();
                EditorSerialized.Set(portal, "spriteRenderer", sr);
                EditorSerialized.Set(portal, "idleSprite", idle);
                EditorSerialized.Set(portal, "activeSprite", active);

                PrefabUtility.SaveAsPrefabAsset(root, PortalPrefab);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildHazards(System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            foreach (var biome in HazardBiomes)
            {
                var sprite = SpriteRoles.RequireAt(roles, $"Hazard_{biome}");
                var glow = biome == "Garden" ? HazardGlowBuilder.EnsureGardenGlow() : null;
                BuildHazard(HazardPrefab(biome, false), $"Hazard_{biome}", sprite, 1f, moving: false, glow);
                var movingSprite = biome == "Lava" ? SpriteRoles.RequireAt(roles, "HazardMoving_Lava") : sprite;
                BuildHazard(HazardPrefab(biome, true), $"MovingHazard_{biome}", movingSprite, biome == "Lava" ? MovingLavaScale : 1f, moving: true, glow);
            }
        }

        private static void BuildHazard(string path, string name, Sprite sprite, float scale, bool moving, Sprite glowSprite = null)
        {
            var root = new GameObject(name) { layer = LayerSetup.LayerOf(LayerSetup.Hazard) };
            try
            {
                var bounds = sprite.bounds;
                var visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = Vector3.one * scale;
                visual.transform.localPosition = new Vector3(-bounds.center.x * scale, -bounds.min.y * scale, 0f);
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = glowSprite != null ? glowSprite : sprite;
                sr.sortingOrder = 5;

                var size = (Vector2)bounds.size * scale;
                var box = root.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = size * HazardTriggerShrink;
                box.offset = new Vector2(0f, size.y * 0.5f);

                root.AddComponent<Hazard>();
                if (moving) root.AddComponent<MovingHazard>();

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
