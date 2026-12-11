using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Editor.Setup;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Skin Data</c>: tạo/cập nhật 8 <see cref="SkinDefinition"/>, <see cref="SkinCatalog"/>,
    /// <see cref="RarityTheme"/>. Asset đã có được ghi đè TẠI CHỖ (giữ GUID).
    /// Độ hiếm lấy từ <c>GameBalance.skinRarities</c> (nguồn sự thật); art lấy theo quy ước tên thư mục.
    /// </summary>
    public static class SkinDataBuilder
    {
        public const string SkinsDir = "Assets/_Project/Data/Skins";
        public const string UiDir = "Assets/_Project/Data/UI";
        private const string PoseDir = ArtPaths.ArtRoot + "/Player_Animations/Large_Poses";
        private const string CardDir = ArtPaths.ArtRoot + "/Player_Animations/Cards";
        private const string RevealDir = ArtPaths.ArtRoot + "/Gacha_Shop/Reveal";
        private const int RevealFrameCount = 10;

        /// <summary>Số thứ tự trong tên file Pose_0N_/Card_0N_.</summary>
        private static readonly string[] ArtOrder =
        {
            "Classic_Cat", "Sakura_Cat", "Galaxy_Cat", "Golden_King", "Panda_Poinpy", "Dino_Poinpy", "Devil_Poinpy", "Angel_Poinpy",
        };

        [MenuItem("Poinpy/Build/Skin Data", priority = 23)]
        private static void Menu()
        {
            BuildAll();
            Debug.Log("[SkinDataBuilder] Xong: 8 SkinDefinition + SkinCatalog + RarityTheme (Assets/_Project/Data/{Skins,UI}).");
        }

        /// <summary>Batchmode: <c>-executeMethod Poinpy.Editor.Build.SkinDataBuilder.BuildAllBatch</c>.</summary>
        public static void BuildAllBatch() => BuildAll();

        public static void BuildAll()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            AnimationGenerator.EnsureFolder(SkinsDir);
            AnimationGenerator.EnsureFolder(UiDir);

            var ordered = balance.skinRarities
                .Select(e => (entry: e, art: Array.IndexOf(ArtOrder, e.skinId)))
                .OrderBy(t => (int)t.entry.rarity).ThenBy(t => t.art < 0 ? int.MaxValue : t.art)
                .Select(t => t.entry).ToList();

            var skins = new List<SkinDefinition>();
            for (var i = 0; i < ordered.Count; i++)
                skins.Add(BuildSkin(balance, ordered[i], i));

            var catalog = LoadOrCreate<SkinCatalog>(SkinCatalog.AssetPath);
            catalog.SetSkins(skins.ToArray());
            EditorUtility.SetDirty(catalog);

            BuildTheme();
            AssetDatabase.SaveAssets();
            AssignToScenes(catalog);
            AssetDatabase.SaveAssets();
        }

        private static SkinDefinition BuildSkin(GameBalance balance, SkinRarityEntry entry, int order)
        {
            var id = entry.skinId;
            var skin = LoadOrCreate<SkinDefinition>($"{SkinsDir}/{id}.asset");
            var artIndex = Array.IndexOf(ArtOrder, id);
            if (artIndex < 0) throw new InvalidOperationException($"Skin {id} chưa có trong ArtOrder của SkinDataBuilder.");

            var idleSprites = GameplayPrefabBuilder.IdleFrames(id);
            skin.skinId = id;
            skin.nameKey = $"skin.{id}.name";
            skin.rarity = entry.rarity;
            skin.order = order;
            skin.overrideController =
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimationGenerator.Player.OverridePath(id));
            skin.idleFrames = idleSprites;
            skin.idleFps = 6f;
            skin.footOffset = OpaqueBounds.ComputeLocalRect(idleSprites[0]).yMin;
            skin.poseSprite = LoadSprite($"{PoseDir}/Pose_{artIndex + 1:00}_{id}.png");
            skin.cardSprite = LoadSprite($"{CardDir}/Card_{artIndex + 1:00}_{id}.png");
            skin.revealFps = 12f;
            skin.revealFrames = Enumerable.Range(0, RevealFrameCount)
                .Select(f => LoadSprite($"{RevealDir}/{id}/GACHA_{id}_Reveal_F{f:00}.png")).ToArray();
            EditorUtility.SetDirty(skin);
            return skin;
        }

        private static void BuildTheme()
        {
            var theme = LoadOrCreate<RarityTheme>(RarityTheme.AssetPath);
            theme.styles = new[]
            {
                Style(Rarity.Common, "#9AA3AD", 0.15f, 1.05f, 0.8f, "rarity.common", 0.5f),
                Style(Rarity.Rare, "#3FA2FF", 0.35f, 1.15f, 1.2f, "rarity.rare", 0.7f),
                Style(Rarity.Epic, "#A25BFF", 0.60f, 1.30f, 1.8f, "rarity.epic", 0.9f),
                Style(Rarity.Legendary, "#FFC531", 1.00f, 1.55f, 2.6f, "rarity.legendary", 1.4f),
            };
            theme.machineShakeSeconds = 0.6f;
            theme.machineSpinSeconds = 0.8f;
            theme.gridFlipInterval = 0.12f;
            EditorUtility.SetDirty(theme);
        }

        private static RarityStyle Style(Rarity rarity, string hex, float glowAlpha, float glowScale, float pulse, string nameKey, float build)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return new RarityStyle
            {
                rarity = rarity, frameColor = color, glowColor = color, glowAlpha = glowAlpha, glowScale = glowScale,
                glowPulseSpeed = pulse, nameKey = nameKey, glowBuildSeconds = build,
            };
        }

        /// <summary>Gán catalog vào Bootstrap (Boot.unity) và GameContext (Game.unity) – chỉ đổi 1 field, không dựng lại scene.</summary>
        private static void AssignToScenes(SkinCatalog catalog)
        {
            var active = SceneManager_ActivePath();
            foreach (var id in new[] { SceneId.Boot, SceneId.Game })
            {
                var path = SceneLoader.GetScenePath(id);
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                // OpenScene(Single) dọn asset không còn tham chiếu → nạp lại catalog.
                catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalog.AssetPath);
                var changed = false;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (mb is Bootstrap || mb is GameContext)
                        {
                            var so = new SerializedObject(mb);
                            var prop = so.FindProperty("skinCatalog");
                            if (prop == null || prop.objectReferenceValue == catalog) continue;
                            prop.objectReferenceValue = catalog;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            changed = true;
                        }
                    }
                }
                Debug.Log($"[SkinDataBuilder] {path}: {(changed ? "gán skinCatalog" : "không đổi")}");
                if (changed) EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(active) && File.Exists(active)) EditorSceneManager.OpenScene(active, OpenSceneMode.Single);
        }

        private static string SceneManager_ActivePath() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;

        private static Sprite LoadSprite(string path) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new InvalidOperationException($"Thiếu sprite {path}.");

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
