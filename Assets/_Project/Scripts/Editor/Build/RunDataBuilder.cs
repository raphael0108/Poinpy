using System;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Editor.Setup;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Poinpy.Editor.Build
{
    public static class RunDataBuilder
    {
        public const string DataRoot = "Assets/_Project/Data";
        public const string StagesDir = DataRoot + "/Stages";
        public const string BiomesDir = DataRoot + "/Biomes";
        public const string BossesDir = DataRoot + "/Bosses";
        public const string BuffsDir = DataRoot + "/Buffs";

        private struct BiomeSpec
        {
            public string Id;
            public string NameKey;
            public string PortalRolePrefix;
            public Color Sky;
            public Color TileTint;
            public bool GradientMap;
            public Color FarTint;
            public Color NearTint;
            public string BossId;
            public float DecorSaturation;
            public float DecorBrightness;
        }

        private static readonly BiomeSpec[] Biomes =
        {
            new BiomeSpec
            {
                Id = "Garden", NameKey = "biome.garden", PortalRolePrefix = "Portal_Garden",
                Sky = new Color(0.62f, 0.85f, 0.98f), TileTint = Color.white,
                FarTint = new Color(1f, 1f, 1f, 0.55f), NearTint = new Color(1f, 1f, 1f, 0.8f), BossId = "King_Slime",
                DecorSaturation = 0.5f, DecorBrightness = 0.8f,
            },
            new BiomeSpec
            {
                Id = "Ice", NameKey = "biome.ice", PortalRolePrefix = "Portal_Ice",
                Sky = new Color(0.45f, 0.62f, 0.85f), TileTint = Color.white, GradientMap = true,
                FarTint = new Color(1f, 1f, 1f, 0.6f), NearTint = new Color(1f, 1f, 1f, 0.85f), BossId = "Bat_King",
                DecorSaturation = 0.5f, DecorBrightness = 0.7f,
            },
            new BiomeSpec
            {
                Id = "Lava", NameKey = "biome.lava", PortalRolePrefix = "Portal_Lava",
                Sky = new Color(0.4f, 0.15f, 0.12f), TileTint = new Color(1f, 0.62f, 0.45f),
                FarTint = new Color(1f, 0.55f, 0.4f, 0.6f), NearTint = new Color(1f, 0.62f, 0.45f, 0.85f), BossId = "Lava_Golem",
                DecorSaturation = 0.5f, DecorBrightness = 0.8f,
            },
        };

        [MenuItem("Poinpy/Build/Run Data", priority = 22)]
        private static void Menu()
        {
            BuildAll();
            Debug.Log("[RunDataBuilder] Xong. Asset đã có được giữ nguyên; xem Assets/_Project/Data/{Stages,Biomes,Bosses,Buffs}.");
        }

        public static void BuildAllBatch() => BuildAll();

        public static void BuildStagesBatch()
        {
            AnimationGenerator.EnsureFolder(StagesDir);
            BuildStages();
            AssetDatabase.SaveAssets();
        }

        public static void BuildAll()
        {
            if (!GameplayPrefabBuilder.AllExist()) GameplayPrefabBuilder.BuildAll();
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            var roles = SpriteRoles.LoadPaths();

            foreach (var dir in new[] { StagesDir, BiomesDir, BossesDir, BuffsDir }) AnimationGenerator.EnsureFolder(dir);

            BuildStages();
            MigrateBossBalance(balance);
            MigrateShieldBalance(balance);
            var bosses = BuildBosses(balance);
            var biomes = BuildBiomes(roles, bosses);
            BuildCatalog(biomes);
            BuildBuffs(roles);

            EditorUtility.SetDirty(balance);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void BuildStages()
        {
            Stage(StageType.SpeedRush, "stage.speedrush", hasBoss: false);
            Stage(StageType.Survival, "stage.survival", false);
            Stage(StageType.Hybrid, "stage.hybrid", hasBoss: false);
            Stage(StageType.Boss, "stage.boss", true);
        }

        private static void Stage(StageType type, string nameKey, bool hasBoss)
        {
            var asset = LoadOrCreate<StageConfig>($"{StagesDir}/Stage_{type}.asset", out var created);
            EditorUtility.SetDirty(asset);
            if (!created) return;
            asset.type = type;
            asset.nameKey = nameKey;
            asset.hasBoss = hasBoss;
        }

        private static Dictionary<string, BossDefinition> BuildBosses(GameBalance balance)
        {
            var result = new Dictionary<string, BossDefinition>();
            result["King_Slime"] = Boss("King_Slime", "boss.king_slime", BossSkillKind.JumpSlamShockwave, BossSkillKind.SpawnMinions);
            result["Bat_King"] = Boss("Bat_King", "boss.bat_king", BossSkillKind.DiveStrike, BossSkillKind.ProjectileRain);
            result["Lava_Golem"] = Boss("Lava_Golem", "boss.lava_golem", BossSkillKind.MeteorRain, BossSkillKind.FireColumn);

            foreach (var id in result.Keys)
            {
                try { balance.GetBoss(id); }
                catch (ArgumentException) { Debug.LogError($"[RunDataBuilder] GameBalance.bosses thiếu '{id}'."); }
            }
            return result;
        }

        public static void MigrateShieldBalance(GameBalance balance)
        {
            var so = new SerializedObject(balance);
            var changed = 0;
            var invulnerable = so.FindProperty("shieldBreakInvulnerableSeconds");
            if (invulnerable != null && invulnerable.floatValue <= 0f) { invulnerable.floatValue = 1f; changed++; }
            var bounce = so.FindProperty("shieldBreakBounceVelocity");
            if (bounce != null && bounce.floatValue <= 0f) { bounce.floatValue = 6f; changed++; }
            if (changed == 0) return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(balance);
            Debug.Log($"[RunDataBuilder] GameBalance: điền {changed} giá trị khiên mặc định.");
        }

        public static void MigrateBossBalance(GameBalance balance)
        {
            var so = new SerializedObject(balance);
            var bosses = so.FindProperty("bosses");
            var changed = 0;
            for (var i = 0; i < bosses.arraySize; i++)
            {
                var element = bosses.GetArrayElementAtIndex(i);
                var attack = element.FindPropertyRelative("attackSeconds");
                if (attack != null && attack.floatValue <= 0f) { attack.floatValue = 1f; changed++; }
                var waves = element.FindPropertyRelative("shockwaveCount");
                if (waves != null && waves.intValue <= 0) { waves.intValue = 1; changed++; }
            }
            if (changed == 0) return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(balance);
            Debug.Log($"[RunDataBuilder] GameBalance.bosses: điền {changed} giá trị mặc định (attackSeconds, shockwaveCount).");
        }

        private static BossDefinition Boss(string id, string nameKey, params BossSkillKind[] skills)
        {
            var asset = LoadOrCreate<BossDefinition>($"{BossesDir}/Boss_{id}.asset", out var created);
            if (asset.prefab == null) asset.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.BossPrefab(id));
            if (id == "King_Slime" && asset.minionPrefab == null) asset.minionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.SlimePrefab);
            EditorUtility.SetDirty(asset);
            if (!created) return asset;
            asset.bossId = id;
            asset.nameKey = nameKey;
            asset.skills = skills;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static List<BiomeConfig> BuildBiomes(IReadOnlyDictionary<string, string> roles, Dictionary<string, BossDefinition> bosses)
        {
            var list = new List<BiomeConfig>();
            var slime = AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.SlimePrefab);
            foreach (var spec in Biomes)
            {
                var asset = LoadOrCreate<BiomeConfig>($"{BiomesDir}/Biome_{spec.Id}.asset", out var created);
                list.Add(asset);
                if (asset.staticHazardPrefabs == null || asset.staticHazardPrefabs.Length == 0)
                    asset.staticHazardPrefabs = new[] { AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.HazardPrefab(spec.Id, false)) };
                if (asset.movingHazardPrefabs == null || asset.movingHazardPrefabs.Length == 0)
                    asset.movingHazardPrefabs = new[] { AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.HazardPrefab(spec.Id, true)) };
                if (IsPlaceholder(asset.enemyPrefabs, slime) || IsPreviousDefault(asset.enemyPrefabs, spec.Id))
                    asset.enemyPrefabs = System.Array.ConvertAll(BiomeEnemies(spec.Id), n => AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.EnemyPrefabPath(n)));
                if (!created && spec.Id != "Garden")
                {
                    asset.skyColor = spec.Sky;
                    asset.tiles.tint = spec.TileTint;
                    asset.tiles.gradientMap = spec.GradientMap;
                    asset.parallaxFarTint = spec.FarTint;
                    asset.parallaxNearTint = spec.NearTint;
                }
                asset.tiles.decorSaturation = spec.DecorSaturation;
                asset.tiles.decorBrightness = spec.DecorBrightness;
                EditorUtility.SetDirty(asset);
                if (!created) continue;

                asset.biomeId = spec.Id;
                asset.nameKey = spec.NameKey;
                asset.skyColor = spec.Sky;
                asset.tiles = new TileTheme
                {
                    groundTop = Load<TileBase>(GameplayPrefabBuilder.TileGroundTop),
                    groundFill = Load<TileBase>(GameplayPrefabBuilder.TileGroundFill),
                    platformTop = Load<TileBase>(GameplayPrefabBuilder.TilePlatformTop),
                    wall = Load<TileBase>(GameplayPrefabBuilder.TileWall),
                    tint = spec.TileTint,
                    decorSaturation = spec.DecorSaturation,
                    decorBrightness = spec.DecorBrightness,
                };
                asset.parallaxFar = Sprites(roles, "BG_Garden_Far", 4);
                asset.parallaxNear = Sprites(roles, "BG_Garden_Near", 4);
                asset.parallaxFarTint = spec.FarTint;
                asset.parallaxNearTint = spec.NearTint;
                asset.portalIdle = SpriteRoles.RequireAt(roles, $"{spec.PortalRolePrefix}_Idle");
                asset.portalActive = SpriteRoles.RequireAt(roles, $"{spec.PortalRolePrefix}_Active");
                asset.portalBoss = SpriteRoles.RequireAt(roles, "Portal_Boss");
                asset.boss = bosses[spec.BossId];
                EditorUtility.SetDirty(asset);
            }
            return list;
        }

        public static string[] BiomeEnemies(string biomeId)
        {
            switch (biomeId)
            {
                case "Ice": return new[] { "Bat", "Ghost", "Bird" };
                case "Lava": return new[] { "Mushroom", "Cactus" };
                default: return new[] { "Slime", "Snail", "Flower" };
            }
        }

        private static bool IsPreviousDefault(GameObject[] prefabs, string biomeId)
        {
            if (prefabs == null) return false;
            string[] old = biomeId == "Ice" ? new[] { "Bat", "Ghost" } : biomeId == "Garden" ? new[] { "Slime", "Snail" } : null;
            if (old == null || prefabs.Length != old.Length) return false;
            for (var i = 0; i < old.Length; i++)
                if (prefabs[i] == null || prefabs[i].name != old[i]) return false;
            return true;
        }

        private static bool IsPlaceholder(GameObject[] prefabs, GameObject slime) =>
            prefabs == null || prefabs.Length == 0 || (prefabs.Length == 1 && prefabs[0] == slime);

        private static void BuildCatalog(List<BiomeConfig> biomes)
        {
            var catalog = LoadOrCreate<BiomeCatalog>(BiomeCatalog.AssetPath, out _);
            if (catalog.biomes != null && catalog.biomes.Length == biomes.Count) return;
            catalog.biomes = biomes.ToArray();
            EditorUtility.SetDirty(catalog);
        }

        private static void BuildBuffs(System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            Buff(roles, "LaunchHeight", BuffEffect.LaunchHeight, solo: true, coop: true);
            Buff(roles, "FruitMagnet", BuffEffect.FruitMagnet, true, true);
            Buff(roles, "ExtraLife", BuffEffect.ExtraLife, true, true);
            Buff(roles, "ExtraLaunch", BuffEffect.ExtraLaunch, true, true);
            Buff(roles, "CoinBonus", BuffEffect.CoinBonus, true, true);
            Buff(roles, "RopeRange", BuffEffect.RopeRange, false, true);
        }

        private static void Buff(System.Collections.Generic.IReadOnlyDictionary<string, string> roles, string id, BuffEffect effect,
            bool solo, bool coop)
        {
            var asset = LoadOrCreate<RoguelikeBuff>($"{BuffsDir}/Buff_{id}.asset", out var created);
            var icon = IconChoices.Require(IconChoices.BuffSlot(id));
            if (asset.icon != icon)
            {
                asset.icon = icon;
                EditorUtility.SetDirty(asset);
            }
            if (!created) return;
            var key = id.ToLowerInvariant();
            asset.buffId = id;
            asset.nameKey = $"buff.{key}.name";
            asset.descriptionKey = $"buff.{key}.desc";
            asset.effect = effect;
            asset.soloAllowed = solo;
            asset.coopAllowed = coop;
            asset.weight = 1f;
            EditorUtility.SetDirty(asset);
        }

        private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                created = false;
                return existing;
            }
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            created = true;
            return asset;
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) Debug.LogError($"[RunDataBuilder] Không load được {path} – chạy Poinpy/Build/Gameplay Prefabs trước.");
            return asset;
        }

        private static Sprite[] Sprites(IReadOnlyDictionary<string, string> roles, string prefix, int count)
        {
            var sprites = new Sprite[count];
            for (var i = 0; i < count; i++) sprites[i] = SpriteRoles.RequireAt(roles, $"{prefix}{i + 1}");
            return sprites;
        }
    }
}
