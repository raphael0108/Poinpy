using Poinpy.Core;
using Poinpy.Editor.Art;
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
    /// <summary>
    /// Menu <c>Poinpy/Build/Game UI</c>: dựng HUD, Pause, Hồi sinh, Game Over, quảng cáo giả và <see cref="GameFlowController"/>
    /// vào <c>Game.unity</c> (idempotent: xoá GameUI/GameFlow cũ rồi dựng lại). Cũng được <see cref="GameSceneBuilder"/> gọi.
    /// </summary>
    public static class GameUiBuilder
    {
        private const string UiRootName = "GameUI";
        private const string FlowRootName = "GameFlow";
        private const string FeelRootName = "Feel";
        /// <summary>HUD luôn trên mọi thứ: canvas Overlay vẽ sau toàn bộ sprite thế giới; số lớn để cũng thắng canvas khác.</summary>
        private const int HudSortingOrder = 100;

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 ButtonSize = new Vector2(640f, 150f);
        private static readonly Vector2 ReviveButtonSize = new Vector2(820f, 150f);

        [MenuItem("Poinpy/Build/Game UI", priority = 22)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ApplyToGameScene();
        }

        /// <summary>Mở Game.unity, ghép UI, lưu. Dùng được từ batchmode (<c>-executeMethod</c>).</summary>
        public static void ApplyToGameScene()
        {
            var path = SceneLoader.GetScenePath(SceneId.Game);
            if (!System.IO.File.Exists(path))
            {
                Debug.LogError($"[GameUiBuilder] Chưa có {path}. Chạy Poinpy/Build/Game Scene trước.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(path);
            AddToActiveScene();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Poinpy] Đã ghép Game UI vào Game.unity.");
        }

        public static void AddToActiveScene()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == UiRootName || root.name == FlowRootName || root.name == FeelRootName) Object.DestroyImmediate(root);
                else GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
            }

            var life = Object.FindObjectOfType<PlayerLife>();
            var respawn = Object.FindObjectOfType<RespawnService>();
            var session = Object.FindObjectOfType<StageSession>();
            if (life == null || respawn == null || session == null)
                throw new System.InvalidOperationException("Game.unity thiếu PlayerLife/RespawnService/StageSession – chạy Poinpy/Build/Game Scene.");

            var roles = SpriteRoles.LoadPaths();
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas(UiRootName, HudSortingOrder);
            var uiRoot = canvas.transform;

            var hud = BuildHud(uiRoot, roles);
            BuildFloatingLayer(uiRoot, session, hud);
            BuildStageGoalBanner(uiRoot);
            var pause = BuildPause(uiRoot, roles);
            var revive = BuildRevive(uiRoot, roles);
            var gameOver = BuildGameOver(uiRoot, roles);
            var runComplete = BuildRunComplete(uiRoot, roles);
            var buffChoice = BuildBuffChoice(uiRoot, roles);
            var adPanel = BuildAdOverlay(uiRoot);
            var fader = BuildFader(uiRoot);
            var sceneDirector = Object.FindObjectOfType<RunDirector>();
            if (sceneDirector != null)
            {
                EditorSerialized.Set(sceneDirector, "fader", fader);
                EditorSerialized.Set(sceneDirector, "buffPanel", buffChoice);
            }

            // Panel phải nằm SAU HUD trong thứ tự sibling để lớp nền tối phủ (và chặn bấm) cả nút Pause.
            hud.transform.SetAsFirstSibling();

            // MockAdService chạy coroutine nên không được nằm trên panel (panel tắt khi không xem video).
            var flowGo = new GameObject(FlowRootName);
            var ad = flowGo.AddComponent<MockAdService>();
            EditorSerialized.Set(ad, "panel", adPanel);
            var flow = flowGo.AddComponent<GameFlowController>();
            EditorSerialized.Set(flow, "life", life);
            EditorSerialized.Set(flow, "respawn", respawn);
            EditorSerialized.Set(flow, "session", session);
            EditorSerialized.Set(flow, "hud", hud);
            EditorSerialized.Set(flow, "pausePanel", pause);
            EditorSerialized.Set(flow, "revivePanel", revive);
            EditorSerialized.Set(flow, "gameOverPanel", gameOver);
            EditorSerialized.Set(flow, "runCompletePanel", runComplete);
            var director = Object.FindObjectOfType<RunDirector>();
            if (director != null) EditorSerialized.Set(flow, "director", director);
            else Debug.LogWarning("[GameUiBuilder] Game.unity chưa có RunDirector – chạy Poinpy/Build/Game Scene (GameFlow.director để trống).");
            EditorSerialized.Set(flow, "speedRushClock", Object.FindObjectOfType<SpeedRushClock>());
            EditorSerialized.Set(flow, "ads", ad);
        }

        /// <summary>Các phần UI của Game dùng lại cho scene Tutorial (không có Pause/Hồi sinh/Game Over/FlowController).</summary>
        internal readonly struct TutorialUiParts
        {
            public readonly Transform Root;
            public readonly HudView Hud;
            public readonly BuffChoicePanel BuffChoice;
            public readonly ScreenFader Fader;

            public TutorialUiParts(Transform root, HudView hud, BuffChoicePanel buffChoice, ScreenFader fader)
            {
                Root = root;
                Hud = hud;
                BuffChoice = buffChoice;
                Fader = fader;
            }
        }

        /// <summary>HUD + lớp chữ nổi + màn chọn buff + fader trong canvas riêng (đúng cùng bố cục HUD của scene Game).</summary>
        internal static TutorialUiParts BuildTutorialBase(StageSession session)
        {
            var roles = SpriteRoles.LoadPaths();
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas("TutorialUI", HudSortingOrder);
            var root = canvas.transform;
            var hud = BuildHud(root, roles);
            BuildFloatingLayer(root, session, hud);
            var buff = BuildBuffChoice(root, roles);
            var fader = BuildFader(root);
            hud.transform.SetAsFirstSibling();
            return new TutorialUiParts(root, hud, buff, fader);
        }

        // ---------- HUD ----------

        private static HudView BuildHud(Transform parent, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var hudRoot = UiFactory.Rect(parent, "Hud");
            UiFactory.Stretch(hudRoot);
            var hud = hudRoot.gameObject.AddComponent<HudView>();
            // Mọi phần tử nằm trong vùng an toàn (tai thỏ, thanh điều hướng).
            var rt = UiFactory.Rect(hudRoot, "SafeArea");
            UiFactory.Stretch(rt);
            rt.gameObject.AddComponent<SafeAreaFitter>();

            // Hàng trên cùng: [Xu] – [Điểm] – [Pause], cùng cao TopRowHeight, HorizontalLayoutGroup + 2 spacer co giãn
            // → khoảng cách đều, không chồng nhau ở mọi tỉ lệ dọc (tổng bề rộng cố định 770 + lề 60 << 960px canvas hẹp nhất).
            const float TopRowHeight = 130f;
            var topRow = UiFactory.Rect(rt, "TopRow");
            topRow.anchorMin = new Vector2(0f, 1f);
            topRow.anchorMax = new Vector2(1f, 1f);
            topRow.pivot = new Vector2(0.5f, 1f);
            topRow.offsetMin = new Vector2(30f, -30f - TopRowHeight);
            topRow.offsetMax = new Vector2(-30f, -30f);
            var rowLayout = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;
            rowLayout.spacing = 0f;

            // Xu: trái.
            var coinBox = UiFactory.Pill(topRow, "CoinBox");
            FixedSize(coinBox.gameObject, 260f, TopRowHeight);
            var coinIcon = UiFactory.Panel(coinBox.transform, "CoinIcon", Color.white, false);
            coinIcon.sprite = UiFactory.Role(roles, "UI_Icon_Coin");
            coinIcon.preserveAspect = true;
            UiFactory.Place(coinIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), Vector2.one * 76f);
            var coins = UiFactory.Text(coinBox.transform, "CoinsText", null, 60, Color.white, TextAlignmentOptions.MidlineRight);
            coins.text = "0";
            UiFactory.Place(coins.rectTransform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(140f, TopRowHeight));
            Spacer(topRow);

            // Điểm: giữa. Nhãn nhỏ phía trên, số lớn phía dưới, trong cùng một khung.
            var scorePlate = UiFactory.Pill(topRow, "ScorePlate");
            scorePlate.raycastTarget = false;
            FixedSize(scorePlate.gameObject, 380f, TopRowHeight);
            var scoreLabel = UiFactory.Text(scorePlate.transform, "ScoreLabel", "hud.score", 34, new Color(1f, 1f, 1f, 0.8f));
            UiFactory.Place(scoreLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(340f, 40f));
            var score = UiFactory.Text(scorePlate.transform, "ScoreText", null, 76, Color.white);
            score.text = "0";
            UiFactory.Place(score.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(360f, 86f));
            Spacer(topRow);

            // Tạm dừng: phải. Icon Pause của gói đã là nút có khung → PackButton (Pressed tối + thu 0.95, Disabled xám), không bọc khung kit.
            var pauseButton = UiFactory.PackButton(topRow, "PauseButton", UiFactory.Role(roles, "UI_Icon_Pause"), TopRowHeight);
            FixedSize(pauseButton.gameObject, TopRowHeight, TopRowHeight);

            // Kiểm tra: ở 1080x2340 (match 0.5) canvas rộng ≈ 978; màn dọc hẹp nhất hỗ trợ ≈ 9:21 → ≈ 925. Phải còn ≥ 40px/khe.
            var rowFixedWidth = 260f + 380f + TopRowHeight + 60f;
            var narrowestCanvasWidth = 920f;
            if (narrowestCanvasWidth - rowFixedWidth < 80f)
                Debug.LogError($"[GameUiBuilder] Hàng trên cùng quá rộng ({rowFixedWidth}px) cho canvas {narrowestCanvasWidth}px – các khung sẽ chạm nhau.");

            // Dưới hàng trên: nhãn ải → đồng hồ Speed Rush → combo (mỗi khung cách nhau 14px).
            var stagePlate = UiFactory.Pill(rt, "StagePlate");
            stagePlate.raycastTarget = false;
            UiFactory.Place(stagePlate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -176f), new Vector2(820f, 76f));
            var timerPlate = UiFactory.Pill(rt, "TimerPlate");
            timerPlate.raycastTarget = false;
            UiFactory.Place(timerPlate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -266f), new Vector2(300f, 110f));
            var comboPlate = UiFactory.Pill(rt, "ComboPlate");
            comboPlate.raycastTarget = false;
            UiFactory.Place(comboPlate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -390f), new Vector2(420f, 90f));
            var combo = UiFactory.Text(rt, "ComboText", null, 64, new Color(1f, 0.55f, 0.85f));
            UiFactory.Place(combo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -390f), new Vector2(600f, 90f));

            // Lượt phóng: trái dưới.
            var launchBox = UiFactory.Pill(rt, "LaunchBox");
            UiFactory.Place(launchBox.rectTransform, new Vector2(0f, 0f), new Vector2(30f, 30f), new Vector2(420f, 110f));
            var launchLabel = UiFactory.Text(launchBox.transform, "LaunchLabel", "hud.launches", 36, new Color(1f, 1f, 1f, 0.85f),
                TextAlignmentOptions.MidlineLeft);
            UiFactory.Place(launchLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(25f, 0f), new Vector2(250f, 80f));
            var launches = UiFactory.Text(launchBox.transform, "LaunchesText", null, 64, Color.white, TextAlignmentOptions.MidlineRight);
            launches.text = "0/0";
            UiFactory.Place(launches.rectTransform, new Vector2(1f, 0.5f), new Vector2(-25f, 0f), new Vector2(140f, 100f));

            // Nhãn "Khu Vườn – Ải n/4" dưới Combo; thanh tiến độ độ cao dọc mép phải, dưới nút Pause.
            var stageLabel = UiFactory.Text(rt, "StageLabel", null, 44, new Color(1f, 1f, 1f, 0.9f));
            UiFactory.Place(stageLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -184f), new Vector2(800f, 60f));
            BuildHeightBar(rt);

            // Đồng hồ Speed Rush: khung tối bo góc (TimerPlate, dựng ở trên) dưới nhãn ải; chỉ hiện ở ải Speed Rush,
            // ≤ speedRushWarningSeconds thì khung đỏ nhấp nháy (HudView).
            var timer = UiFactory.Text(timerPlate.transform, "TimerText", null, 84, Color.white);
            timer.text = "1:30";
            UiFactory.Place(timer.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 100f));
            // Lớp nền đỏ đậm (ô trắng bo góc, tô màu lúc chạy – KHÔNG dùng sprite Pill tối vì nhân màu lên nền tối sẽ mờ) thụt 4px,
            // nằm DƯỚI chữ số, + viền đỏ (Outline); cả hai tắt sẵn, HudView bật khi cảnh báo.
            var warnFill = UiFactory.Panel(timerPlate.transform, "WarnFill", Color.white, true);
            warnFill.raycastTarget = false;
            UiFactory.Stretch(warnFill.rectTransform);
            warnFill.rectTransform.offsetMin = new Vector2(4f, 4f);
            warnFill.rectTransform.offsetMax = new Vector2(-4f, -4f);
            warnFill.rectTransform.SetAsFirstSibling();
            warnFill.enabled = false;
            var warnBorder = timerPlate.gameObject.AddComponent<Outline>();
            warnBorder.useGraphicAlpha = false;
            warnBorder.enabled = false;
            EditorSerialized.Set(hud, "timerText", timer);
            EditorSerialized.Set(hud, "timerPlate", timerPlate);
            EditorSerialized.Set(hud, "timerWarnFill", warnFill);
            EditorSerialized.Set(hud, "timerWarnBorder", warnBorder);

            BuildBuffRow(rt, hud);

            EditorSerialized.Set(hud, "stageLabelText", stageLabel);
            EditorSerialized.Set(hud, "catalog", AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath));
            EditorSerialized.Set(hud, "scoreText", score);
            EditorSerialized.Set(hud, "coinsText", coins);
            EditorSerialized.Set(hud, "coinIcon", coinIcon);
            EditorSerialized.Set(hud, "comboText", combo);
            EditorSerialized.Set(hud, "comboBackdrop", comboPlate.gameObject);
            EditorSerialized.Set(hud, "launchesText", launches);
            EditorSerialized.Set(hud, "pauseButton", pauseButton);
            return hud;
        }

        /// <summary>Icon buff nhỏ (60px): tối đa 3 buff + khiên = 4 icon → hàng rộng 4×60 + 3×8 = 264px.</summary>
        private const float BuffChipSize = 60f;
        private const float BuffRowSpacing = 8f;
        private const float BuffRowWidth = 4f * BuffChipSize + 3f * BuffRowSpacing + 6f;

        /// <summary>
        /// Hàng icon buff nhỏ ở góc trên trái, ngay dưới thanh tên ải, cùng hàng với đồng hồ (bên trái đồng hồ) + mẫu icon (tắt sẵn)
        /// để HudView nhân bản. Không còn ở góc dưới trái nên không che bục/quái ở vùng chơi. Chiều rộng ≤ 270 để không chạm
        /// TimerPlate ở canvas hẹp nhất (≈ 920px: đồng hồ bắt đầu từ x≈310).
        /// </summary>
        private static void BuildBuffRow(RectTransform safeArea, HudView hud)
        {
            var row = UiFactory.Rect(safeArea, "BuffRow");
            UiFactory.Place(row, new Vector2(0f, 1f), new Vector2(30f, -(266f + (110f - BuffChipSize) * 0.5f)), new Vector2(BuffRowWidth, BuffChipSize));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.spacing = BuffRowSpacing;

            var template = BuildChip(row, "BuffChipTemplate");
            EditorSerialized.Set(hud, "buffRow", row);
            EditorSerialized.Set(hud, "buffChipTemplate", template.gameObject);

            // Khiên Legendary: mục đầu hàng, cùng kiểu icon + xN; HudView bật/tắt (ẩn hẳn khi x0).
            var shield = BuildChip(row, "ShieldChip");
            shield.transform.Find("Icon").GetComponent<Image>().sprite = IconChoices.Require(IconChoices.ShieldSlot);
            shield.transform.SetAsFirstSibling();
            EditorSerialized.Set(hud, "shieldChip", shield.gameObject);
        }

        private static Image BuildChip(RectTransform row, string name)
        {
            var chip = UiFactory.Pill(row, name);
            chip.rectTransform.sizeDelta = Vector2.one * BuffChipSize;
            chip.raycastTarget = false;
            var icon = UiFactory.Panel(chip.transform, "Icon", Color.white, false);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UiFactory.Place(icon.rectTransform, Center, Vector2.zero, Vector2.one * (BuffChipSize - 16f));
            var count = UiFactory.Text(chip.transform, "Count", null, 32, Color.white, TextAlignmentOptions.BottomRight);
            UiFactory.Place(count.rectTransform, new Vector2(1f, 0f), new Vector2(-4f, 2f), new Vector2(BuffChipSize, 30f));
            count.enableAutoSizing = true;
            count.fontSizeMax = 26;
            count.fontSizeMin = 16;
            chip.gameObject.SetActive(false);
            return chip;
        }


        // ---------- Chọn buff (sau ải 1–3) ----------

        private static readonly Vector2 BuffCardSize = new Vector2(880f, 400f);
        private const float BuffCardSpacing = 40f;
        private const int BuffCardCount = 3;
        private const float BuffTextLeft = 290f; // sau ô icon (40 + 220 + 30)
        private const float BuffTextRight = 40f;

        private static BuffChoicePanel BuildBuffChoice(Transform parent, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var overlay = UiFactory.Panel(parent, "BuffChoicePanel", new Color(0f, 0f, 0f, 0.96f), false); // gần đặc: che hẳn HUD phía sau
            UiFactory.Stretch(overlay.rectTransform);
            var panel = overlay.gameObject.AddComponent<BuffChoicePanel>();

            var title = UiFactory.Text(overlay.transform, "Title", "buff.choose.title", 90, new Color(1f, 0.85f, 0.3f));
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(900f, 130f));
            title.enableAutoSizing = true;
            title.fontSizeMax = 90;
            title.fontSizeMin = 50;

            // 3 thẻ to xếp dọc quanh tâm màn (chiều cao tổng 3×400 + 2×40 = 1280 < 1920).
            var cardViews = new SerializedCard[BuffCardCount];
            for (var i = 0; i < cardViews.Length; i++)
            {
                var y = (1 - i) * (BuffCardSize.y + BuffCardSpacing) - 60f;
                cardViews[i] = BuildBuffCard(overlay.transform, i, y);
            }

            var so = new SerializedObject(panel);
            var cards = so.FindProperty("cards");
            cards.arraySize = cardViews.Length;
            for (var i = 0; i < cardViews.Length; i++)
            {
                var element = cards.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("button").objectReferenceValue = cardViews[i].Button;
                element.FindPropertyRelative("icon").objectReferenceValue = cardViews[i].Icon;
                element.FindPropertyRelative("title").objectReferenceValue = cardViews[i].Title;
                element.FindPropertyRelative("description").objectReferenceValue = cardViews[i].Description;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var buffs = new System.Collections.Generic.List<Object>();
            foreach (var guid in AssetDatabase.FindAssets("t:RoguelikeBuff", new[] { RunDataBuilder.BuffsDir }))
                buffs.Add(AssetDatabase.LoadAssetAtPath<RoguelikeBuff>(AssetDatabase.GUIDToAssetPath(guid)));
            if (buffs.Count == 0) Debug.LogWarning("[GameUiBuilder] Chưa có asset Buff – chạy Poinpy/Build/Run Data rồi dựng lại Game UI.");
            EditorSerialized.SetObjects(panel, "pool", buffs.ToArray());

            overlay.gameObject.SetActive(false);
            return panel;
        }

        private struct SerializedCard
        {
            public Button Button;
            public Image Icon;
            public TMP_Text Title;
            public TMP_Text Description;
        }

        /// <summary>Thẻ buff = khung Card của kit (chạm: thu nhẹ + chữ lún như mọi nút); ô icon = Pill tối để icon màu nổi.</summary>
        private static SerializedCard BuildBuffCard(Transform parent, int index, float y)
        {
            var card = UiFactory.CardFrame(parent, $"BuffCard{index + 1}");
            UiFactory.Place(card.rectTransform, Center, new Vector2(0f, y), BuffCardSize);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            button.transition = Selectable.Transition.None;
            card.gameObject.AddComponent<UiButtonFeedback>();

            var plate = UiFactory.Pill(card.transform, "IconPlate");
            plate.raycastTarget = false;
            UiFactory.Place(plate.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, 0f), Vector2.one * 220f);
            var icon = UiFactory.Panel(plate.transform, "Icon", Color.white, false);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UiFactory.Place(icon.rectTransform, Center, Vector2.zero, Vector2.one * 170f);

            // Khối chữ (tên + mô tả) = VerticalLayoutGroup cao đúng bằng thẻ, căn GIỮA theo chiều dọc → thẳng hàng với ô icon;
            // mô tả 1 hay 2 dòng đều nằm giữa (chiều cao mô tả theo nội dung, không còn dồn lên trên).
            var textBlock = UiFactory.Rect(card.transform, "TextBlock");
            textBlock.anchorMin = Vector2.zero;
            textBlock.anchorMax = Vector2.one;
            textBlock.offsetMin = new Vector2(BuffTextLeft, 0f);
            textBlock.offsetMax = new Vector2(-BuffTextRight, 0f);
            var layout = textBlock.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 6f;

            var title = UiFactory.Text(textBlock, "Title", null, 64, Color.white, TextAlignmentOptions.MidlineLeft);
            title.raycastTarget = false;
            title.enableAutoSizing = true;
            title.fontSizeMax = 64;
            title.fontSizeMin = 38;
            var titleSize = title.gameObject.AddComponent<LayoutElement>();
            titleSize.minHeight = titleSize.preferredHeight = 80f;

            var description = UiFactory.Text(textBlock, "Description", null, 44, new Color(1f, 1f, 1f, 0.95f), TextAlignmentOptions.TopLeft);
            description.raycastTarget = false;
            description.enableWordWrapping = true;
            description.fontSize = 44; // cỡ cố định: autosize làm preferredHeight sai trong layout

            return new SerializedCard { Button = button, Icon = icon, Title = title, Description = description };
        }

        private static void FixedSize(GameObject go, float width, float height)
        {
            var element = go.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = width;
            element.minHeight = element.preferredHeight = height;
        }

        private static void Spacer(Transform row)
        {
            var go = UiFactory.Rect(row, "Spacer").gameObject;
            go.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        private const float HeightBarWidth = 22f;
        private const float HeightBarWallGap = 4f;

        /// <summary>
        /// Thanh độ cao mảnh: viền sáng + nền tối đục + phần đầy vàng sáng, rộng <see cref="HeightBarWidth"/>px, mép phải sát
        /// mép trong tường phải (neo theo tỉ lệ bề ngang nên đúng ở mọi aspect). Boss đung đưa cách tường ≥ bossWallMargin
        /// (≈ 40px với 0.5u) nên thanh nằm gọn trong khe đó, không đè thân boss.
        /// </summary>
        private static void BuildHeightBar(Transform parent)
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            var viewWidth = balance != null ? balance.levelWidth + balance.cameraWidthMargin : 12.4f;
            var innerHalf = balance != null ? balance.chunkWidthCells * 0.5f : 5f;
            var wallInnerX = 0.5f + innerHalf / viewWidth; // tỉ lệ bề ngang màn của mép trong tường phải

            var track = UiFactory.Panel(parent, "HeightBar", new Color(1f, 1f, 1f, 0.95f), true);
            var trackRt = track.rectTransform;
            trackRt.anchorMin = trackRt.anchorMax = new Vector2(wallInnerX, 0.5f);
            trackRt.pivot = new Vector2(1f, 0.5f);
            trackRt.anchoredPosition = new Vector2(-HeightBarWallGap, -60f);
            trackRt.sizeDelta = new Vector2(HeightBarWidth, 900f);
            if (balance != null)
            {
                var bossGapPx = balance.bossWallMargin / viewWidth * 920f; // canvas dọc hẹp nhất ≈ 920px
                if (HeightBarWallGap + HeightBarWidth > bossGapPx)
                    Debug.LogWarning($"[GameUiBuilder] Thanh độ cao ({HeightBarWallGap + HeightBarWidth}px) rộng hơn khe tường–boss ({bossGapPx:0}px).");
            }
            var inner = UiFactory.Panel(track.transform, "Inner", new Color(0.07f, 0.05f, 0.16f, 1f), true);
            inner.raycastTarget = false;
            UiFactory.Stretch(inner.rectTransform);
            inner.rectTransform.offsetMin = new Vector2(4f, 4f);
            inner.rectTransform.offsetMax = new Vector2(-4f, -4f);

            var fillImage = UiFactory.Panel(inner.transform, "Fill", new Color(1f, 0.82f, 0.15f, 1f), true);
            fillImage.raycastTarget = false;
            var fillRt = fillImage.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(1f, 0f);
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;

            var tick = UiFactory.Panel(inner.transform, "TickTemplate", new Color(0.35f, 0.9f, 1f, 1f), false);
            tick.raycastTarget = false;
            var tickRt = tick.rectTransform;
            tickRt.anchorMin = new Vector2(0f, 0.5f);
            tickRt.anchorMax = new Vector2(1f, 0.5f);
            tickRt.offsetMin = new Vector2(-4f, -3f);
            tickRt.offsetMax = new Vector2(4f, 3f);
            tick.gameObject.SetActive(false);

            var bar = track.gameObject.AddComponent<HeightProgressBar>();
            EditorSerialized.Set(bar, "fill", fillRt);
            EditorSerialized.Set(bar, "tickTemplate", tickRt);
        }

        private static void BuildFloatingLayer(Transform parent, StageSession session, HudView hud)
        {
            var layer = UiFactory.Rect(parent, "FloatingLayer");
            UiFactory.Stretch(layer);
            var spawner = layer.gameObject.AddComponent<FloatingTextSpawner>();
            EditorSerialized.Set(spawner, "layer", layer);
            EditorSerialized.Set(spawner, "session", session);

            // Coin bay về icon xu HUD: lớp riêng (trên chữ nổi) để coin không bị chữ che.
            var coinLayer = UiFactory.Rect(parent, "CoinFlyLayer");
            UiFactory.Stretch(coinLayer);
            var fly = coinLayer.gameObject.AddComponent<CoinFlyLayer>();
            EditorSerialized.Set(fly, "layer", coinLayer);
            EditorSerialized.Set(fly, "hud", hud);

            AddFeelDirector();
        }

        /// <summary>Gốc scene "Feel" (ngoài canvas, vì hạt là SpriteRenderer thế giới): <see cref="FeelDirector"/> tự tạo VfxPool + CameraShake + PlayerFeel lúc chạy.</summary>
        private static void AddFeelDirector()
        {
            foreach (var old in Object.FindObjectsOfType<FeelDirector>(true)) Object.DestroyImmediate(old.gameObject);
            new GameObject(FeelRootName).AddComponent<FeelDirector>();
        }

        // ---------- Dòng mục tiêu đầu ải ----------

        /// <summary>Banner giữa màn (dưới Pause/Hồi sinh, trên HUD), không nhận raycast.</summary>
        private static void BuildStageGoalBanner(Transform parent)
        {
            var plate = UiFactory.Pill(parent, "StageGoalBanner");
            plate.color = new Color(1f, 1f, 1f, 0.85f); // hơi trong để thấy cảnh phía sau (banner nằm giữa vùng chơi)
            plate.raycastTarget = false;
            UiFactory.Place(plate.rectTransform, Center, new Vector2(0f, 120f), new Vector2(900f, 190f));
            var group = plate.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var text = UiFactory.Text(plate.transform, "Label", null, 52, Color.white);
            UiFactory.Stretch(text.rectTransform);
            text.enableWordWrapping = true;
            text.enableAutoSizing = true;
            text.fontSizeMax = 52;
            text.fontSizeMin = 32;
            text.margin = new Vector4(40f, 16f, 40f, 16f);
            var label = text.gameObject.AddComponent<LocalizedText>();
            var banner = plate.gameObject.AddComponent<StageGoalBanner>();
            EditorSerialized.Set(banner, "label", label);
        }

        // ---------- Pause ----------

        private static PausePanel BuildPause(Transform parent, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var overlay = UiFactory.Panel(parent, "PausePanel", new Color(0f, 0f, 0f, 0.6f), false);
            UiFactory.Stretch(overlay.rectTransform);
            var panel = overlay.gameObject.AddComponent<PausePanel>();

            var card = UiFactory.Popup(overlay.transform, "Card");
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(820f, 960f));
            var title = UiFactory.Text(card.transform, "Title", "pause.title", 84, Color.white);
            title.rectTransform.sizeDelta = new Vector2(700f, 110f);
            // Không nút nào có icon: gói không có icon "chơi lại" và một popup phải đồng nhất (xem quy tắc icon trong UiFactory).
            var resume = UiFactory.Button(card.transform, "ResumeButton", "pause.resume", UiFactory.Orange, ButtonSize);
            var restart = UiFactory.Button(card.transform, "RestartButton", "pause.restart", UiFactory.Purple, ButtonSize);
            var settings = UiFactory.Button(card.transform, "SettingsButton", "hub.settings", UiButtonStyle.Green, ButtonSize);
            var home = UiFactory.Button(card.transform, "HomeButton", "pause.home", UiFactory.Blue, ButtonSize);
            UiFactory.Stack(card.rectTransform, 36f, 56f, 64f, title.rectTransform,
                (RectTransform)resume.transform, (RectTransform)restart.transform, (RectTransform)settings.transform, (RectTransform)home.transform);

            // Cài đặt: popup dùng chung với Hub, nằm SAU bảng Tạm dừng (phủ lên), không có "Xem lại hướng dẫn".
            var settingsPopup = SettingsUiBuilder.Build(parent, includeReplayTutorial: false, out var settingsClose, out _);
            settingsPopup.gameObject.SetActive(false);

            EditorSerialized.Set(panel, "resumeButton", resume);
            EditorSerialized.Set(panel, "restartButton", restart);
            EditorSerialized.Set(panel, "settingsButton", settings);
            EditorSerialized.Set(panel, "homeButton", home);
            EditorSerialized.Set(panel, "settingsPopup", settingsPopup);
            EditorSerialized.Set(panel, "settingsCloseButton", settingsClose);
            overlay.gameObject.SetActive(false);
            return panel;
        }

        // ---------- Hồi sinh ----------

        private static RevivePanel BuildRevive(Transform parent, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var overlay = UiFactory.Panel(parent, "RevivePanel", new Color(0f, 0f, 0f, 0.6f), false);
            UiFactory.Stretch(overlay.rectTransform);
            var panel = overlay.gameObject.AddComponent<RevivePanel>();

            // Nền đen mờ toàn màn hình; nội dung nằm trên thẻ đục để cảnh phía sau không làm rối chữ.
            var card = UiFactory.Popup(overlay.transform, "Card");
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(920f, 900f));
            var message = UiFactory.Text(card.transform, "Message", null, 64, Color.white);
            message.enableWordWrapping = true;
            message.rectTransform.sizeDelta = new Vector2(820f, 160f);
            // Vòng đếm ngược: nền mờ + vòng vàng rút dần theo giây còn lại, số nằm GIỮA vòng và vẽ sau cùng (trên cùng).
            // Sprite vòng là asset trong UI kit (sprite sinh lúc chạy không lưu được vào scene → Unity vẽ ô vuông đặc).
            var countdownRoot = UiFactory.Rect(card.transform, "CountdownRoot");
            countdownRoot.sizeDelta = Vector2.one * 320f;
            var ringSprite = UiFactory.Skin.Get(UiSkinSlot.Ring);
            var ringTrack = UiFactory.Panel(countdownRoot, "RingTrack", new Color(1f, 1f, 1f, 0.16f), false);
            ringTrack.sprite = ringSprite;
            ringTrack.raycastTarget = false;
            UiFactory.Place(ringTrack.rectTransform, Center, Vector2.zero, Vector2.one * 320f);
            var ring = UiFactory.Panel(countdownRoot, "Ring", new Color(1f, 0.85f, 0.3f), false);
            ring.sprite = ringSprite;
            ring.raycastTarget = false;
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;
            ring.fillAmount = 1f;
            UiFactory.Place(ring.rectTransform, Center, Vector2.zero, Vector2.one * 320f);
            var countdown = UiFactory.Text(countdownRoot, "Countdown", null, 170, Color.white);
            UiFactory.Place(countdown.rectTransform, Center, Vector2.zero, Vector2.one * 220f);
            countdown.fontStyle = FontStyles.Bold;

            // Cả 3 nút cùng bề rộng; chữ tự co nếu dài.
            var revive = UiFactory.Button(card.transform, "ReviveButton", "revive.watch", UiFactory.Orange, ReviveButtonSize);
            var restart = UiFactory.Button(card.transform, "RestartButton", "revive.restart", UiFactory.Purple, ReviveButtonSize);
            var home = UiFactory.Button(card.transform, "HomeButton", "revive.home", UiFactory.Blue, ReviveButtonSize);
            UiFactory.Stack(card.rectTransform, 30f, 50f, 60f, message.rectTransform, countdownRoot,
                (RectTransform)revive.transform, (RectTransform)restart.transform, (RectTransform)home.transform);

            EditorSerialized.Set(panel, "overlay", overlay);
            EditorSerialized.Set(panel, "messageText", message);
            EditorSerialized.Set(panel, "countdownText", countdown);
            EditorSerialized.Set(panel, "countdownRing", ring);
            EditorSerialized.Set(panel, "countdownRoot", countdownRoot.gameObject);
            EditorSerialized.Set(panel, "card", card.rectTransform);
            EditorSerialized.Set(panel, "reviveButton", revive);
            EditorSerialized.Set(panel, "restartButton", restart);
            EditorSerialized.Set(panel, "homeButton", home);
            overlay.gameObject.SetActive(false);
            return panel;
        }

        // ---------- Game Over ----------

        private static GameOverPanel BuildGameOver(Transform parent, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var overlay = UiFactory.Panel(parent, "GameOverPanel", new Color(0f, 0f, 0f, 0.7f), false);
            UiFactory.Stretch(overlay.rectTransform);
            var panel = overlay.gameObject.AddComponent<GameOverPanel>();

            var card = UiFactory.Popup(overlay.transform, "Card");
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(860f, 1000f));
            var title = UiFactory.Text(card.transform, "Title", "gameover.title", 100, new Color(1f, 0.45f, 0.5f));
            title.rectTransform.sizeDelta = new Vector2(760f, 130f);
            var score = UiFactory.Text(card.transform, "ScoreText", null, 60, Color.white);
            score.rectTransform.sizeDelta = new Vector2(800f, 90f);
            var coins = UiFactory.Text(card.transform, "CoinsText", null, 60, new Color(1f, 0.85f, 0.3f));
            coins.rectTransform.sizeDelta = new Vector2(800f, 90f);
            var restart = UiFactory.Button(card.transform, "RestartButton", "gameover.restart", UiFactory.Orange, ButtonSize);
            var home = UiFactory.Button(card.transform, "HomeButton", "gameover.home", UiFactory.Blue, ButtonSize);
            UiFactory.Stack(card.rectTransform, 36f, 60f, 70f, title.rectTransform, score.rectTransform, coins.rectTransform,
                (RectTransform)restart.transform, (RectTransform)home.transform);

            var record = BuildNewRecordBadge(card.rectTransform);

            EditorSerialized.Set(panel, "scoreText", score);
            EditorSerialized.Set(panel, "coinsText", coins);
            EditorSerialized.Set(panel, "restartButton", restart);
            EditorSerialized.Set(panel, "homeButton", home);
            EditorSerialized.Set(panel, "newRecordBadge", record);
            overlay.gameObject.SetActive(false);
            return panel;
        }

        /// <summary>
        /// Ruy băng "Kỷ lục mới!" nằm NGAY TRÊN mép trên thẻ (không thuộc VerticalLayoutGroup của thẻ → không đổi chiều cao thẻ,
        /// không đè tiêu đề). Mặc định tắt; Show(newRecord) bật.
        /// </summary>
        private static GameObject BuildNewRecordBadge(RectTransform card)
        {
            var pill = UiFactory.Pill(card, "NewRecordBadge");
            UiFactory.Place(pill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 110f), new Vector2(620f, 96f));
            pill.raycastTarget = false;
            pill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var label = UiFactory.Text(pill.transform, "Label", "record.new", 56, new Color(1f, 0.85f, 0.3f));
            UiFactory.Stretch(label.rectTransform);
            label.enableAutoSizing = true;
            label.fontSizeMax = 56;
            label.fontSizeMin = 30;
            label.margin = new Vector4(20f, 0f, 20f, 0f);
            pill.gameObject.SetActive(false);
            return pill.gameObject;
        }

        // ---------- Thắng trọn run ----------

        private static RunCompletePanel BuildRunComplete(Transform parent, System.Collections.Generic.IReadOnlyDictionary<string, string> roles)
        {
            var overlay = UiFactory.Panel(parent, "RunCompletePanel", new Color(0f, 0f, 0f, 0.7f), false);
            UiFactory.Stretch(overlay.rectTransform);
            var panel = overlay.gameObject.AddComponent<RunCompletePanel>();

            var card = UiFactory.Popup(overlay.transform, "Card");
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(860f, 1100f));
            var title = UiFactory.Text(card.transform, "Title", "runcomplete.title", 100, new Color(1f, 0.85f, 0.3f));
            title.rectTransform.sizeDelta = new Vector2(780f, 130f);
            var score = UiFactory.Text(card.transform, "ScoreText", null, 60, Color.white);
            score.rectTransform.sizeDelta = new Vector2(800f, 90f);
            var coins = UiFactory.Text(card.transform, "CoinsText", null, 60, new Color(1f, 0.85f, 0.3f));
            coins.rectTransform.sizeDelta = new Vector2(800f, 90f);
            var badges = UiFactory.Text(card.transform, "BadgesText", null, 60, new Color(0.6f, 0.9f, 1f));
            badges.rectTransform.sizeDelta = new Vector2(800f, 90f);
            var restart = UiFactory.Button(card.transform, "RestartButton", "runcomplete.restart", UiFactory.Orange, ButtonSize);
            var home = UiFactory.Button(card.transform, "HomeButton", "runcomplete.home", UiFactory.Blue, ButtonSize);
            UiFactory.Stack(card.rectTransform, 36f, 60f, 70f, title.rectTransform, score.rectTransform, coins.rectTransform,
                badges.rectTransform, (RectTransform)restart.transform, (RectTransform)home.transform);

            EditorSerialized.Set(panel, "scoreText", score);
            EditorSerialized.Set(panel, "coinsText", coins);
            var record = BuildNewRecordBadge(card.rectTransform);

            EditorSerialized.Set(panel, "badgesText", badges);
            EditorSerialized.Set(panel, "restartButton", restart);
            EditorSerialized.Set(panel, "homeButton", home);
            EditorSerialized.Set(panel, "newRecordBadge", record);
            overlay.gameObject.SetActive(false);
            return panel;
        }

        // ---------- Fader (trên cùng, phủ toàn màn) ----------

        private static ScreenFader BuildFader(Transform parent)
        {
            var image = UiFactory.Panel(parent, "ScreenFader", Color.black, false);
            UiFactory.Stretch(image.rectTransform);
            image.raycastTarget = true;
            image.gameObject.AddComponent<CanvasGroup>().alpha = 0f; // RunDirector tự bật đen lúc vào ải 1
            var fader = image.gameObject.AddComponent<ScreenFader>();
            image.transform.SetAsLastSibling();
            return fader;
        }

        // ---------- Quảng cáo giả ----------

        private static GameObject BuildAdOverlay(Transform parent)
        {
            var overlay = UiFactory.Panel(parent, "FakeAdPanel", new Color(0f, 0f, 0f, 0.92f), false);
            UiFactory.Stretch(overlay.rectTransform);
            var text = UiFactory.Text(overlay.transform, "WatchingText", "ad.watching", 80, Color.white);
            UiFactory.Place(text.rectTransform, Center, Vector2.zero, new Vector2(900f, 140f));

            overlay.gameObject.SetActive(false);
            return overlay.gameObject;
        }
    }
}
