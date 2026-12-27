using System.Linq;
using Cinemachine;
using Poinpy.Core;
using Poinpy.Editor.Art;
using Poinpy.Editor.Setup;
using Poinpy.Gameplay;
using Poinpy.Run;
using Poinpy.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    public static class TutorialSceneBuilder
    {
        private static readonly string[] TutorialBuffAssets = { "Buff_ExtraLaunch", "Buff_LaunchHeight", "Buff_FruitMagnet" };

        [MenuItem("Poinpy/Build/Tutorial Scene", priority = 24)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var path = SceneLoader.GetScenePath(SceneId.Tutorial);
            if (!EditorUtility.DisplayDialog("Poinpy – Build Tutorial Scene", $"Sẽ ghi đè {path}.", "Ghi đè", "Huỷ")) return;
            Build();
            Debug.Log($"[Poinpy] Đã dựng {path}.");
        }

        public static void BuildBatch() => Build();

        public static void Build()
        {
            LayerSetup.Configure();
            if (!GameplayPrefabBuilder.AllExist()) GameplayPrefabBuilder.BuildAll();
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath)
                          ?? ProjectSetupMenu.CreateOrGetGameBalance();
            if (AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath) == null)
            {
                Debug.LogError("[TutorialSceneBuilder] Thiếu BiomeCatalog: chạy Poinpy/Build/Run Data trước. Không ghi đè Tutorial.unity.");
                return;
            }

            AnimationGenerator.EnsureFolder(SceneLoader.ScenesFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);

            var contextGo = new GameObject("GameContext");
            var gameContext = contextGo.AddComponent<GameContext>();
            EditorSerialized.Set(gameContext, "balance", balance);
            var skinCatalog = AssetDatabase.LoadAssetAtPath<Poinpy.Meta.SkinCatalog>(Poinpy.Meta.SkinCatalog.AssetPath);
            if (skinCatalog != null) EditorSerialized.Set(gameContext, "skinCatalog", skinCatalog);

            var cam = ProjectSetupMenu.CreateCamera(GameSceneBuilder.SkyColor,
                CameraFraming.OrthoSize(balance.levelWidth, balance.cameraWidthMargin, 1080f / 1920f));
            cam.gameObject.AddComponent<CinemachineBrain>();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GameplayPrefabBuilder.PlayerPrefab));
            player.transform.position = GameSceneBuilder.PlayerStart;

            var vcam = GameSceneBuilder.BuildVirtualCamera(player.transform, balance, out var confiner, out var bounds);
            var killZone = GameSceneBuilder.BuildKillZone();
            var systems = BuildSystems(player, cam, vcam, confiner, bounds, killZone, catalog, out var director, out var session, out var fall);

            var ui = GameUiBuilder.BuildTutorialBase(session);
            var overlay = BuildOverlay(ui.Root, ui.Hud);
            EditorSerialized.Set(director, "fader", ui.Fader);
            EditorSerialized.Set(director, "buffPanel", ui.BuffChoice);
            EditorSerialized.Set(director, "hud", ui.Hud);
            EditorSerialized.Set(director, "overlay", overlay);
            var worldFx = new GameObject("TutorialWorldFx").AddComponent<TutorialWorldFx>();
            worldFx.transform.SetParent(systems.transform, false);
            EditorSerialized.SetSprites(worldFx, "hazardWarning", LoadStrip(HazardWarningStrip));
            EditorSerialized.SetSprites(worldFx, "fruitCollect", LoadStrip($"{EffectStrips}/TUT_Fruit_Collect_Strip_6f_64px.png"));
            EditorSerialized.SetSprites(worldFx, "stageClear", LoadStrip($"{StageStrips}/TUT_Stage_Clear_Strip_6f_96px.png"));
            EditorSerialized.Set(director, "worldFx", worldFx);
            EditorSerialized.SetObjects(director, "buffs", TutorialBuffAssets
                .Select(n => AssetDatabase.LoadAssetAtPath<RoguelikeBuff>($"{RunDataBuilder.BuffsDir}/{n}.asset")).ToArray());
            EditorSerialized.Set(fall, "viewCamera", cam);
            overlay.GetComponentInChildren<ConfirmPopup>(true).transform.SetAsLastSibling();
            ui.Fader.transform.SetAsLastSibling();
            EditorUtility.SetDirty(systems);

            var ok = ValidateReferences(director);
            EditorSceneManager.SaveScene(scene, SceneLoader.GetScenePath(SceneId.Tutorial));
            EditorBuildSettings.scenes = SceneLoader.BuildOrder
                .Select(id => new EditorBuildSettingsScene(SceneLoader.GetScenePath(id), true))
                .ToArray();
            if (!ok) Debug.LogError("[TutorialSceneBuilder] Scene đã lưu nhưng còn tham chiếu chưa gán – xem lỗi đỏ phía trên.");
        }

        private static GameObject BuildSystems(GameObject player, Camera cam, CinemachineVirtualCamera vcam, CinemachineConfiner2D confiner,
            PolygonCollider2D bounds, Transform killZone, BiomeCatalog catalog, out TutorialDirector director, out StageSession session,
            out FallDeathLine fall)
        {
            var systems = new GameObject("Systems");
            var life = player.GetComponent<PlayerLife>();

            var startPoint = new GameObject("StartPoint");
            startPoint.transform.SetParent(systems.transform, false);
            startPoint.transform.position = GameSceneBuilder.PlayerStart;
            var respawn = systems.AddComponent<RespawnService>();
            EditorSerialized.Set(respawn, "startPoint", startPoint.transform);

            session = systems.AddComponent<StageSession>();
            EditorSerialized.Set(session, "player", player.transform);

            var rig = systems.AddComponent<GameCameraRig>();
            EditorSerialized.Set(rig, "vcam", vcam);
            EditorSerialized.Set(rig, "target", player.transform);
            EditorSerialized.SetFloat(rig, "levelCenterX", 0f);

            var stageGo = new GameObject("StageBuilder");
            var builder = stageGo.AddComponent<StageBuilder>();
            builder.Configure(GameplayPrefabBuilder.LoadStagePrefabs(),
                AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(GameplayPrefabBuilder.WallMaterial));
            EditorUtility.SetDirty(builder);

            director = systems.AddComponent<TutorialDirector>();
            EditorSerialized.Set(director, "builder", builder);
            EditorSerialized.Set(director, "catalog", catalog);
            EditorSerialized.Set(director, "life", life);
            EditorSerialized.Set(director, "launcher", player.GetComponent<PlayerLauncher>());
            EditorSerialized.Set(director, "respawn", respawn);
            EditorSerialized.Set(director, "session", session);
            EditorSerialized.Set(director, "cameraRig", rig);
            EditorSerialized.Set(director, "confiner", confiner);
            EditorSerialized.Set(director, "cameraBounds", bounds);
            EditorSerialized.Set(director, "killZone", killZone);

            fall = systems.AddComponent<FallDeathLine>();
            EditorSerialized.Set(fall, "life", life);
            return systems;
        }

        private const string HandStrips = ArtPaths.TutorialStripsRoot + "/Hand";
        internal const string EffectStrips = ArtPaths.TutorialStripsRoot + "/Effects";
        internal const string HazardWarningStrip = EffectStrips + "/TUT_Hazard_Warning_Strip_4f_64px.png";
        private const string StageStrips = ArtPaths.TutorialStripsRoot + "/Stage";
        private static readonly Color DimColor = new Color(0.03f, 0.02f, 0.1f, 0.55f);
        private const int TitleFontSize = 50;
        private const int BodyFontSize = 40;
        private const int MinBodyFontSize = 28;
        private const int HintFontSize = 40;
        private const float PanelSpacing = 16f;
        private const float SkipWidth = 180f;
        private const float SkipLabelPadding = 14f;
        private const float LineHeight = 64f;
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private static TutorialOverlay BuildOverlay(Transform parent, HudView hud)
        {
            var root = UiFactory.Rect(parent, "TutorialOverlay");
            UiFactory.Stretch(root);
            var overlay = root.gameObject.AddComponent<TutorialOverlay>();

            var maskRoot = UiFactory.Rect(root, "SpotlightMask");
            UiFactory.Stretch(maskRoot);
            var mask = maskRoot.gameObject.AddComponent<SpotlightMask>();
            FadeGroup(maskRoot.gameObject);
            var tiles = new[] { "Top", "Bottom", "Left", "Right" }
                .Select(n => UiFactory.Panel(maskRoot, n, DimColor, false)).ToArray();
            foreach (var tile in tiles) tile.raycastTarget = false;
            EditorSerialized.Set(mask, "top", tiles[0]);
            EditorSerialized.Set(mask, "bottom", tiles[1]);
            EditorSerialized.Set(mask, "left", tiles[2]);
            EditorSerialized.Set(mask, "right", tiles[3]);

            var glow = UiFactory.Panel(root, "Glow", new Color(1f, 0.85f, 0.3f, 0.3f), true);
            glow.raycastTarget = false;
            UiFactory.Stretch(glow.rectTransform);

            var gestureRoot = UiFactory.Rect(root, "HintGesture");
            UiFactory.Stretch(gestureRoot);
            var gesture = gestureRoot.gameObject.AddComponent<HintGesture>();
            FadeGroup(gestureRoot.gameObject);
            var finger = UiFactory.Panel(gestureRoot, "Finger", Color.white, false);
            finger.preserveAspect = true;
            finger.raycastTarget = false;
            finger.rectTransform.sizeDelta = Vector2.one * 220f;
            var arrow = UiFactory.Panel(gestureRoot, "Arrow", Color.white, false);
            arrow.preserveAspect = true;
            arrow.raycastTarget = false;
            arrow.rectTransform.sizeDelta = Vector2.one * 330f;
            EditorSerialized.Set(gesture, "finger", finger);
            EditorSerialized.Set(gesture, "arrow", arrow);
            EditorSerialized.SetSprites(gesture, "tapFrames", LoadStrip($"{HandStrips}/TUT_Tap_Strip_6f_96px.png"));

            var safe = UiFactory.Rect(root, "Safe");
            UiFactory.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            gestureRoot.SetAsLastSibling();

            var panelImage = UiFactory.Popup(safe, "InstructionPanel");
            panelImage.raycastTarget = false;
            var panelRect = panelImage.rectTransform;
            panelRect.anchorMin = new Vector2(TutorialPanelPlacement.PanelXMin, 0f);
            panelRect.anchorMax = new Vector2(TutorialPanelPlacement.PanelXMax, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, TutorialPanelPlacement.BottomMargin);
            panelRect.sizeDelta = new Vector2(0f, 200f);
            var noteButton = panelImage.gameObject.AddComponent<Button>();
            noteButton.targetGraphic = panelImage;
            noteButton.transition = Selectable.Transition.None;
            var panel = panelImage.rectTransform;

            var row = panel.gameObject.AddComponent<HorizontalLayoutGroup>();
            var inset = Mathf.RoundToInt(TutorialPanelPlacement.PanelInset);
            row.padding = new RectOffset(inset * 2, inset, inset, inset);
            row.spacing = PanelSpacing;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            panel.sizeDelta = new Vector2(0f, LineHeight + 2f * inset);

            var title = UiFactory.Text(panel, "Title", null, TitleFontSize, new Color(1f, 0.85f, 0.3f), TextAlignmentOptions.MidlineLeft);
            title.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var titleText = title.gameObject.AddComponent<LocalizedText>();
            title.gameObject.SetActive(false);

            var body = OneLine(panel, "Body", BodyFontSize, Color.white);
            var bodyText = body.gameObject.AddComponent<LocalizedText>();
            FadeGroup(body.gameObject);

            var hint = OneLine(panel, "HintLine", HintFontSize, new Color(1f, 0.85f, 0.3f));
            var hintText = hint.gameObject.AddComponent<LocalizedText>();
            FadeGroup(hint.gameObject);

            var skipSize = new Vector2(SkipWidth, GameUiBuilder.TopRowHeight);
            var skip = UiFactory.Button(safe, "SkipButton", "tut.skip", UiFactory.Purple, skipSize);
            UiFactory.Place((RectTransform)skip.transform, Vector2.one, -Vector2.one * GameUiBuilder.TopRowMargin, skipSize);
            var skipLabel = skip.GetComponentInChildren<TMP_Text>();
            skipLabel.fontSizeMax = BodyFontSize;
            skipLabel.fontSize = BodyFontSize;
            skipLabel.fontSizeMin = BodyFontSize - 12;
            skipLabel.margin = new Vector4(SkipLabelPadding, skipLabel.margin.y, SkipLabelPadding, skipLabel.margin.w);

            var confirm = UiFactory.Button(panel, "ConfirmButton", null, UiFactory.Orange, new Vector2(560f, 130f));
            confirm.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Place((RectTransform)confirm.transform, new Vector2(0.5f, 1f), new Vector2(0f, 24f), new Vector2(560f, 130f));
            ((RectTransform)confirm.transform).pivot = new Vector2(0.5f, 0f);
            var confirmLabel = confirm.GetComponentInChildren<TMP_Text>().gameObject;
            var confirmText = confirmLabel.GetComponent<LocalizedText>();
            if (confirmText == null) confirmText = confirmLabel.AddComponent<LocalizedText>();

            var finaleImage = UiFactory.Panel(root, "Finale", new Color(0.02f, 0.01f, 0.07f, 0.92f), false);
            UiFactory.Stretch(finaleImage.rectTransform);
            var finaleButton = finaleImage.gameObject.AddComponent<Button>();
            finaleButton.targetGraphic = finaleImage;
            finaleButton.transition = Selectable.Transition.None;
            var finaleTitle = UiFactory.Text(finaleImage.transform, "Title", null, 110, new Color(1f, 0.85f, 0.3f));
            UiFactory.Place(finaleTitle.rectTransform, Center, new Vector2(0f, 40f), new Vector2(960f, 320f));
            finaleTitle.enableWordWrapping = true;
            finaleTitle.enableAutoSizing = true;
            finaleTitle.fontSizeMax = 110;
            finaleTitle.fontSizeMin = 60;
            finaleTitle.fontStyle = FontStyles.Bold;
            finaleTitle.raycastTarget = false;
            var finaleBody = UiFactory.Text(finaleImage.transform, "Body", null, 44, new Color(1f, 1f, 1f, 0.7f));
            UiFactory.Place(finaleBody.rectTransform, Center, new Vector2(0f, -200f), new Vector2(900f, 80f));
            finaleBody.raycastTarget = false;
            var finaleTitleText = finaleTitle.gameObject.AddComponent<LocalizedText>();
            var finaleBodyText = finaleBody.gameObject.AddComponent<LocalizedText>();

            var popup = HubUiBuilder.BuildConfirmPopup(root);
            popup.gameObject.SetActive(false);

            EditorSerialized.Set(overlay, "panel", panel);
            EditorSerialized.Set(overlay, "panelImage", panelImage);
            EditorSerialized.Set(overlay, "titleText", titleText);
            EditorSerialized.Set(overlay, "bodyText", bodyText);
            EditorSerialized.Set(overlay, "hintLine", hintText);
            EditorSerialized.Set(overlay, "confirmButton", confirm);
            EditorSerialized.Set(overlay, "confirmLabel", confirmText);
            EditorSerialized.Set(overlay, "skipButton", skip);
            EditorSerialized.Set(overlay, "noteButton", noteButton);
            EditorSerialized.Set(overlay, "mask", mask);
            EditorSerialized.Set(overlay, "gesture", gesture);
            EditorSerialized.Set(overlay, "glow", glow);
            EditorSerialized.Set(overlay, "skipPopup", popup);
            EditorSerialized.Set(overlay, "finale", finaleImage.gameObject);
            EditorSerialized.Set(overlay, "finaleTitle", finaleTitleText);
            EditorSerialized.Set(overlay, "finaleBody", finaleBodyText);
            EditorSerialized.Set(overlay, "finaleButton", finaleButton);

            confirm.gameObject.SetActive(false);
            hint.gameObject.SetActive(false);
            mask.gameObject.SetActive(false);
            glow.gameObject.SetActive(false);
            gesture.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
            skip.gameObject.SetActive(false);
            finaleImage.gameObject.SetActive(false);
            return overlay;
        }

        // Nhóm mờ khi chuyển bước (chữ trong dải, nền tối, bàn tay): không bao giờ nhận chạm.
        private static void FadeGroup(GameObject go)
        {
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        private static TMP_Text OneLine(Transform parent, string name, int fontSize, Color color)
        {
            var text = UiFactory.Text(parent, name, null, fontSize, color, TextAlignmentOptions.MidlineLeft);
            text.enableWordWrapping = false;
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = MinBodyFontSize;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            var layout = text.gameObject.AddComponent<LayoutElement>();
            layout.flexibleWidth = 1f;
            layout.minWidth = 0f;
            layout.minHeight = LineHeight;
            layout.preferredHeight = LineHeight;
            layout.flexibleHeight = 0f;
            return text;
        }

        internal static Sprite[] LoadStrip(string path)
        {
            var frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => s.rect.x).ThenBy(s => s.name, System.StringComparer.Ordinal).ToArray();
            if (frames.Length == 0) Debug.LogError($"[TutorialSceneBuilder] {path} chưa cắt frame – chạy Poinpy/Art/Reapply Import Settings.");
            return frames;
        }

        private static bool ValidateReferences(Object behaviour)
        {
            var ok = true;
            var prop = new SerializedObject(behaviour).GetIterator();
            for (var enter = true; prop.NextVisible(enter); enter = false)
            {
                if (prop.propertyType != SerializedPropertyType.ObjectReference || prop.name == "m_Script") continue;
                if (prop.objectReferenceValue != null) continue;
                Debug.LogError($"[TutorialSceneBuilder] {behaviour.GetType().Name}.{prop.name} chưa được gán.", behaviour);
                ok = false;
            }
            var buffs = new SerializedObject(behaviour).FindProperty("buffs");
            if (buffs == null) return ok;
            for (var i = 0; i < buffs.arraySize; i++)
            {
                if (buffs.GetArrayElementAtIndex(i).objectReferenceValue != null) continue;
                Debug.LogError($"[TutorialSceneBuilder] TutorialDirector.buffs[{i}] chưa gán (chạy Poinpy/Build/Run Data).", behaviour);
                ok = false;
            }
            return ok;
        }
    }
}
