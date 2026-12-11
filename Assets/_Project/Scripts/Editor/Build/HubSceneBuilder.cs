using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Meta;
using Poinpy.Editor.Setup;
using Poinpy.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Menu <c>Poinpy/Build/Hub Scene</c>: dựng <c>Hub.unity</c> (ghi đè): bệ + Poinpy đang mặc (đọc SkinCatalog), UI do
    /// <see cref="HubUiBuilder"/> (top bar, Home + khung buff, bottom bar 5 ô, 3 màn con rỗng, popup, Toast).
    /// </summary>
    public static class HubSceneBuilder
    {
        private static readonly Color SkyColor = new Color(0.45f, 0.75f, 0.95f);
        private static readonly Color PedestalColor = new Color(0.55f, 0.38f, 0.25f);
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [MenuItem("Poinpy/Build/Hub Scene", priority = 23)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var path = SceneLoader.GetScenePath(SceneId.Hub);
            if (!EditorUtility.DisplayDialog("Poinpy – Build Hub Scene", $"Sẽ ghi đè {path}.", "Ghi đè", "Huỷ")) return;

            Build();
            Debug.Log($"[Poinpy] Đã dựng {path}. Mở scene và bấm Play (hoặc Poinpy/Play From Boot).");
        }

        public static void Build()
        {
            if (!GameplayPrefabBuilder.AllExist()) GameplayPrefabBuilder.BuildAll();

            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            var catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalog.AssetPath);
            var theme = AssetDatabase.LoadAssetAtPath<RarityTheme>(RarityTheme.AssetPath);
            if (catalog == null || theme == null)
            {
                Debug.LogError("[HubSceneBuilder] Thiếu SkinCatalog/RarityTheme – chạy menu Poinpy/Build/Skin Data trước.");
                return;
            }
            var roles = SpriteRoles.LoadPaths();
            AnimationGenerator.EnsureFolder(SceneLoader.ScenesFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProjectSetupMenu.CreateCamera(SkyColor, balance.cameraOrthoSize);

            var previewRoot = BuildPreview(balance, catalog);
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas("HubUI", 10);
            HubUiBuilder.Build(canvas.transform, roles, previewRoot, balance, catalog, theme);

            EditorSceneManager.SaveScene(scene, SceneLoader.GetScenePath(SceneId.Hub));
        }

        // ---------- Props Khu Vườn cố định ----------

        private const string PropFolder = "Assets/Art/Poinpy/Tiles_Environment/Props/";

        /// <summary>(file, vị trí X theo nửa bề rộng bệ, cao thế giới, sortingOrder, lật ngang). Cây lớn ở sau bệ, bụi + hoa đứng trên mép bệ.</summary>
        private static readonly (string file, float x, float height, int order, bool flip)[] Props =
        {
            ("ENV_Environment_Prop_14", -1.35f, 3.6f, 2, false), // tán cây hồng (sau)
            ("ENV_Environment_Prop_01", 1.35f, 3.2f, 2, true),   // cây xanh (sau)
            ("ENV_Environment_Prop_10", -0.88f, 1.4f, 6, false), // bụi cây
            ("ENV_Environment_Prop_10", 0.9f, 1.2f, 6, true),    // bụi cây
            ("ENV_Environment_Prop_17", -0.55f, 0.95f, 11, false), // hoa hồng đôi
            ("ENV_Environment_Prop_19", 0.58f, 0.9f, 11, false),   // hoa trắng
            ("ENV_Environment_Prop_15", 0.2f, 0.6f, 11, false),    // hoa heo
        };

        private static void BuildProps(Transform previewRoot, float pedestalHalfWidth, float topY, float orthoSize)
        {
            var root = new GameObject("HubProps").transform;
            root.SetParent(previewRoot, false);
            var maxHalf = orthoSize * 0.45f; // màn hẹp nhất 9:20 → không để prop tràn ra ngoài
            foreach (var entry in Props)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PropFolder + entry.file + ".png");
                if (sprite == null)
                {
                    Debug.LogWarning($"[HubSceneBuilder] Không thấy prop {entry.file} – bỏ qua.");
                    continue;
                }
                var go = new GameObject(entry.file);
                go.transform.SetParent(root, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = entry.order;
                renderer.flipX = entry.flip;
                var scale = entry.height / Mathf.Max(0.01f, sprite.bounds.size.y);
                go.transform.localScale = Vector3.one * scale;
                var halfWidth = sprite.bounds.extents.x * scale;
                var x = Mathf.Clamp(entry.x * pedestalHalfWidth, -(maxHalf - halfWidth), maxHalf - halfWidth);
                go.transform.position = new Vector3(x, topY, 0f); // pivot đáy giữa → đứng trên mặt bệ
            }
        }

        // ---------- Poinpy đang mặc ----------

        private static GameObject BuildPreview(GameBalance balance, SkinCatalog catalog)
        {
            var previewRoot = new GameObject("PreviewRoot");
            var pedestal = new GameObject("Pedestal");
            pedestal.transform.SetParent(previewRoot.transform, false);
            pedestal.transform.position = new Vector3(0f, -1.9f, 0f);
            pedestal.transform.localScale = new Vector3(4.5f, 0.9f, 1f);
            var pedestalRenderer = pedestal.AddComponent<SpriteRenderer>();
            pedestalRenderer.sprite = UiFactory.Rounded();
            pedestalRenderer.color = PedestalColor;
            pedestalRenderer.sortingOrder = 5;

            // Mặt trên bệ = tâm + nửa chiều cao sprite đã scale. Pivot sprite là Bottom Center nhưng đáy pixel đặc
            // cao hơn pivot một đoạn tuỳ skin (footOffset) nên HubSkinPreview hạ nhân vật xuống cho chân chạm bệ.
            var pedestalTopY = pedestal.transform.position.y
                               + pedestalRenderer.sprite.bounds.size.y * pedestal.transform.localScale.y * 0.5f;
            BuildProps(previewRoot.transform, pedestalRenderer.bounds.extents.x, pedestalTopY, balance.cameraOrthoSize);
            var ambience = previewRoot.AddComponent<HubAmbience>(); // mây trôi + hạt lấp lánh (tắt ở Chất lượng Thấp)
            EditorSerialized.SetVector2(ambience, "sparkleCenter", new Vector2(0f, pedestalTopY + 1.2f));

            var root = new GameObject("Poinpy");
            root.transform.SetParent(previewRoot.transform, false);
            root.transform.position = new Vector3(0f, pedestalTopY, 0f);
            root.transform.localScale = Vector3.one * 3f;
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            var animator = root.AddComponent<Animator>();

            var preview = root.AddComponent<HubSkinPreview>();
            EditorSerialized.Set(preview, "spriteRenderer", sr);
            EditorSerialized.Set(preview, "animator", animator);
            EditorSerialized.Set(preview, "catalog", catalog);
            EditorSerialized.SetFloat(preview, "standY", pedestalTopY);

            // Xem trước khi chưa Play: Idle của skin gốc.
            var def = catalog.Default(balance);
            if (def != null)
            {
                if (def.idleFrames != null && def.idleFrames.Length > 0) sr.sprite = def.idleFrames[0];
                root.transform.position = new Vector3(0f, pedestalTopY - def.footOffset * root.transform.localScale.y, 0f);
                animator.runtimeAnimatorController = def.overrideController;
            }
            return previewRoot;
        }
    }
}
