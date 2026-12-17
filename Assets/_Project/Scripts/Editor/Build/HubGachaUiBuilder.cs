using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Meta;
using Poinpy.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Màn Gacha (x1) và bảng tỷ lệ: hàng Back + tiêu đề, hàng pity + nút Tỷ lệ, sân khấu giữa (máy / thẻ + tia sáng Legendary,
    /// nhãn kết quả) và hàng nút đáy dùng chung chỗ cho 3 nhóm (Quay | Bỏ qua | Trang bị ngay + OK). Mọi khối neo theo mép nên
    /// không chồng nhau ở các tỉ lệ dọc.
    /// </summary>
    internal static class HubGachaUiBuilder
    {
        public const float BottomRowHeight = 150f;
        public const float PityHeight = 90f;
        /// <summary>NextLabel ("Lượt sau chắc chắn Huyền thoại") treo dưới thanh pity: 6px cách + 46px cao → sân khấu phải bắt đầu dưới nó.</summary>
        public const float PityNextLabelSpace = 6f + 46f;
        public const float RateWidth = 340f;          // nhỏ hơn nút Quay (mỗi nút ~500)
        public const float RateHeight = 100f;
        public const float MachineSize = 900f;        // 1.5× bản x1 đầu (600)
        public const float MachineRateGap = 28f;
        public const float GridFooterHeight = 100f;
        public const float GridCellPadding = 8f;
        public const float CardSize = 640f;
        public const float StageCenterOffset = 50f;   // thẻ/máy nằm cao hơn tâm sân khấu một chút để chừa chỗ nhãn kết quả phía dưới
        public const int RayCount = 12;
        public const int StarCount = 14;

        private const string MachineFolder = "Assets/Art/Poinpy/Gacha_Shop/Machine/";
        private const string CardBackFolder = "Assets/Art/Poinpy/Gacha_Shop/Card_Back/";

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Color Gold = new Color(1f, 0.78f, 0.2f, 1f);

        public static GameObject Build(Transform root, IReadOnlyDictionary<string, string> roles, SkinCatalog catalog,
            RarityTheme theme, GameBalance balance, out Button back)
        {
            var screen = HubCollectionUiBuilder.BuildFrameScreen(root, "GachaScreen", "hub.gacha", out var content, out back);
            var pityTop = HubCollectionUiBuilder.RowTop + HubCollectionUiBuilder.RowHeight + HubCollectionUiBuilder.HeaderGap;

            // --- Hàng pity (chiếm hết chiều ngang) ---
            var pity = BuildPityBar(content, pityTop);

            // --- Hàng nút đáy: 3 nhóm cùng chỗ ---
            var coin = UiFactory.Role(roles, "UI_Icon_Coin");
            var star = UiFactory.Role(roles, "UI_Icon_Star");
            var pullGroup = BottomGroup(content, "PullGroup");
            var pull1 = BuildPullButton(pullGroup, "Pull1Button", "gacha.pull1", UiFactory.Orange, coin);
            var pull10 = BuildPullButton(pullGroup, "Pull10Button", "gacha.pull10", UiFactory.Purple, coin);
            var skipGroup = BottomGroup(content, "SkipGroup");
            var skip = UiFactory.Button(skipGroup, "SkipButton", "gacha.skip", UiFactory.Blue, new Vector2(400f, BottomRowHeight));
            Flexible(skip.gameObject);
            var flipAll = UiFactory.Button(skipGroup, "FlipAllButton", "gacha.flip_all", UiFactory.Orange, new Vector2(400f, BottomRowHeight));
            Flexible(flipAll.gameObject);
            var resultGroup = BottomGroup(content, "ResultGroup");
            var equipNow = UiFactory.Button(resultGroup, "GachaEquipNowButton", "wardrobe.equip_now", UiFactory.Orange, new Vector2(400f, BottomRowHeight));
            Flexible(equipNow.gameObject);
            var ok = UiFactory.Button(resultGroup, "OkButton", "common.ok", UiFactory.Blue, new Vector2(400f, BottomRowHeight));
            Flexible(ok.gameObject);

            // --- Sân khấu ---
            var stage = UiFactory.Rect(content, "Stage");
            stage.anchorMin = Vector2.zero;
            stage.anchorMax = Vector2.one;
            stage.offsetMin = new Vector2(0f, 24f + BottomRowHeight + 24f);
            stage.offsetMax = new Vector2(0f, -(pityTop + PityHeight + PityNextLabelSpace + 24f)); // lề trên = lề dưới (24) → cụm máy cân giữa

            var machine = BuildMachine(stage);
            var rate = BuildRateButton(stage);
            var grid = BuildGrid(stage, roles);
            var rays = BuildRays(stage, out var raysRoot, out var rayGroup);
            var card = BuildCard(stage, out var shaker);
            var title = UiFactory.Text(stage, "LegendaryTitle", "gacha.legendary", 104, Gold);
            title.fontStyle = FontStyles.Bold;
            title.enableAutoSizing = true;
            title.fontSizeMax = 104;
            title.fontSizeMin = 48;
            UiFactory.Place(title.rectTransform, Center, new Vector2(0f, StageCenterOffset + CardSize * 0.5f + 70f), new Vector2(860f, 130f));
            var stars = new RectTransform[StarCount];
            for (var i = 0; i < StarCount; i++)
            {
                var s = UiFactory.Panel(stage, "Star" + i, Color.white, false);
                s.sprite = star;
                s.preserveAspect = true;
                s.raycastTarget = false;
                UiFactory.Place(s.rectTransform, Center, new Vector2(0f, StageCenterOffset), Vector2.one * 64f);
                stars[i] = s.rectTransform;
            }
            var result = UiFactory.Text(stage, "ResultLabel", null, 76, Color.white);
            result.enableAutoSizing = true;
            result.fontSizeMax = 76;
            result.fontSizeMin = 40;
            result.fontStyle = FontStyles.Bold;
            UiFactory.Place(result.rectTransform, Center, new Vector2(0f, StageCenterOffset - CardSize * 0.5f - 70f), new Vector2(900f, 110f));
            var prompt = UiFactory.Text(stage, "TapPrompt", "gacha.tap_to_flip", 54, new Color(1f, 1f, 1f, 0.9f));
            UiFactory.Place(prompt.rectTransform, Center, new Vector2(0f, StageCenterOffset - CardSize * 0.5f - 70f), new Vector2(900f, 90f));

            // Chớp trắng phủ cả màn (ngoài vùng an toàn); dưới top bar vì top bar nằm cuối cây Hub.
            var flash = UiFactory.Panel(screen.transform, "LegendaryFlash", Color.white, false);
            flash.raycastTarget = false;
            UiFactory.Stretch(flash.rectTransform);

            var fx = rays.gameObject.AddComponent<LegendaryFx>();
            EditorSerialized.Set(fx, "rays", rayGroup);
            EditorSerialized.Set(fx, "raysRoot", raysRoot);
            EditorSerialized.Set(fx, "flash", flash);
            EditorSerialized.Set(fx, "shakeTarget", stage);
            EditorSerialized.SetObjects(fx, "stars", stars);
            EditorSerialized.Set(fx, "title", title);
            flash.gameObject.SetActive(false);
            title.gameObject.SetActive(false);
            foreach (var s in stars) s.gameObject.SetActive(false);
            rays.gameObject.SetActive(true);
            rayGroup.gameObject.SetActive(false);

            var component = screen.AddComponent<GachaScreen>();
            EditorSerialized.Set(component, "machine", machine);
            EditorSerialized.Set(component, "card", card);
            EditorSerialized.Set(component, "grid", grid);
            EditorSerialized.Set(component, "flipAllButton", flipAll);
            EditorSerialized.Set(component, "legendaryFx", fx);
            EditorSerialized.Set(component, "pityBar", pity);
            EditorSerialized.Set(component, "pull1", pull1);
            EditorSerialized.Set(component, "pull10", pull10);
            EditorSerialized.Set(component, "rateButton", rate);
            EditorSerialized.Set(component, "backButton", back);
            EditorSerialized.Set(component, "pullGroup", pullGroup.gameObject);
            EditorSerialized.Set(component, "skipGroup", skipGroup.gameObject);
            EditorSerialized.Set(component, "resultGroup", resultGroup.gameObject);
            EditorSerialized.Set(component, "skipButton", skip);
            EditorSerialized.Set(component, "equipNowButton", equipNow);
            EditorSerialized.Set(component, "okButton", ok);
            EditorSerialized.Set(component, "resultLabel", result);
            EditorSerialized.Set(component, "tapPrompt", prompt);
            EditorSerialized.Set(component, "balance", balance);
            EditorSerialized.Set(component, "catalog", catalog);
            EditorSerialized.Set(component, "theme", theme);
            // rateTable gán sau (popup dựng ở Hub root).
            card.gameObject.SetActive(false);
            grid.gameObject.SetActive(false);
            prompt.gameObject.SetActive(false);
            flipAll.gameObject.SetActive(false);
            skipGroup.gameObject.SetActive(false);
            resultGroup.gameObject.SetActive(false);
            return screen;
        }

        // ---------- Pity ----------

        private static PityBar BuildPityBar(RectTransform content, float top)
        {
            var root = UiFactory.Skinned(content, "PityBar", UiSkinSlot.Bar);
            root.raycastTarget = false;
            var rt = root.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(HubUiBuilder.SideMargin, -(top + PityHeight));
            rt.offsetMax = new Vector2(-HubUiBuilder.SideMargin, -top);

            var fill = UiFactory.Skinned(root.transform, "Fill", UiSkinSlot.BarFill);
            fill.raycastTarget = false;
            var frt = fill.rectTransform;
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(0.001f, 1f);
            frt.offsetMin = new Vector2(6f, 6f);
            frt.offsetMax = new Vector2(-6f, -6f);

            var label = UiFactory.Text(root.transform, "Label", null, 48, Color.white);
            label.fontStyle = FontStyles.Bold;
            UiFactory.Stretch(label.rectTransform);

            var next = UiFactory.Text(root.transform, "NextLabel", null, 34, Gold);
            next.enableAutoSizing = true;
            next.fontSizeMax = 34;
            next.fontSizeMin = 20;
            var nrt = next.rectTransform;
            nrt.anchorMin = new Vector2(0f, 0f);
            nrt.anchorMax = new Vector2(1f, 0f);
            nrt.pivot = new Vector2(0.5f, 1f);
            nrt.anchoredPosition = new Vector2(0f, -6f);
            nrt.sizeDelta = new Vector2(0f, 46f);

            var bar = root.gameObject.AddComponent<PityBar>();
            EditorSerialized.Set(bar, "fill", frt);
            EditorSerialized.Set(bar, "label", label);
            EditorSerialized.Set(bar, "nextLabel", next);
            next.gameObject.SetActive(false);
            return bar;
        }

        // ---------- Nút đáy ----------

        private static RectTransform BottomGroup(Transform content, string name)
        {
            var rt = UiFactory.Rect(content, name);
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(HubUiBuilder.SideMargin, 24f);
            rt.offsetMax = new Vector2(-HubUiBuilder.SideMargin, 24f + BottomRowHeight);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            return rt;
        }

        private static void Flexible(GameObject go)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.flexibleWidth = 1f;
            element.minHeight = element.preferredHeight = BottomRowHeight;
        }

        private static UiButtonStyle PullStyle(Color color) => color == UiFactory.Orange ? UiButtonStyle.Orange : UiButtonStyle.Purple;

        /// <summary>Nút quay: nhãn trên, [icon xu + giá] dưới ngay trên mặt nút. Mờ + giá đỏ khi thiếu xu (script lo).</summary>
        private static GachaPullButton BuildPullButton(Transform parent, string name, string key, Color color, Sprite coinIcon)
        {
            var button = UiFactory.ButtonBase(parent, name, PullStyle(color), new Vector2(400f, BottomRowHeight));
            var image = button.GetComponent<Image>();
            Flexible(image.gameObject);
            image.gameObject.AddComponent<CanvasGroup>();

            // Nội dung nằm trong MỘT con "Content" (UiButtonFeedback hạ con trực tiếp 4px khi nhấn; layout chỉ điều khiển con của Content).
            // Hai dòng xếp bằng VerticalLayoutGroup (tên co giãn ở trên, hàng giá cao cố định ở dưới) nên không chồng nhau ở mọi tỉ lệ.
            var content = UiFactory.Rect(image.transform, "Content");
            UiFactory.Stretch(content);
            content.offsetMin = new Vector2(0f, UiFactory.ButtonLabelLift);
            var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(12, 12, 22, 12); // lề trên 22: tên không sát mép trên nút
            column.spacing = 4f;
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = column.childForceExpandHeight = true;

            var label = UiFactory.Text(content, "Label", key, 60, Color.white);
            label.fontStyle = FontStyles.Bold;
            label.enableAutoSizing = true;
            label.fontSizeMax = 60;
            label.fontSizeMin = 28;
            var labelLayout = label.gameObject.AddComponent<LayoutElement>();
            labelLayout.flexibleHeight = 1f;
            labelLayout.minHeight = 40f;

            // Hàng giá: [icon xu][giá] nằm thẳng trên mặt nút (không có khung), căn giữa, dưới dòng tên.
            var row = UiFactory.Rect(content, "PriceRow");
            var rowLayoutElement = row.gameObject.AddComponent<LayoutElement>();
            rowLayoutElement.minHeight = rowLayoutElement.preferredHeight = 64f;
            rowLayoutElement.flexibleHeight = 0f;
            var rowGroup = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowGroup.padding = new RectOffset(0, 0, 0, 0);
            rowGroup.spacing = 10f;
            rowGroup.childAlignment = TextAnchor.MiddleCenter;
            rowGroup.childControlWidth = rowGroup.childControlHeight = true;
            rowGroup.childForceExpandWidth = false;
            rowGroup.childForceExpandHeight = true;

            var icon = UiFactory.Panel(row.transform, "Icon", Color.white, false);
            icon.sprite = coinIcon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iconLayout = icon.gameObject.AddComponent<LayoutElement>();
            iconLayout.preferredWidth = iconLayout.preferredHeight = 48f;
            var price = UiFactory.Text(row.transform, "Price", null, 46, Color.white);
            price.fontStyle = FontStyles.Bold;
            price.alignment = TextAlignmentOptions.Center;

            var component = image.gameObject.AddComponent<GachaPullButton>();
            EditorSerialized.Set(component, "button", button);
            EditorSerialized.Set(component, "priceText", price);
            return component;
        }

        // ---------- Máy, tia sáng, thẻ ----------

        private static GachaMachineView BuildMachine(Transform stage)
        {
            var frame = UiFactory.Rect(stage, "Machine");
            // Cụm [máy + khe + nút Tỷ lệ] căn giữa sân khấu (= giữa thanh pity và hàng nút); máy ở nửa trên của cụm.
            var group = MachineSize + MachineRateGap + RateHeight;
            UiFactory.Place(frame, Center, new Vector2(0f, group * 0.5f - MachineSize * 0.5f), new Vector2(MachineSize, MachineSize));
            // Sprite máy neo đáy giữa trong khung (xem GachaMachineView).
            var body = UiFactory.Panel(frame, "Body", Color.white, false);
            body.raycastTarget = false;
            body.preserveAspect = true;
            var view = frame.gameObject.AddComponent<GachaMachineView>();
            EditorSerialized.Set(view, "frame", frame);
            EditorSerialized.Set(view, "body", body);
            EditorSerialized.Set(view, "idleSprite", LoadSprite(MachineFolder + "GACHA_Machine_Idle.png"));
            EditorSerialized.Set(view, "shakeSprite", LoadSprite(MachineFolder + "GACHA_Machine_Shake.png"));
            EditorSerialized.Set(view, "spinSprite", LoadSprite(MachineFolder + "GACHA_Machine_Spin.png"));
            return view;
        }

        /// <summary>Nút "Tỷ lệ" ngay dưới máy, căn giữa, cỡ vừa.</summary>
        private static Button BuildRateButton(Transform stage)
        {
            var group = MachineSize + MachineRateGap + RateHeight;
            var size = new Vector2(RateWidth, RateHeight);
            var rate = UiFactory.Button(stage, "RateButton", "gacha.rates", UiFactory.Blue, size);
            UiFactory.Place((RectTransform)rate.transform, Center, new Vector2(0f, -group * 0.5f + RateHeight * 0.5f), size);
            return rate;
        }

        // ---------- Lưới kết quả x10 (2 cột × 5 hàng) ----------

        private static GachaResultGrid BuildGrid(Transform stage, IReadOnlyDictionary<string, string> roles)
        {
            var root = UiFactory.Rect(stage, "ResultGrid");
            UiFactory.Stretch(root);
            root.offsetMin = new Vector2(HubUiBuilder.SideMargin, 0f);
            root.offsetMax = new Vector2(-HubUiBuilder.SideMargin, 0f);

            var area = UiFactory.Rect(root, "Cells");
            UiFactory.Stretch(area);
            area.offsetMin = new Vector2(0f, GridFooterHeight);
            area.offsetMax = new Vector2(0f, -8f);

            var coin = UiFactory.Role(roles, "UI_Icon_Coin");
            var cells = new GachaGridCell[GachaResultGrid.CellCount];
            for (var i = 0; i < cells.Length; i++) cells[i] = BuildGridCell(area, i, coin);

            var footer = UiFactory.Text(root, "Footer", null, 52, Color.white);
            footer.fontStyle = FontStyles.Bold;
            footer.enableAutoSizing = true;
            footer.fontSizeMax = 52;
            footer.fontSizeMin = 28;
            var frt = footer.rectTransform;
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(1f, 0f);
            frt.pivot = new Vector2(0.5f, 0f);
            frt.offsetMin = new Vector2(0f, 0f);
            frt.offsetMax = new Vector2(0f, GridFooterHeight - 8f);

            var grid = root.gameObject.AddComponent<GachaResultGrid>();
            EditorSerialized.SetObjects(grid, "cells", cells);
            EditorSerialized.Set(grid, "footer", footer);
            return grid;
        }

        /// <summary>Ô: nền bo góc, mặt thẻ vuông bên trái (tấm tên đè chữ vẽ sẵn), bên phải độ hiếm + nhãn MỚI!/[xu]+hoàn. Neo theo tỉ lệ nên co theo sân khấu.</summary>
        private static GachaGridCell BuildGridCell(RectTransform area, int index, Sprite coinIcon)
        {
            var col = index % 2;
            var row = index / 2;
            var root = UiFactory.Rect(area, "Cell" + index);
            root.anchorMin = new Vector2(col * 0.5f, 1f - (row + 1) / 5f);
            root.anchorMax = new Vector2((col + 1) * 0.5f, 1f - row / 5f);
            root.offsetMin = new Vector2(GridCellPadding, GridCellPadding);
            root.offsetMax = new Vector2(-GridCellPadding, -GridCellPadding);

            var body = UiFactory.Rect(root, "Body");
            UiFactory.Stretch(body);
            var background = UiFactory.Panel(body, "Background", new Color(0f, 0f, 0f, 0.35f), true);
            UiFactory.Stretch(background.rectTransform);
            var tap = background.gameObject.AddComponent<Button>();
            tap.targetGraphic = background;
            tap.transition = Selectable.Transition.None;

            // Vùng thẻ (nửa trái) chứa một hình vuông vừa khít (AspectRatioFitter) → tấm tên bám đúng đáy hình.
            var faceArea = UiFactory.Rect(body, "FaceArea");
            faceArea.anchorMin = Vector2.zero;
            faceArea.anchorMax = new Vector2(0.46f, 1f);
            faceArea.offsetMin = new Vector2(6f, 6f);
            faceArea.offsetMax = new Vector2(0f, -6f);
            var square = UiFactory.Rect(faceArea, "Square");
            UiFactory.Stretch(square);
            var fitter = square.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1f;

            var glow = UiFactory.Panel(square, "Glow", Color.clear, false);
            glow.raycastTarget = false;
            UiFactory.Stretch(glow.rectTransform);
            var face = UiFactory.Panel(square, "Face", Color.white, false);
            face.raycastTarget = false;
            face.preserveAspect = true;
            UiFactory.Stretch(face.rectTransform);

            var plate = UiFactory.Panel(square, "NamePlate", new Color(0.12f, 0.08f, 0.25f, 1f), true);
            plate.raycastTarget = false;
            var prt = plate.rectTransform;
            prt.anchorMin = new Vector2(0.02f, 0f);
            prt.anchorMax = new Vector2(0.98f, 0.28f);
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            var name = UiFactory.Text(plate.transform, "Name", null, 30, Color.white);
            name.fontStyle = FontStyles.Bold;
            name.enableAutoSizing = true;
            name.fontSizeMax = 30;
            name.fontSizeMin = 14;
            UiFactory.Stretch(name.rectTransform);
            name.margin = new Vector4(6f, 0f, 6f, 0f);

            // Cột chữ bên phải.
            var rarity = UiFactory.Text(body, "Rarity", null, 40, Color.white);
            rarity.fontStyle = FontStyles.Bold;
            rarity.enableAutoSizing = true;
            rarity.fontSizeMax = 40;
            rarity.fontSizeMin = 20;
            var rrt = rarity.rectTransform;
            rrt.anchorMin = new Vector2(0.48f, 0.55f);
            rrt.anchorMax = new Vector2(0.98f, 0.95f);
            rrt.offsetMin = rrt.offsetMax = Vector2.zero;

            var badgeRow = UiFactory.Rect(body, "BadgeRow");
            badgeRow.anchorMin = new Vector2(0.48f, 0.05f);
            badgeRow.anchorMax = new Vector2(0.98f, 0.52f);
            badgeRow.offsetMin = badgeRow.offsetMax = Vector2.zero;
            var rowGroup = badgeRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowGroup.spacing = 8f;
            rowGroup.childAlignment = TextAnchor.MiddleCenter;
            rowGroup.childControlWidth = rowGroup.childControlHeight = true;
            rowGroup.childForceExpandWidth = false;
            rowGroup.childForceExpandHeight = true;
            var icon = UiFactory.Panel(badgeRow, "CoinIcon", Color.white, false);
            icon.sprite = coinIcon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iconLayout = icon.gameObject.AddComponent<LayoutElement>();
            iconLayout.preferredWidth = iconLayout.preferredHeight = 44f;
            var badge = UiFactory.Text(badgeRow, "Badge", null, 56, Color.white);
            badge.fontStyle = FontStyles.Bold;
            badge.enableAutoSizing = true;
            badge.fontSizeMax = 56;
            badge.fontSizeMin = 24;
            badge.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var cell = root.gameObject.AddComponent<GachaGridCell>();
            EditorSerialized.Set(cell, "body", body);
            EditorSerialized.Set(cell, "background", background);
            EditorSerialized.Set(cell, "glow", glow);
            EditorSerialized.Set(cell, "face", face);
            EditorSerialized.Set(cell, "plate", plate.gameObject);
            EditorSerialized.Set(cell, "plateName", name);
            EditorSerialized.Set(cell, "rarityText", rarity);
            EditorSerialized.Set(cell, "badgeText", badge);
            EditorSerialized.Set(cell, "coinIcon", icon.gameObject);
            EditorSerialized.Set(cell, "tapButton", tap);
            var back = new Sprite[3];
            for (var i = 0; i < back.Length; i++) back[i] = LoadSprite(CardBackFolder + $"GACHA_Card_Back_F0{i}.png");
            EditorSerialized.SetSprites(cell, "backFrames", back);
            plate.gameObject.SetActive(false);
            icon.gameObject.SetActive(false);
            return cell;
        }

        private static RectTransform BuildRays(Transform stage, out RectTransform raysRoot, out CanvasGroup group)
        {
            var holder = UiFactory.Rect(stage, "LegendaryRays");
            UiFactory.Place(holder, Center, new Vector2(0f, StageCenterOffset), new Vector2(10f, 10f));
            raysRoot = UiFactory.Rect(holder, "Spinner");
            UiFactory.Place(raysRoot, Center, Vector2.zero, new Vector2(10f, 10f));
            group = raysRoot.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            for (var i = 0; i < RayCount; i++)
            {
                var ray = UiFactory.Panel(raysRoot, "Ray" + i, new Color(1f, 0.85f, 0.3f, 0.28f), false);
                ray.raycastTarget = false;
                var rt = ray.rectTransform;
                rt.anchorMin = rt.anchorMax = Center;
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(70f, 620f);
                rt.localRotation = Quaternion.Euler(0f, 0f, i * (360f / RayCount));
            }
            return holder;
        }

        private static GachaCardView BuildCard(Transform stage, out RectTransform shaker)
        {
            var root = UiFactory.Rect(stage, "Card");
            UiFactory.Place(root, Center, new Vector2(0f, StageCenterOffset), new Vector2(CardSize, CardSize));
            shaker = UiFactory.Rect(root, "Shaker");
            UiFactory.Stretch(shaker);

            var glow = UiFactory.Panel(shaker, "Glow", Color.clear, true);
            glow.raycastTarget = false;
            UiFactory.Stretch(glow.rectTransform);

            var face = UiFactory.Panel(shaker, "Face", Color.white, false);
            face.preserveAspect = true;
            UiFactory.Stretch(face.rectTransform);
            var tap = face.gameObject.AddComponent<Button>();
            tap.targetGraphic = face;
            tap.transition = Selectable.Transition.None;

            // Tấm tên: che dải chữ vẽ sẵn ở ~25% đáy frame cuối bằng TMP.
            var plate = UiFactory.Panel(shaker, "NamePlate", new Color(0.12f, 0.08f, 0.25f, 1f), true);
            plate.raycastTarget = false;
            var prt = plate.rectTransform;
            prt.anchorMin = new Vector2(0f, 0f);
            prt.anchorMax = new Vector2(1f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.offsetMin = new Vector2(10f, 0f);
            prt.offsetMax = new Vector2(-10f, 176f);
            var name = UiFactory.Text(plate.transform, "Name", null, 62, Color.white);
            name.fontStyle = FontStyles.Bold;
            name.enableAutoSizing = true;
            name.fontSizeMax = 62;
            name.fontSizeMin = 32;
            var nrt = name.rectTransform;
            nrt.anchorMin = new Vector2(0f, 0.5f);
            nrt.anchorMax = new Vector2(1f, 1f);
            nrt.offsetMin = new Vector2(12f, 0f);
            nrt.offsetMax = new Vector2(-12f, -8f);
            var rarity = UiFactory.Text(plate.transform, "Rarity", null, 44, Color.white);
            rarity.enableAutoSizing = true;
            rarity.fontSizeMax = 44;
            rarity.fontSizeMin = 26;
            var rrt = rarity.rectTransform;
            rrt.anchorMin = new Vector2(0f, 0f);
            rrt.anchorMax = new Vector2(1f, 0.5f);
            rrt.offsetMin = new Vector2(12f, 10f);
            rrt.offsetMax = new Vector2(-12f, 0f);

            var view = root.gameObject.AddComponent<GachaCardView>();
            EditorSerialized.Set(view, "shaker", shaker);
            EditorSerialized.Set(view, "glow", glow);
            EditorSerialized.Set(view, "face", face);
            EditorSerialized.Set(view, "plate", plate.gameObject);
            EditorSerialized.Set(view, "plateName", name);
            EditorSerialized.Set(view, "plateRarity", rarity);
            EditorSerialized.Set(view, "tapButton", tap);
            var back = new Sprite[3];
            for (var i = 0; i < back.Length; i++) back[i] = LoadSprite(CardBackFolder + $"GACHA_Card_Back_F0{i}.png");
            EditorSerialized.SetSprites(view, "backFrames", back);
            plate.gameObject.SetActive(false);
            return view;
        }

        // ---------- Bảng tỷ lệ ----------

        public static RateTablePopup BuildRateTable(Transform parent)
        {
            var overlay = UiFactory.Panel(parent, "RateTablePopup", new Color(0f, 0f, 0f, ConfirmPopup.OverlayAlpha), false);
            UiFactory.Stretch(overlay.rectTransform);
            overlay.gameObject.AddComponent<CanvasGroup>();
            var card = UiFactory.Popup(overlay.transform, "Card");
            UiFactory.Place(card.rectTransform, Center, Vector2.zero, new Vector2(860f, 900f));

            var title = UiFactory.Text(card.transform, "Title", "gacha.rates", 72, Color.white);
            title.rectTransform.sizeDelta = new Vector2(760f, 100f);

            var children = new List<RectTransform> { title.rectTransform };
            var swatches = new Image[4];
            var names = new TMP_Text[4];
            var rates = new TMP_Text[4];
            var skins = new TMP_Text[4];
            for (var i = 0; i < 4; i++)
            {
                var row = UiFactory.Pill(card.transform, "Row" + i);
                row.raycastTarget = false;
                row.rectTransform.sizeDelta = new Vector2(764f, 112f); // lề popup ≥ 45px mỗi bên
                swatches[i] = UiFactory.Panel(row.transform, "Swatch", Color.white, true);
                swatches[i].raycastTarget = false;
                UiFactory.Place(swatches[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(16f, 84f));
                swatches[i].rectTransform.pivot = new Vector2(0f, 0.5f);

                names[i] = RowText(row.transform, "Name", 40, TextAlignmentOptions.Left, 48f, 240f, true);
                rates[i] = RowText(row.transform, "Rate", 40, TextAlignmentOptions.Right, 290f, 110f, true);
                skins[i] = RowText(row.transform, "Skins", 28, TextAlignmentOptions.Left, 418f, 326f, false);
                skins[i].enableWordWrapping = true;
                children.Add(row.rectTransform);
            }
            var guarantee = UiFactory.Text(card.transform, "Guarantee", null, 40, Gold);
            guarantee.enableAutoSizing = true;
            guarantee.fontSizeMax = 40;
            guarantee.fontSizeMin = 24;
            guarantee.rectTransform.sizeDelta = new Vector2(780f, 64f);
            var refund = UiFactory.Text(card.transform, "Refund", null, 34, new Color(1f, 1f, 1f, 0.8f));
            refund.enableAutoSizing = true;
            refund.fontSizeMax = 34;
            refund.fontSizeMin = 22;
            refund.rectTransform.sizeDelta = new Vector2(780f, 54f);
            var close = UiFactory.Button(card.transform, "CloseButton", "common.close", UiFactory.Blue, new Vector2(500f, 120f));
            children.Add(guarantee.rectTransform);
            children.Add(refund.rectTransform);
            children.Add((RectTransform)close.transform);
            UiFactory.Stack(card.rectTransform, 22f, 50f, 50f, children.ToArray());

            var animator = overlay.gameObject.AddComponent<PopupAnimator>();
            EditorSerialized.Set(animator, "content", card.rectTransform);
            var popup = overlay.gameObject.AddComponent<RateTablePopup>();
            EditorSerialized.SetObjects(popup, "rowSwatches", swatches);
            EditorSerialized.SetObjects(popup, "rowNames", names);
            EditorSerialized.SetObjects(popup, "rowRates", rates);
            EditorSerialized.SetObjects(popup, "rowSkins", skins);
            EditorSerialized.Set(popup, "guaranteeText", guarantee);
            EditorSerialized.Set(popup, "refundText", refund);
            EditorSerialized.Set(popup, "closeButton", close);
            overlay.gameObject.SetActive(false);
            return popup;
        }

        private static TMP_Text RowText(Transform row, string name, int size, TextAlignmentOptions align, float x, float width, bool single)
        {
            var text = UiFactory.Text(row, name, null, size, Color.white, align);
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.RoundToInt(size * 0.55f);
            var rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(width, 0f);
            if (single) text.fontStyle = FontStyles.Bold;
            return text;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogError($"[HubGachaUiBuilder] Thiếu sprite {path}.");
            return sprite;
        }
    }
}
