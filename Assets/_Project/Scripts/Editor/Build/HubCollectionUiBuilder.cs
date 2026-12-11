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
    /// Màn Tủ đồ và Shop của Hub: tiêu đề + Back cùng một hàng dưới top bar, lưới ô skin trong ScrollRect (cột cố định,
    /// ô to đủ bấm). Kích thước lưới tính cho canvas hẹp nhất hỗ trợ ≈ 920px (viewport 872px).
    /// </summary>
    internal static class HubCollectionUiBuilder
    {
        // Hàng Back + tiêu đề nằm ngay dưới top bar (24 + 120 + 24).
        public const float RowTop = 24f + HubUiBuilder.TopBarHeight + 24f;
        public const float RowHeight = 110f;
        public const float BackWidth = 260f;
        public const float HeaderGap = 20f;
        public const float WardrobeHeaderHeight = 540f;
        public const float WardrobePreviewSize = 460f;

        public static readonly Vector2 ShopCell = new Vector2(400f, 470f);
        public static readonly Vector2 WardrobeCell = new Vector2(270f, 310f);
        public const float ShopSpacing = 24f;
        public const float WardrobeSpacing = 16f;
        public const int GridSidePadding = 12;

        private static readonly Color ScreenBackground = new Color(0.13f, 0.09f, 0.27f, 1f);
        private static readonly Color PoseBackdrop = new Color(1f, 1f, 1f, 0.06f);
        private static readonly Color Gold = new Color(1f, 0.78f, 0.2f, 1f);
        private static readonly Color DarkGold = new Color(0.85f, 0.6f, 0.1f, 1f);

        // ---------- Shop ----------

        public static GameObject BuildShop(Transform root, IReadOnlyDictionary<string, string> roles, SkinCatalog catalog,
            RarityTheme theme, GameBalance balance, out Button back)
        {
            var screen = BuildFrameScreen(root, "ShopScreen", "hub.shop", out var content, out back);
            var top = RowTop + RowHeight + HeaderGap;
            var grid = BuildGrid(content, top, ShopCell, 2, ShopSpacing, out var viewport);

            var cards = new List<SkinCardView>();
            foreach (var skin in catalog.Skins)
                cards.Add(BuildCard(grid, "Card_" + skin.skinId, ShopCell, true, UiFactory.Role(roles, "UI_Icon_Coin")));

            var equipNow = UiFactory.Button(content, "EquipNowButton", "wardrobe.equip_now", UiFactory.Orange, new Vector2(680f, RowHeight));
            UiFactory.Place((RectTransform)equipNow.transform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(680f, RowHeight));

            var component = screen.AddComponent<ShopScreen>();
            EditorSerialized.SetObjects(component, "cards", cards.ToArray());
            EditorSerialized.Set(component, "viewport", viewport);
            EditorSerialized.Set(component, "equipNowBar", equipNow.gameObject);
            EditorSerialized.Set(component, "equipNowButton", equipNow);
            EditorSerialized.Set(component, "balance", balance);
            EditorSerialized.Set(component, "catalog", catalog);
            EditorSerialized.Set(component, "theme", theme);
            equipNow.gameObject.SetActive(false);
            return screen;
        }

        // ---------- Tủ đồ ----------

        public static GameObject BuildWardrobe(Transform root, IReadOnlyDictionary<string, string> roles, SkinCatalog catalog,
            RarityTheme theme, GameBalance balance, out Button back)
        {
            var screen = BuildFrameScreen(root, "WardrobeScreen", "hub.wardrobe", out var content, out back);
            var headerTop = RowTop + RowHeight + HeaderGap;

            var header = UiFactory.Rect(content, "Header");
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(HubUiBuilder.SideMargin, -(headerTop + WardrobeHeaderHeight));
            header.offsetMax = new Vector2(-HubUiBuilder.SideMargin, -headerTop);

            // Trái: khung xem trước chạy Idle.
            var previewFrame = HubUiBuilder.BuildRarityFrame(header, "PreviewFrame", Vector2.one * WardrobePreviewSize, out var previewInner);
            UiFactory.Place((RectTransform)previewFrame.transform, new Vector2(0f, 1f), new Vector2(0f, -10f), Vector2.one * WardrobePreviewSize);
            var preview = UiFactory.Panel(previewInner, "Preview", Color.white, false);
            UiFactory.Stretch(preview.rectTransform);
            preview.rectTransform.offsetMin = new Vector2(24f, 24f);
            preview.rectTransform.offsetMax = new Vector2(-24f, -24f);
            preview.preserveAspect = true;
            preview.raycastTarget = false;
            var flipbook = preview.gameObject.AddComponent<UiSpriteFlipbook>();

            // Phải: tên, độ hiếm, buff, nút/nhãn trạng thái – xếp dọc bằng VerticalLayoutGroup.
            var info = UiFactory.Rect(header, "Info");
            info.anchorMin = Vector2.zero;
            info.anchorMax = Vector2.one;
            info.offsetMin = new Vector2(WardrobePreviewSize + 24f, 0f);
            info.offsetMax = Vector2.zero;
            var column = info.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            column.spacing = 10f;

            var nameText = UiFactory.Text(info, "Name", null, 58, Color.white);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMax = 58;
            nameText.fontSizeMin = 30;
            Fixed(nameText.gameObject, 72f);
            var rarityText = UiFactory.Text(info, "Rarity", null, 40, Color.white);
            rarityText.enableAutoSizing = true;
            rarityText.fontSizeMax = 40;
            rarityText.fontSizeMin = 24;
            Fixed(rarityText.gameObject, 48f);
            var buffPanel = HubUiBuilder.BuildBuffPanel(info, "BuffPanel", 38, 52f, new RectOffset(16, 16, 16, 16), 8f);
            Fixed(buffPanel.gameObject, 52f * 3f + 8f * 2f + 32f);

            var slot = UiFactory.Rect(info, "ActionSlot");
            Fixed(slot.gameObject, RowHeight);
            var equip = UiFactory.Button(slot, "EquipButton", "wardrobe.equip", UiFactory.Orange, new Vector2(400f, RowHeight));
            UiFactory.Stretch((RectTransform)equip.transform);
            var statusBox = UiFactory.Pill(slot, "StatusBox");
            UiFactory.Stretch(statusBox.rectTransform);
            statusBox.raycastTarget = false;
            var statusText = UiFactory.Text(statusBox.transform, "StatusText", null, 44, Color.white);
            statusText.enableAutoSizing = true;
            statusText.fontSizeMax = 44;
            statusText.fontSizeMin = 24;
            UiFactory.Stretch(statusText.rectTransform);
            statusText.margin = new Vector4(16f, 0f, 16f, 0f);

            var top = headerTop + WardrobeHeaderHeight + HeaderGap;
            var grid = BuildGrid(content, top, WardrobeCell, 3, WardrobeSpacing, out _);
            var cards = new List<SkinCardView>();
            foreach (var skin in catalog.Skins)
                cards.Add(BuildCard(grid, "Card_" + skin.skinId, WardrobeCell, false, null));

            var component = screen.AddComponent<WardrobeScreen>();
            EditorSerialized.SetObjects(component, "cards", cards.ToArray());
            EditorSerialized.Set(component, "previewFlipbook", flipbook);
            EditorSerialized.Set(component, "previewImage", preview);
            EditorSerialized.Set(component, "previewFrame", previewFrame);
            EditorSerialized.Set(component, "nameText", nameText);
            EditorSerialized.Set(component, "rarityText", rarityText);
            EditorSerialized.Set(component, "buffPanel", buffPanel);
            EditorSerialized.Set(component, "equipButton", equip);
            EditorSerialized.Set(component, "statusRoot", statusBox.gameObject);
            EditorSerialized.Set(component, "statusText", statusText);
            EditorSerialized.Set(component, "balance", balance);
            EditorSerialized.Set(component, "catalog", catalog);
            EditorSerialized.Set(component, "theme", theme);
            return screen;
        }

        // ---------- Khung màn, lưới cuộn ----------

        /// <summary>Nền đặc + vùng an toàn + hàng [Back][Tiêu đề]. Tiêu đề chừa lề đối xứng bằng bề rộng Back nên luôn ở giữa, không đè Back.</summary>
        internal static GameObject BuildFrameScreen(Transform parent, string name, string titleKey, out RectTransform content, out Button back)
        {
            var screen = UiFactory.Panel(parent, name, ScreenBackground, false);
            UiFactory.Stretch(screen.rectTransform);
            content = UiFactory.Rect(screen.transform, "Content");
            UiFactory.Stretch(content);
            content.gameObject.AddComponent<SafeAreaFitter>();

            var backSize = new Vector2(BackWidth, RowHeight);
            back = UiFactory.Button(content, "BackButton", "common.back", UiFactory.Blue, backSize);
            UiFactory.Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(HubUiBuilder.SideMargin, -RowTop), backSize);

            var title = UiFactory.Text(content, "Title", titleKey, 76, Color.white);
            title.enableAutoSizing = true;
            title.fontSizeMax = 76;
            title.fontSizeMin = 40;
            var rt = title.rectTransform;
            var inset = HubUiBuilder.SideMargin + BackWidth + 24f;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(inset, -(RowTop + RowHeight));
            rt.offsetMax = new Vector2(-inset, -RowTop);
            return screen.gameObject;
        }

        /// <summary>ScrollRect dọc: Scroll → Viewport (RectMask2D) → Content (GridLayoutGroup, cột cố định, cao theo số hàng).</summary>
        private static RectTransform BuildGrid(Transform content, float topInset, Vector2 cell, int columns, float spacing,
            out RectTransform viewport)
        {
            var scrollImage = UiFactory.Panel(content, "Scroll", Color.clear, false); // raycast để kéo cả ở khe giữa các ô
            var scrollRt = scrollImage.rectTransform;
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(HubUiBuilder.SideMargin, 24f);
            scrollRt.offsetMax = new Vector2(-HubUiBuilder.SideMargin, -topInset);

            viewport = UiFactory.Rect(scrollRt, "Viewport");
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            var grid = UiFactory.Rect(viewport, "Grid");
            grid.anchorMin = new Vector2(0f, 1f);
            grid.anchorMax = new Vector2(1f, 1f);
            grid.pivot = new Vector2(0.5f, 1f);
            grid.offsetMin = grid.offsetMax = Vector2.zero;
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = cell;
            layout.spacing = new Vector2(spacing, spacing);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = columns;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.padding = new RectOffset(GridSidePadding, GridSidePadding, 20, 32); // chừa chỗ quầng sáng RarityFrame
            var fitter = grid.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = grid;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 60f;
            return grid;
        }

        // ---------- Ô skin ----------

        /// <summary>
        /// Ô skin: [Selection viền] → RarityFrame → bên trong: pose, tối pose, khoá, tên, độ hiếm, dải đáy (giá hoặc nhãn).
        /// Mọi khối neo theo mép trên/dưới của ô nên không chồng nhau ở bất kỳ canvas nào.
        /// </summary>
        private static SkinCardView BuildCard(Transform parent, string name, Vector2 size, bool shop, Sprite coinIcon)
        {
            var root = UiFactory.Panel(parent, name, Color.clear, false);
            root.rectTransform.sizeDelta = size;
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = root;
            button.transition = Selectable.Transition.None;

            var selection = UiFactory.Panel(root.transform, "Selection", new Color(1f, 1f, 1f, 0.95f), true);
            selection.raycastTarget = false;
            UiFactory.Stretch(selection.rectTransform);
            selection.rectTransform.offsetMin = new Vector2(-8f, -8f);
            selection.rectTransform.offsetMax = new Vector2(8f, 8f);

            var frame = HubUiBuilder.BuildRarityFrame(root.transform, "RarityFrame", size, out var inner);
            UiFactory.Stretch((RectTransform)frame.transform);

            var w = size.x - 12f; // inner = ô trừ viền 6px mỗi cạnh
            var h = size.y - 12f;
            var poseH = shop ? 220f : 136f;
            var poseTop = shop ? 12f : 10f;
            var nameH = shop ? 58f : 44f;
            var rarityH = shop ? 44f : 34f;
            var nameTop = poseTop + poseH + (shop ? 8f : 4f);
            var rarityTop = nameTop + nameH + 2f;
            var stripH = shop ? 84f : 56f;
            var stripBottom = shop ? 14f : 10f;

            var backdrop = UiFactory.Panel(inner, "PoseBackdrop", PoseBackdrop, true);
            backdrop.raycastTarget = false;
            UiFactory.Place(backdrop.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -poseTop), new Vector2(w - 24f, poseH));
            var pose = UiFactory.Panel(inner, "Pose", Color.white, false);
            pose.raycastTarget = false;
            pose.preserveAspect = true;
            UiFactory.Place(pose.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -poseTop), new Vector2(w - 30f, poseH));
            var dim = UiFactory.Panel(inner, "Dim", new Color(0f, 0f, 0f, 0.6f), true);
            dim.raycastTarget = false;
            UiFactory.Place(dim.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -poseTop), new Vector2(w - 24f, poseH));
            var lockIcon = BuildLock(inner);

            var nameText = UiFactory.Text(inner, "Name", null, shop ? 44 : 34, Color.white);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMax = shop ? 44 : 34;
            nameText.fontSizeMin = shop ? 26 : 20;
            UiFactory.Place(nameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -nameTop), new Vector2(w - 16f, nameH));
            var rarityText = UiFactory.Text(inner, "Rarity", null, shop ? 34 : 28, Color.white);
            rarityText.enableAutoSizing = true;
            rarityText.fontSizeMax = shop ? 34 : 28;
            rarityText.fontSizeMin = 20;
            UiFactory.Place(rarityText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -rarityTop), new Vector2(w - 16f, rarityH));

            var stripSize = new Vector2(w - 24f, stripH);
            var price = UiFactory.Pill(inner, "Price");
            price.raycastTarget = false;
            UiFactory.Place(price.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, stripBottom), stripSize);
            TMP_Text priceText = null;
            if (shop)
            {
                var icon = UiFactory.Panel(price.transform, "Icon", Color.white, false);
                icon.sprite = coinIcon;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                UiFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), Vector2.one * 60f);
                priceText = UiFactory.Text(price.transform, "Value", null, 52, Color.white);
                priceText.enableAutoSizing = true;
                priceText.fontSizeMax = 52;
                priceText.fontSizeMin = 30;
                UiFactory.Stretch(priceText.rectTransform);
                priceText.rectTransform.offsetMin = new Vector2(90f, 0f); // chừa chỗ icon
                priceText.rectTransform.offsetMax = new Vector2(-16f, 0f);
            }

            var status = UiFactory.Panel(inner, "Status", Color.white, true);
            status.raycastTarget = false;
            UiFactory.Place(status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, stripBottom), stripSize);
            var statusText = UiFactory.Text(status.transform, "Label", null, shop ? 40 : 30, Color.white);
            statusText.enableAutoSizing = true;
            statusText.fontSizeMax = shop ? 40 : 30;
            statusText.fontSizeMin = 20;
            UiFactory.Stretch(statusText.rectTransform);
            statusText.margin = new Vector4(10f, 0f, 10f, 0f);

            var view = root.gameObject.AddComponent<SkinCardView>();
            EditorSerialized.Set(view, "button", button);
            EditorSerialized.Set(view, "frame", frame);
            EditorSerialized.Set(view, "pose", pose);
            EditorSerialized.Set(view, "dim", dim);
            EditorSerialized.Set(view, "lockIcon", lockIcon);
            EditorSerialized.Set(view, "selection", selection.gameObject);
            EditorSerialized.Set(view, "nameText", nameText);
            EditorSerialized.Set(view, "rarityText", rarityText);
            EditorSerialized.Set(view, "priceRoot", price.gameObject);
            EditorSerialized.Set(view, "priceText", priceText);
            EditorSerialized.Set(view, "statusRoot", status.gameObject);
            EditorSerialized.Set(view, "statusBackground", status);
            EditorSerialized.Set(view, "statusText", statusText);

            dim.gameObject.SetActive(false);
            lockIcon.SetActive(false);
            selection.gameObject.SetActive(false);
            price.gameObject.SetActive(false);
            status.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Icon khoá nhỏ ở góc trên phải ô: đĩa tối bo tròn + ổ khoá vẽ bằng 4 khối (bộ art không có sprite khoá).</summary>
        private static GameObject BuildLock(Transform parent)
        {
            var plate = UiFactory.Panel(parent, "Lock", new Color(0f, 0f, 0f, 0.7f), true);
            plate.raycastTarget = false;
            UiFactory.Place(plate.rectTransform, new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(56f, 56f));

            var glyph = UiFactory.Rect(plate.transform, "Glyph");
            UiFactory.Place(glyph, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 72f));
            glyph.localScale = Vector3.one * 0.5f;
            var bottom = new Vector2(0.5f, 0f);
            Block(glyph, "Body", true, Gold, bottom, new Vector2(0f, 0f), new Vector2(60f, 42f));
            Block(glyph, "ShackleL", false, DarkGold, bottom, new Vector2(-16f, 38f), new Vector2(8f, 28f));
            Block(glyph, "ShackleR", false, DarkGold, bottom, new Vector2(16f, 38f), new Vector2(8f, 28f));
            Block(glyph, "ShackleTop", false, DarkGold, bottom, new Vector2(0f, 60f), new Vector2(40f, 8f));
            return plate.gameObject;
        }

        private static void Block(Transform parent, string name, bool rounded, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = UiFactory.Panel(parent, name, color, rounded);
            image.raycastTarget = false;
            UiFactory.Place(image.rectTransform, anchor, position, size);
        }

        private static void Fixed(GameObject go, float height)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = height;
        }
    }
}
