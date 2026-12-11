using System.Collections.Generic;
using Poinpy.Editor.Art;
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
    /// Menu <c>Poinpy/Debug/UI Kit Preview</c>: dựng + mở scene Debug hiển thị toàn bộ thành phần UI kit
    /// (popup, nút 3 trạng thái, công tắc, slider, thẻ, viên thuốc, thanh, icon) để xem bằng mắt. Bấm Play để thử nhấn nút/kéo slider/gạt công tắc.
    /// Mọi thứ dựng qua <see cref="UiFactory"/> nên phản ánh đúng những gì các màn thật dùng.
    /// </summary>
    public static class UiKitPreviewBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Debug/UiKitPreview.unity";

        private static readonly Color Sky = new Color(0.45f, 0.62f, 0.85f);
        private static readonly Color HeaderColor = new Color(1f, 0.91f, 0.66f);
        private const float ContentWidth = 1080f;

        [MenuItem("Poinpy/Debug/UI Kit Preview", priority = 110)]
        private static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            Debug.Log($"[Poinpy] Đã dựng và mở {ScenePath}. Cuộn Game view để xem; bấm Play để thử nút/slider/công tắc.");
        }

        public static void BuildBatch() => Build();

        public static void Build()
        {
            UiSkinBuilder.EnsureBuilt();
            var roles = SpriteRoles.LoadPaths();
            AnimationGenerator.EnsureFolder(System.IO.Path.GetDirectoryName(ScenePath).Replace('\\', '/'));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProjectSetupMenu.CreateCamera(Sky);
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas("UiKitPreview", 0);

            var background = UiFactory.Panel(canvas.transform, "Background", Sky, false);
            UiFactory.Stretch(background.rectTransform);

            var scroll = UiFactory.Rect(canvas.transform, "Scroll");
            UiFactory.Stretch(scroll);
            var viewportImage = scroll.gameObject.AddComponent<Image>();
            viewportImage.color = Color.clear;
            scroll.gameObject.AddComponent<RectMask2D>();
            var content = UiFactory.Rect(scroll, "Content");
            content.anchorMin = new Vector2(0.5f, 1f);
            content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;

            var y = 30f;
            y = Title(content, y, "UI KIT PREVIEW  (kéo để cuộn)");
            y = PopupSection(content, y);
            y = LargeButtons(content, y);
            y = IconButtons(content, y, roles);
            y = Switches(content, y);
            y = Sliders(content, y);
            y = CardsAndPills(content, y, roles);
            y = Bars(content, y);
            y = Icons(content, y, roles);
            content.sizeDelta = new Vector2(ContentWidth, y + 60f);

            var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.content = content;
            scrollRect.viewport = scroll;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 60f;

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // ---------- Phần ----------

        private static float PopupSection(RectTransform content, float y)
        {
            y = Header(content, y, "POPUP + nút Large (Normal)");
            var popup = UiFactory.Popup(content, "Popup");
            const float popupHeight = 600f;
            PlaceTop(popup.rectTransform, 0f, y, 900f, popupHeight);
            var title = UiFactory.PopupText(popup.transform, "Title", null, 60, HeaderColor, UiFactory.PopupInset, 90f, TextAlignmentOptions.Center);
            title.text = "Popup title";
            var body = UiFactory.PopupText(popup.transform, "Body", null, 38, Color.white, UiFactory.PopupInset + 110f, 190f, TextAlignmentOptions.Top);
            body.text = "Nội dung popup – chữ TMP tiếng Việt / English tự xuống dòng, cách viền tối thiểu 36px mỗi bên.";
            var ok = UiFactory.Button(popup.transform, "Ok", null, UiButtonStyle.Orange, new Vector2(380f, 130f));
            SetText(ok, "OK");
            UiFactory.Place((RectTransform)ok.transform, new Vector2(0.5f, 0f), new Vector2(-200f, UiFactory.PopupInset + 10f), new Vector2(380f, 130f));
            var cancel = UiFactory.Button(popup.transform, "Cancel", null, UiButtonStyle.Blue, new Vector2(380f, 130f));
            SetText(cancel, "Cancel");
            UiFactory.Place((RectTransform)cancel.transform, new Vector2(0.5f, 0f), new Vector2(200f, UiFactory.PopupInset + 10f), new Vector2(380f, 130f));
            return y + popupHeight + 50f;
        }

        private static float LargeButtons(RectTransform content, float y)
        {
            y = Header(content, y, "BUTTON LARGE: Normal | Pressed (lún 4px) | Disabled");
            foreach (UiButtonStyle style in System.Enum.GetValues(typeof(UiButtonStyle)))
            {
                var normal = UiFactory.Button(content, $"{style}_Normal", null, style, new Vector2(300f, 120f));
                SetText(normal, style.ToString());
                PlaceTop((RectTransform)normal.transform, -340f, y, 300f, 120f);

                var pressed = UiFactory.Button(content, $"{style}_Pressed", null, style, new Vector2(300f, 120f));
                SetText(pressed, "Pressed");
                FreezeAsPressed(pressed, style, UiButtonShape.Large);
                PlaceTop((RectTransform)pressed.transform, 0f, y, 300f, 120f);

                var disabled = UiFactory.Button(content, $"{style}_Disabled", null, style, new Vector2(300f, 120f));
                SetText(disabled, "Disabled");
                disabled.interactable = false;
                PlaceTop((RectTransform)disabled.transform, 340f, y, 300f, 120f);
                y += 140f;
            }
            return y + 40f;
        }

        private static float IconButtons(RectTransform content, float y, IReadOnlyDictionary<string, string> roles)
        {
            // Icon CÓ KHUNG của gói → PackButton (dùng thẳng, không bọc khung kit). Normal | Pressed | Disabled.
            y = Header(content, y, "NÚT ICON CÓ KHUNG (gói, dùng thẳng): Normal | Pressed | Disabled");
            foreach (var role in new[] { "UI_Icon_Play", "UI_Icon_Pause", "UI_Icon_Home", "UI_Icon_Settings", "UI_Icon_Video" })
            {
                var icon = UiFactory.Role(roles, role);
                var normal = UiFactory.PackButton(content, $"{role}_Normal", icon, 120f);
                PlaceTop((RectTransform)normal.transform, -340f, y, 120f, 120f);

                var pressed = UiFactory.PackButton(content, $"{role}_Pressed", icon, 120f);
                FreezePackAsPressed(pressed);
                PlaceTop((RectTransform)pressed.transform, 0f, y, 120f, 120f);

                var disabled = UiFactory.PackButton(content, $"{role}_Disabled", icon, 120f);
                disabled.interactable = false;
                PlaceTop((RectTransform)disabled.transform, 340f, y, 120f, 120f);
                y += 140f;
            }
            y += 40f;

            // Icon TRƠN → IconButton (nút kit + icon ~60% mặt nút).
            y = Header(content, y, "NÚT ICON TRƠN (nút kit + icon 60%): Normal | Pressed | Disabled");
            var plain = new[] { "UI_Icon_Star", "UI_Icon_Coin" };
            var index = 0;
            foreach (var style in new[] { UiButtonStyle.Gray, UiButtonStyle.Orange })
            {
                var icon = UiFactory.Role(roles, plain[index++ % plain.Length]);
                var normal = UiFactory.IconButton(content, $"{style}_IconNormal", style, 120f, icon);
                PlaceTop((RectTransform)normal.transform, -340f, y, 120f, 120f);

                var pressed = UiFactory.IconButton(content, $"{style}_IconPressed", style, 120f, icon);
                FreezeAsPressed(pressed, style, UiButtonShape.Icon);
                PlaceTop((RectTransform)pressed.transform, 0f, y, 120f, 120f);

                var disabled = UiFactory.IconButton(content, $"{style}_IconDisabled", style, 120f, icon);
                disabled.interactable = false;
                PlaceTop((RectTransform)disabled.transform, 340f, y, 120f, 120f);
                y += 140f;
            }
            return y + 40f;
        }

        private static float Switches(RectTransform content, float y)
        {
            y = Header(content, y, "SWITCH (chạm để gạt khi Play)");
            var off = UiFactory.Switch(content, "SwitchOff", new Vector2(144f, 72f), false);
            PlaceTop((RectTransform)off.transform, -200f, y, 144f, 72f);
            var on = UiFactory.Switch(content, "SwitchOn", new Vector2(144f, 72f), true);
            PlaceTop((RectTransform)on.transform, 200f, y, 144f, 72f);
            return y + 72f + 60f;
        }

        private static float Sliders(RectTransform content, float y)
        {
            y = Header(content, y, "SLIDER 0% / 50% / 100% (kéo được khi Play)");
            foreach (var value in new[] { 0f, 0.5f, 1f })
            {
                var slider = UiFactory.Slider(content, $"Slider_{value}", new Vector2(800f, 70f));
                slider.value = value;
                PlaceTop((RectTransform)slider.transform, 0f, y, 800f, 70f);
                y += 90f;
            }
            return y + 30f;
        }

        private static float CardsAndPills(RectTransform content, float y, IReadOnlyDictionary<string, string> roles)
        {
            y = Header(content, y, "CARD + PILL + FLAT (tô màu)");
            for (var i = 0; i < 3; i++)
            {
                var card = UiFactory.CardFrame(content, $"Card{i + 1}");
                PlaceTop(card.rectTransform, -330f + 330f * i, y, 300f, 220f);
                var text = Label(card.transform, "Text", $"Card {i + 1}", 44, Color.white);
                UiFactory.Stretch(text.rectTransform);
            }
            y += 250f;

            var coin = UiFactory.Role(roles, "UI_Icon_Coin");
            var star = UiFactory.Role(roles, "UI_Icon_Star");
            var sprites = new[] { coin, star, coin };
            var labels = new[] { "12,500", "1,240", "99" };
            for (var i = 0; i < 3; i++)
            {
                var pill = UiFactory.Pill(content, $"Pill{i + 1}");
                PlaceTop(pill.rectTransform, -330f + 330f * i, y, 300f, 90f);
                var icon = UiFactory.Rect(pill.transform, "Icon");
                var iconImage = icon.gameObject.AddComponent<Image>();
                iconImage.sprite = sprites[i];
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                UiFactory.Place(icon, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(60f, 60f));
                var text = Label(pill.transform, "Text", labels[i], 40, Color.white);
                UiFactory.Place(text.rectTransform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(190f, 80f));
                text.alignment = TextAlignmentOptions.Right;
            }
            y += 120f;

            var flatColors = new[] { UiFactory.Orange, UiFactory.Blue, UiFactory.Purple };
            for (var i = 0; i < 3; i++)
            {
                var flat = UiFactory.Panel(content, $"Flat{i + 1}", flatColors[i], true);
                PlaceTop(flat.rectTransform, -330f + 330f * i, y, 300f, 90f);
                var text = Label(flat.transform, "Text", "Flat (Image.color)", 30, Color.white);
                UiFactory.Stretch(text.rectTransform);
            }
            return y + 90f + 50f;
        }

        private static float Bars(RectTransform content, float y)
        {
            y = Header(content, y, "PROGRESS BAR 0% / 35% / 100%");
            foreach (var value in new[] { 0f, 0.35f, 1f })
            {
                var bar = UiFactory.ProgressBar(content, $"Bar_{value}", new Vector2(800f, 48f), value);
                PlaceTop((RectTransform)bar.transform, 0f, y, 800f, 48f);
                y += 70f;
            }
            return y + 30f;
        }

        private static float Icons(RectTransform content, float y, IReadOnlyDictionary<string, string> roles)
        {
            y = Header(content, y, "ICON (tick/cross vẽ bằng kit; còn lại từ gói)");
            var skin = UiFactory.Skin;
            var sprites = new List<Sprite>
            {
                skin.Get(UiSkinSlot.IconTick), skin.Get(UiSkinSlot.IconCross),
                UiFactory.Role(roles, "UI_Icon_Coin"), UiFactory.Role(roles, "UI_Icon_Star"), UiFactory.Role(roles, "UI_Icon_Video"),
                UiFactory.Role(roles, "UI_Icon_Play"), UiFactory.Role(roles, "UI_Icon_Pause"), UiFactory.Role(roles, "UI_Icon_Home"),
                UiFactory.Role(roles, "UI_Icon_Settings"),
            };
            const float size = 96f;
            const float step = 112f;
            var x0 = -step * (sprites.Count - 1) * 0.5f;
            for (var i = 0; i < sprites.Count; i++)
            {
                var rt = UiFactory.Rect(content, $"Icon{i + 1}");
                var image = rt.gameObject.AddComponent<Image>();
                image.sprite = sprites[i];
                image.preserveAspect = true;
                image.raycastTarget = false;
                PlaceTop(rt, x0 + step * i, y, size, size);
            }
            return y + size + 20f;
        }

        // ---------- Tiện ích ----------

        /// <summary>Giữ nút ở sprite Pressed (để so sánh tĩnh) và hạ chữ/icon 4px như UiButtonFeedback khi nhấn.</summary>
        private static void FreezeAsPressed(Button button, UiButtonStyle style, UiButtonShape shape)
        {
            var image = button.GetComponent<Image>();
            image.sprite = UiFactory.Skin.Buttons(style, shape).pressed;
            Object.DestroyImmediate(button.GetComponent<UiSkinElement>());
            Object.DestroyImmediate(button.GetComponent<UiButtonFeedback>());
            button.transition = Selectable.Transition.None;
            foreach (RectTransform child in button.transform)
                child.anchoredPosition += new Vector2(0f, -UiButtonFeedback.PressOffset);
        }

        /// <summary>Nút gói ở trạng thái Pressed tĩnh: tint tối 15% + thu 0.95 (như lúc nhấn thật).</summary>
        private static void FreezePackAsPressed(Button button)
        {
            var image = button.GetComponent<Image>();
            image.color = UiFactory.PackPressedTint;
            Object.DestroyImmediate(button.GetComponent<UiButtonFeedback>());
            button.transition = Selectable.Transition.None;
            var rt = (RectTransform)button.transform;
            rt.localScale = Vector3.one * UiButtonFeedback.PressedScale;
        }

        private static void SetText(Button button, string text)
        {
            var label = button.GetComponentInChildren<TMP_Text>();
            Object.DestroyImmediate(label.GetComponent<LocalizedText>());
            label.text = text;
        }

        private static TMP_Text Label(Transform parent, string name, string text, int size, Color color)
        {
            var label = UiFactory.Text(parent, name, null, size, color);
            label.text = text;
            return label;
        }

        private static float Title(RectTransform content, float y, string text)
        {
            var title = Label(content, "Title", text, 56, Color.white);
            title.fontStyle = FontStyles.Bold;
            PlaceTop(title.rectTransform, 0f, y, 1000f, 90f);
            return y + 110f;
        }

        private static float Header(RectTransform content, float y, string text)
        {
            var header = Label(content, "Header", text, 36, HeaderColor);
            header.alignment = TextAlignmentOptions.Left;
            PlaceTop(header.rectTransform, 0f, y, 1000f, 60f);
            return y + 76f;
        }

        /// <summary>Đặt theo cạnh trên giữa: <paramref name="x"/> = tâm so với giữa nội dung, <paramref name="y"/> = khoảng cách từ đỉnh nội dung xuống cạnh trên phần tử.</summary>
        private static void PlaceTop(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
        }
    }
}
