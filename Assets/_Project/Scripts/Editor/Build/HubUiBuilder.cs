using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Meta;
using Poinpy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// UI của Hub (canvas 1080×1920, match 0.5): top bar, màn Home (tên skin + khung buff), 3 màn con (Gacha, Shop, Tủ đồ),
    /// bottom bar 5 ô, popup (chế độ, cài đặt, xác nhận) và Toast. Mọi khối xếp bằng LayoutGroup/anchor, không toạ độ chồng nhau.
    /// </summary>
    internal static class HubUiBuilder
    {
        // Kích thước dùng chung, cũng là cơ sở của HubLayoutTests (canvas hẹp nhất hỗ trợ ≈ 920px).
        public const float TopBarHeight = 120f;
        public const float BottomBarHeight = 190f;
        public const float SideMargin = 24f;
        public const float TabWidth = 136f;
        public const float PlayWidth = 250f;
        public const float TabSpacing = 8f;

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Color ScreenBackground = new Color(0.13f, 0.09f, 0.27f, 1f);

        public static void Build(Transform canvas, IReadOnlyDictionary<string, string> roles, GameObject previewRoot,
            GameBalance balance, SkinCatalog catalog, RarityTheme theme)
        {
            var root = UiFactory.Rect(canvas, "Hub");
            UiFactory.Stretch(root);
            var hub = root.gameObject.AddComponent<HubController>();

            // Nền 3 màn con (đặc, phủ cả tai thỏ); nội dung bên trong vùng an toàn. Home không có nền (thấy bệ 3D phía sau).
            var gacha = HubGachaUiBuilder.Build(root, roles, catalog, theme, balance, out var gachaBack);
            var shop = HubCollectionUiBuilder.BuildShop(root, roles, catalog, theme, balance, out var shopBack);
            var wardrobe = HubCollectionUiBuilder.BuildWardrobe(root, roles, catalog, theme, balance, out var wardrobeBack);
            var tutorial = HubTutorialUiBuilder.Build(root, out var tutorialBack);
            var ranking = HubRankingUiBuilder.Build(root, roles, out var rankingBack);

            var safe = UiFactory.Rect(root, "SafeArea");
            UiFactory.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var home = BuildHome(safe, balance, catalog, theme);
            var topBar = BuildTopBar(safe, roles);
            var bottomBar = BuildBottomBar(safe, roles, out var tabs);

            var mode = BuildModePopup(root, out var solo, out var coop, out var modeClose);
            var settings = SettingsUiBuilder.Build(root, includeReplayTutorial: true, out var settingsClose, out var replayTutorial);
            var rateTable = HubGachaUiBuilder.BuildRateTable(root);
            EditorSerialized.Set(gacha.GetComponent<GachaScreen>(), "rateTable", rateTable);
            var confirm = BuildConfirmPopup(root);
            var toast = BuildToast(root);

            EditorSerialized.Set(hub, "topBar", topBar);
            EditorSerialized.Set(hub, "bottomBar", bottomBar.gameObject);
            EditorSerialized.Set(hub, "previewRoot", previewRoot);
            EditorSerialized.SetObjects(hub, "screens", new Object[] { home.gameObject, gacha, shop, wardrobe, tutorial, ranking });
            EditorSerialized.SetObjects(hub, "backButtons", new Object[] { gachaBack, shopBack, wardrobeBack, tutorialBack, rankingBack });
            var rankingDot = UiFactory.Panel(tabs[4].transform, "NotifyDot", new Color(0.95f, 0.15f, 0.2f), true);
            rankingDot.raycastTarget = false;
            UiFactory.Place(rankingDot.rectTransform, new Vector2(1f, 1f), new Vector2(-8f, -8f), Vector2.one * 32f);
            rankingDot.gameObject.SetActive(false);
            EditorSerialized.Set(hub, "rankingDot", rankingDot.gameObject);
            EditorSerialized.Set(hub, "gachaTab", tabs[0]);
            EditorSerialized.Set(hub, "shopTab", tabs[1]);
            EditorSerialized.Set(hub, "playButton", tabs[2]);
            EditorSerialized.Set(hub, "wardrobeTab", tabs[3]);
            EditorSerialized.Set(hub, "rankingTab", tabs[4]);
            EditorSerialized.Set(hub, "modePopup", mode);
            EditorSerialized.Set(hub, "soloButton", solo);
            EditorSerialized.Set(hub, "coopButton", coop);
            EditorSerialized.Set(hub, "modeCloseButton", modeClose);
            EditorSerialized.Set(hub, "settingsPopup", settings);
            EditorSerialized.Set(hub, "settingsCloseButton", settingsClose);
            EditorSerialized.Set(hub, "replayTutorialButton", replayTutorial);
            EditorSerialized.Set(hub, "confirmPopup", confirm);
            EditorSerialized.Set(hub, "rateTablePopup", rateTable);
            EditorSerialized.Set(hub, "toast", toast);

            home.gameObject.SetActive(true);
            gacha.SetActive(false);
            shop.SetActive(false);
            wardrobe.SetActive(false);
            tutorial.SetActive(false);
            ranking.SetActive(false);
            mode.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);
            toast.gameObject.SetActive(false);
        }

        // ---------- Top bar ----------

        private static HubTopBar BuildTopBar(RectTransform safe, IReadOnlyDictionary<string, string> roles)
        {
            var row = UiFactory.Rect(safe, "TopBar");
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(SideMargin, -24f - TopBarHeight);
            row.offsetMax = new Vector2(-SideMargin, -24f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.spacing = 14f;
            var bar = row.gameObject.AddComponent<HubTopBar>();

            var coins = BuildCounter(row, "CoinBox", UiFactory.Role(roles, "UI_Icon_Coin"), 300f);
            var badges = BuildCounter(row, "BadgeBox", UiFactory.Role(roles, "UI_Icon_Star"), 260f);

            var spacer = UiFactory.Rect(row, "Spacer");
            var spacerElement = spacer.gameObject.AddComponent<LayoutElement>();
            spacerElement.flexibleWidth = 1f;
            spacerElement.minWidth = 0f;

            // Icon Cài đặt của gói đã là nút có khung → dùng thẳng (PackButton), không bọc khung kit.
            var settingsButton = UiFactory.PackButton(row, "SettingsButton", UiFactory.Role(roles, "UI_Icon_Settings"), TopBarHeight);
            Size(settingsButton.gameObject, TopBarHeight, TopBarHeight);

            EditorSerialized.Set(bar, "coinsText", coins);
            EditorSerialized.Set(bar, "badgesText", badges);
            EditorSerialized.Set(bar, "settingsButton", settingsButton);

            // Kiểm tra bề rộng: 300 + 260 + 120 + 2×14 + 2×24 = 756 ≪ canvas hẹp nhất ≈ 920.
            var needed = 300f + 260f + TopBarHeight + 28f + 2f * SideMargin;
            if (920f - needed < 100f) Debug.LogError($"[HubUiBuilder] Top bar quá rộng ({needed}px) cho canvas 920px.");
            return bar;
        }

        /// <summary>Ô [icon][số] cố định bề rộng; số tự co khi dài (CoinFormat đã rút gọn 12.5K, 1.2M) nên không đè icon.</summary>
        private static TMP_Text BuildCounter(Transform parent, string name, Sprite icon, float width)
        {
            var box = UiFactory.Pill(parent, name);
            Size(box.gameObject, width, TopBarHeight);
            var iconImage = UiFactory.Panel(box.transform, "Icon", Color.white, false);
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            UiFactory.Place(iconImage.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), Vector2.one * 76f);
            var text = UiFactory.Text(box.transform, "Value", null, 60, Color.white, TextAlignmentOptions.MidlineRight);
            text.text = "0";
            text.enableAutoSizing = true;
            text.fontSizeMax = 60;
            text.fontSizeMin = 30;
            var rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(110f, 0f); // chừa chỗ icon
            rt.offsetMax = new Vector2(-24f, 0f);
            return text;
        }

        // ---------- Home ----------

        private static RectTransform BuildHome(RectTransform safe, GameBalance balance, SkinCatalog catalog, RarityTheme theme)
        {
            var home = UiFactory.Rect(safe, "Home");
            UiFactory.Stretch(home);

            // Tên + độ hiếm dưới bệ (bệ ở ~37–42% chiều cao màn), khung buff ngay dưới, trên bottom bar.
            var bottom = BottomBarHeight + 24f;
            var buffHeight = 280f; // tối đa 3 dòng (Legendary: coin, lượt, khiên)
            var buffBottom = bottom + 20f;
            var namePlateBottom = buffBottom + buffHeight + 16f;

            var frame = BuildRarityFrame(home, "NamePlate", new Vector2(640f, 140f), out var inner);
            UiFactory.Place((RectTransform)frame.transform, new Vector2(0.5f, 0f), new Vector2(0f, namePlateBottom), new Vector2(640f, 140f));
            var nameText = UiFactory.Text(inner, "Name", null, 62, Color.white);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMax = 62;
            nameText.fontSizeMin = 36;
            UiFactory.Place(nameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(580f, 76f));
            var rarityText = UiFactory.Text(inner, "Rarity", null, 38, Color.white);
            UiFactory.Place(rarityText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(580f, 48f));

            var panel = BuildBuffPanel(home, "BuffPanel", 44, 64f, new RectOffset(30, 30, 24, 24), 10f);
            UiFactory.Place((RectTransform)panel.transform, new Vector2(0.5f, 0f), new Vector2(0f, buffBottom), new Vector2(640f, buffHeight));
            EditorSerialized.SetBool(panel, "collapseToContent", true); // "Không có buff" không để khung 280px trống

            var info = home.gameObject.AddComponent<HubSkinInfo>();
            EditorSerialized.Set(info, "nameText", nameText);
            EditorSerialized.Set(info, "rarityText", rarityText);
            EditorSerialized.Set(info, "rarityFrame", frame);
            EditorSerialized.Set(info, "buffPanel", panel);
            EditorSerialized.Set(info, "balance", balance);
            EditorSerialized.Set(info, "catalog", catalog);
            EditorSerialized.Set(info, "theme", theme);
            return home;
        }

        /// <summary>Khung buff: nền tối + cột dòng chữ (tối đa 4 loại buff) + dòng "Không có buff". Dùng ở Home và Tủ đồ.</summary>
        public static SkinBuffPanel BuildBuffPanel(Transform parent, string name, int fontSize, float lineHeight, RectOffset padding, float spacing)
        {
            var buffBox = UiFactory.Pill(parent, name);
            buffBox.raycastTarget = false;
            var layout = buffBox.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = padding;
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var lines = new TMP_Text[4]; // đủ cho 4 loại buff (Coin, Height, Launch, Shield)
            for (var i = 0; i < lines.Length; i++)
            {
                lines[i] = BuffLine(buffBox.transform, "Line" + i, fontSize, lineHeight);
                lines[i].gameObject.SetActive(false);
            }
            var none = BuffLine(buffBox.transform, "None", fontSize, lineHeight);
            none.color = new Color(1f, 1f, 1f, 0.6f);
            var panel = buffBox.gameObject.AddComponent<SkinBuffPanel>();
            EditorSerialized.SetObjects(panel, "lines", lines);
            EditorSerialized.Set(panel, "noneLine", none);
            return panel;
        }

        private static TMP_Text BuffLine(Transform parent, string name, int fontSize, float lineHeight)
        {
            var text = UiFactory.Text(parent, name, null, fontSize, Color.white);
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = Mathf.RoundToInt(fontSize * 0.64f);
            var element = text.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = lineHeight;
            return text;
        }

        /// <summary>Khung độ hiếm: Glow (sau) → Frame (viền) → Inner (nền tối, nội dung đặt vào). Dùng chung mọi màn.</summary>
        public static RarityFrame BuildRarityFrame(Transform parent, string name, Vector2 size, out RectTransform inner)
        {
            var root = UiFactory.Rect(parent, name);
            root.sizeDelta = size;
            var glow = UiFactory.Panel(root, "Glow", Color.clear, true);
            UiFactory.Stretch(glow.rectTransform);
            glow.raycastTarget = false;
            var frame = UiFactory.Panel(root, "Frame", Color.white, true);
            UiFactory.Stretch(frame.rectTransform);
            frame.raycastTarget = false;
            var body = UiFactory.Panel(root, "Inner", new Color(0.12f, 0.08f, 0.25f, 1f), true);
            UiFactory.Stretch(body.rectTransform);
            body.rectTransform.offsetMin = new Vector2(6f, 6f);
            body.rectTransform.offsetMax = new Vector2(-6f, -6f);
            body.raycastTarget = false;
            var component = root.gameObject.AddComponent<RarityFrame>();
            EditorSerialized.Set(component, "frame", frame);
            EditorSerialized.Set(component, "glow", glow);
            inner = body.rectTransform;
            return component;
        }

        // ---------- Bottom bar ----------

        private static RectTransform BuildBottomBar(RectTransform safe, IReadOnlyDictionary<string, string> roles, out Button[] tabs)
        {
            var row = UiFactory.Rect(safe, "BottomBar");
            row.anchorMin = new Vector2(0f, 0f);
            row.anchorMax = new Vector2(1f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.offsetMin = new Vector2(SideMargin, 24f);
            row.offsetMax = new Vector2(-SideMargin, 24f + BottomBarHeight);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            layout.spacing = TabSpacing;

            // Gacha · Shop · [PLAY] · Tủ đồ · Xếp hạng. Play to nhất, nằm giữa, cao hơn các ô còn lại.
            tabs = new[]
            {
                Tab(row, "GachaButton", "hub.gacha", UiFactory.Purple, TabWidth, 150f, UiFactory.Role(roles, "UI_Icon_Gacha")),
                Tab(row, "ShopButton", "hub.shop", UiFactory.Blue, TabWidth, 150f, UiFactory.Role(roles, "UI_Icon_Shop")),
                Tab(row, "PlayButton", "hub.play", UiFactory.Orange, PlayWidth, BottomBarHeight, null),
                Tab(row, "WardrobeButton", "hub.wardrobe", UiFactory.Blue, TabWidth, 150f, UiFactory.Role(roles, "UI_Icon_Wardrobe")),
                Tab(row, "RankingButton", "hub.ranking", UiFactory.Purple, TabWidth, 150f, UiFactory.Role(roles, "UI_Icon_Ranking")),
            };
            tabs[2].GetComponentInChildren<TMP_Text>().fontStyle = FontStyles.Bold;

            var needed = 4f * TabWidth + PlayWidth + 4f * TabSpacing + 2f * SideMargin;
            if (920f - needed < 0f) Debug.LogError($"[HubUiBuilder] Bottom bar quá rộng ({needed}px) cho canvas 920px.");
            return row;
        }

        /// <summary>Ô bottom bar: icon TRƠN (không khung) cỡ ~55% bề rộng ở trên, nhãn nhỏ ở dưới; riêng Play chỉ có chữ lớn.</summary>
        private static Button Tab(Transform parent, string name, string key, Color color, float width, float height, Sprite icon)
        {
            var button = UiFactory.Button(parent, name, key, color, new Vector2(width, height));
            Size(button.gameObject, width, height);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.fontSizeMax = width > 200f ? 56 : 30; // cỡ chữ theo ô; tự co nếu tên dài
            label.fontSizeMin = 20;
            label.fontSize = label.fontSizeMax;
            label.margin = new Vector4(6f, 0f, 6f, UiFactory.ButtonLabelLift);
            if (icon == null) return button;

            const float labelHeight = 44f;
            var lift = UiFactory.ButtonLabelLift;
            var labelRt = label.rectTransform;
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(1f, 0f);
            labelRt.pivot = new Vector2(0.5f, 0f);
            labelRt.offsetMin = new Vector2(0f, lift + 6f);
            labelRt.offsetMax = new Vector2(0f, lift + 6f + labelHeight);
            label.margin = new Vector4(4f, 0f, 4f, 0f);
            label.fontStyle = FontStyles.Bold;

            var iconRt = UiFactory.Rect(button.transform, "Icon");
            var iconImage = iconRt.gameObject.AddComponent<Image>();
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            var iconSize = height - lift - labelHeight - 22f;
            UiFactory.Place(iconRt, new Vector2(0.5f, 1f), new Vector2(0f, -10f), Vector2.one * iconSize);
            return button;
        }

        // ---------- Popup ----------

        private static PopupAnimator BuildModePopup(Transform parent, out Button solo, out Button coop, out Button close)
        {
            var overlay = UiFactory.Panel(parent, "ModePopup", new Color(0f, 0f, 0f, 0.65f), false);
            UiFactory.Stretch(overlay.rectTransform);
            overlay.gameObject.AddComponent<CanvasGroup>();
            var card = UiFactory.Popup(overlay.transform, "Card");
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(840f, 900f));

            var buttonSize = new Vector2(660f, 180f);
            var title = UiFactory.Text(card.transform, "Title", "mode.title", 80, Color.white);
            title.rectTransform.sizeDelta = new Vector2(740f, 110f);
            solo = UiFactory.Button(card.transform, "SoloButton", "mode.solo", UiFactory.Orange, buttonSize);
            coop = UiFactory.Button(card.transform, "CoopButton", "mode.coop", UiFactory.Purple, buttonSize);
            var soon = UiFactory.Text(card.transform, "ComingSoon", "mode.coming_soon", 40, new Color(1f, 1f, 1f, 0.75f));
            soon.rectTransform.sizeDelta = new Vector2(600f, 56f);
            close = UiFactory.Button(card.transform, "CloseButton", "common.close", UiFactory.Blue, new Vector2(500f, 130f));
            UiFactory.Stack(card.rectTransform, 36f, 60f, 60f, title.rectTransform, (RectTransform)solo.transform,
                (RectTransform)coop.transform, soon.rectTransform, (RectTransform)close.transform);
            return Animator(overlay.gameObject, card.rectTransform);
        }

        internal static ConfirmPopup BuildConfirmPopup(Transform parent)
        {
            var overlay = UiFactory.Panel(parent, "ConfirmPopup", new Color(0f, 0f, 0f, ConfirmPopup.OverlayAlpha), false);
            UiFactory.Stretch(overlay.rectTransform);
            overlay.gameObject.AddComponent<CanvasGroup>();
            var card = UiFactory.Popup(overlay.transform, "Card");
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(840f, 600f));

            var message = UiFactory.Text(card.transform, "Message", null, 54, Color.white);
            message.enableWordWrapping = true;
            message.rectTransform.sizeDelta = new Vector2(740f, 200f);
            var row = UiFactory.Rect(card.transform, "Buttons");
            row.sizeDelta = new Vector2(740f, 130f);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 40f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = false;
            var yes = UiFactory.Button(row, "YesButton", "common.yes", UiFactory.Orange, new Vector2(350f, 130f));
            var no = UiFactory.Button(row, "NoButton", "common.no", UiFactory.Blue, new Vector2(350f, 130f));
            UiFactory.Stack(card.rectTransform, 60f, 70f, 60f, message.rectTransform, row);

            var animator = Animator(overlay.gameObject, card.rectTransform);
            var confirm = overlay.gameObject.AddComponent<ConfirmPopup>();
            EditorSerialized.Set(confirm, "message", message);
            EditorSerialized.Set(confirm, "yesButton", yes);
            EditorSerialized.Set(confirm, "noButton", no);
            return confirm;
        }

        private static Toast BuildToast(Transform parent)
        {
            var plate = UiFactory.Pill(parent, "Toast");
            plate.raycastTarget = false;
            // Trên bottom bar (24 + 190 + khe), ở giữa ngang.
            UiFactory.Place(plate.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, BottomBarHeight + 24f + 40f), new Vector2(680f, 100f));
            plate.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var label = UiFactory.Text(plate.transform, "Label", null, 46, Color.white);
            label.enableAutoSizing = true;
            label.fontSizeMax = 46;
            label.fontSizeMin = 28;
            UiFactory.Stretch(label.rectTransform);
            label.margin = new Vector4(24f, 0f, 24f, 0f);
            var toast = plate.gameObject.AddComponent<Toast>();
            EditorSerialized.Set(toast, "label", label);
            return toast;
        }

        private static PopupAnimator Animator(GameObject overlay, RectTransform content)
        {
            var animator = overlay.AddComponent<PopupAnimator>();
            EditorSerialized.Set(animator, "content", content);
            return animator;
        }

        private static void Size(GameObject go, float width, float height)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = width;
            element.minHeight = element.preferredHeight = height;
        }
    }
}
