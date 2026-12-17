using Poinpy.Editor.Art;
using Poinpy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    internal static class UiFactory
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

        public static readonly Color Card = new Color(0.20f, 0.13f, 0.38f, 1f);
        public static readonly Color Orange = new Color(1f, 0.58f, 0.12f);
        public static readonly Color Blue = new Color(0.22f, 0.58f, 0.98f);
        public static readonly Color Purple = new Color(0.55f, 0.34f, 0.95f);
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.45f);

        public const float ButtonLabelLift = UiSkinPainter.LedgeNormal;

        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        private static TMP_FontAsset font;

        public static TMP_FontAsset Font => font != null ? font : font = UiFontBuilder.LoadDefaultFont();

        public static UiSkin Skin => UiSkinBuilder.EnsureBuilt();

        public static Sprite Rounded() => Skin.Get(UiSkinSlot.Flat);

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public static Image Panel(Transform parent, string name, Color color, bool rounded)
        {
            var rt = Rect(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            if (rounded)
            {
                image.sprite = Rounded();
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        public static TMP_Text Text(Transform parent, string name, string key, int size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var rt = Rect(parent, name);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) text.font = Font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            if (!string.IsNullOrEmpty(key)) rt.gameObject.AddComponent<LocalizedText>().Key = key;
            return text;
        }

        public static Image Skinned(Transform parent, string name, UiSkinSlot slot)
        {
            var rt = Rect(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            var element = rt.gameObject.AddComponent<UiSkinElement>();
            element.ConfigureSlot(slot);
            element.Apply(Skin);
            return image;
        }

        public static Image Popup(Transform parent, string name) => Skinned(parent, name, UiSkinSlot.Popup);

        public const float PopupFrame = 9f;
        public const float PopupPadding = 36f;
        public const float PopupInset = PopupFrame + PopupPadding;

        public static TMP_Text PopupText(Transform popup, string name, string key, int size, Color color, float top, float height,
            TextAlignmentOptions alignment = TextAlignmentOptions.Top)
        {
            var text = Text(popup, name, key, size, color, alignment);
            var rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(PopupInset, -(top + height));
            rt.offsetMax = new Vector2(-PopupInset, -top);
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        public static Image CardFrame(Transform parent, string name) => Skinned(parent, name, UiSkinSlot.Card);

        public static Image Pill(Transform parent, string name) => Skinned(parent, name, UiSkinSlot.Pill);

        public static Button Button(Transform parent, string name, string key, Color color, Vector2 size, Sprite icon = null,
            bool labelRightOfIcon = false) =>
            Button(parent, name, key, UiSkinPainter.NearestStyle(color), size, icon, labelRightOfIcon);

        private static Sprite ResolveButtonIcon(string buttonName, UiButtonStyle style, Sprite icon)
        {
            var resolved = UiIconRules.Resolve(style, icon);
            if (icon != null && resolved == null)
                Debug.LogWarning($"[UiFactory] Nút '{buttonName}' ({style}): khung icon '{icon.name}' trùng màu nút → bỏ icon (quy tắc icon, xem UiFactory).");
            return resolved;
        }

        public static Button Button(Transform parent, string name, string key, UiButtonStyle style, Vector2 size, Sprite icon = null,
            bool labelRightOfIcon = false)
        {
            var button = ButtonBase(parent, name, style, size);
            icon = ResolveButtonIcon(name, style, icon);
            return Decorate(button, button.GetComponent<Image>(), key, size, icon, labelRightOfIcon, ButtonLabelLift);
        }

        public static Button ButtonBase(Transform parent, string name, UiButtonStyle style, Vector2 size)
        {
            var rt = Rect(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            rt.sizeDelta = size;
            var button = rt.gameObject.AddComponent<Button>();
            var element = rt.gameObject.AddComponent<UiSkinElement>();
            element.ConfigureButton(style, UiButtonShape.Large);
            element.Apply(Skin);
            rt.gameObject.AddComponent<UiButtonFeedback>();
            return button;
        }

        public static Image Badge(Transform parent, string name, UiButtonStyle style, UiButtonShape shape, Vector2 size)
        {
            var rt = Rect(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            rt.sizeDelta = size;
            var element = rt.gameObject.AddComponent<UiSkinElement>();
            element.ConfigureButton(style, shape);
            element.Apply(Skin);
            return image;
        }

        public const float IconFill = 0.6f;

        public static readonly Color PackPressedTint = new Color(0.85f, 0.85f, 0.85f, 1f);
        public static readonly Color PackDisabledTint = new Color(0.5f, 0.5f, 0.55f, 1f);

        public static Button PackButton(Transform parent, string name, Sprite framedSprite, float size)
        {
            var rt = Rect(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = framedSprite;
            image.preserveAspect = true;
            rt.sizeDelta = Vector2.one * size;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = Color.white,
                selectedColor = Color.white,
                pressedColor = PackPressedTint,
                disabledColor = PackDisabledTint,
                colorMultiplier = 1f,
                fadeDuration = 0.05f,
            };
            rt.gameObject.AddComponent<UiButtonFeedback>();
            return button;
        }

        public static Button IconButton(Transform parent, string name, UiButtonStyle style, float size, Sprite icon)
        {
            var rt = Rect(parent, name);
            rt.gameObject.AddComponent<Image>();
            rt.sizeDelta = Vector2.one * size;
            var button = rt.gameObject.AddComponent<Button>();
            var element = rt.gameObject.AddComponent<UiSkinElement>();
            element.ConfigureButton(style, UiButtonShape.Icon);
            element.Apply(Skin);
            rt.gameObject.AddComponent<UiButtonFeedback>();

            var iconRt = Rect(rt, "Icon");
            var iconImage = iconRt.gameObject.AddComponent<Image>();
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            Place(iconRt, Middle, new Vector2(0f, ButtonLabelLift * 0.5f), Vector2.one * size * IconFill);
            return button;
        }

        public static Button FlatButton(Transform parent, string name, string key, Color color, Vector2 size, Sprite icon = null,
            bool labelRightOfIcon = false)
        {
            var image = Panel(parent, name, color, true);
            image.rectTransform.sizeDelta = size;
            var button = image.gameObject.AddComponent<Button>();
            return Decorate(button, image, key, size, icon, labelRightOfIcon, 0f);
        }

        private static Button Decorate(Button button, Image image, string key, Vector2 size, Sprite icon, bool labelRightOfIcon, float lift)
        {
            button.targetGraphic = image;
            if (button.GetComponent<UiButtonFeedback>() == null) button.gameObject.AddComponent<UiButtonFeedback>();

            var label = Text(image.transform, "Label", key, Mathf.RoundToInt(size.y * 0.38f), Color.white);
            Stretch(label.rectTransform);
            label.enableAutoSizing = true;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = Mathf.RoundToInt(size.y * 0.2f);
            label.enableWordWrapping = false;
            label.margin = new Vector4(24f, 0f, 24f, lift);
            if (icon != null)
            {
                var iconRt = Rect(image.transform, "Icon");
                var iconImage = iconRt.gameObject.AddComponent<Image>();
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                Place(iconRt, new Vector2(0f, 0.5f), new Vector2(size.y * 0.15f, lift * 0.5f), Vector2.one * size.y * 0.7f);
                var inset = size.y * 0.9f;
                label.margin = new Vector4(inset, 0f, inset, lift);
                if (labelRightOfIcon)
                    label.margin = new Vector4(size.y * 0.15f + size.y * 0.7f + 16f, 0f, 24f, lift);
            }
            return button;
        }

        public static UiProgressBar ProgressBar(Transform parent, string name, Vector2 size, float value)
        {
            var track = Skinned(parent, name, UiSkinSlot.Bar);
            track.raycastTarget = false;
            track.rectTransform.sizeDelta = size;
            var fill = Skinned(track.transform, "Fill", UiSkinSlot.BarFill);
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(4f, 4f);
            fill.rectTransform.offsetMax = new Vector2(-4f, -4f);
            var bar = track.gameObject.AddComponent<UiProgressBar>();
            bar.Bind(fill.rectTransform);
            bar.Value = value;
            return bar;
        }

        public static Slider Slider(Transform parent, string name, Vector2 size, float handleSize = 44f)
        {
            var root = Panel(parent, name, Color.clear, false);
            root.rectTransform.sizeDelta = size;
            var slider = root.gameObject.AddComponent<Slider>();

            var background = Skinned(root.transform, "Background", UiSkinSlot.SliderTrack);
            background.raycastTarget = false;
            var backgroundRt = background.rectTransform;
            backgroundRt.anchorMin = new Vector2(0f, 0.5f);
            backgroundRt.anchorMax = new Vector2(1f, 0.5f);
            backgroundRt.pivot = Middle;
            backgroundRt.offsetMin = new Vector2(0f, -16f);
            backgroundRt.offsetMax = new Vector2(0f, 16f);

            var fillArea = Rect(root.transform, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(handleSize * 0.5f, -16f);
            fillArea.offsetMax = new Vector2(-handleSize * 0.5f, 16f);
            var fill = Skinned(fillArea, "Fill", UiSkinSlot.SliderFill);
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(-handleSize * 0.5f, 0f);
            fill.rectTransform.offsetMax = Vector2.zero;

            var handleArea = Rect(root.transform, "Handle Slide Area");
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.pivot = Middle;
            handleArea.sizeDelta = new Vector2(-handleSize, handleSize);
            handleArea.anchoredPosition = Vector2.zero;
            var handle = Skinned(handleArea, "Handle", UiSkinSlot.SliderKnob);
            handle.rectTransform.sizeDelta = new Vector2(handleSize, 0f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = 1f;
            return slider;
        }

        public static UiSwitch Switch(Transform parent, string name, Vector2 size, bool isOn)
        {
            var track = Skinned(parent, name, UiSkinSlot.SwitchOff);
            Object.DestroyImmediate(track.GetComponent<UiSkinElement>());
            track.rectTransform.sizeDelta = size;
            var knobSize = size.y - 2f * UiSwitch.KnobMargin;
            var knob = Skinned(track.transform, "Knob", UiSkinSlot.SwitchKnob);
            knob.raycastTarget = false;
            Place(knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(UiSwitch.KnobMargin, 0f), Vector2.one * knobSize);
            var toggle = track.gameObject.AddComponent<UiSwitch>();
            toggle.Bind(track, knob.rectTransform);
            toggle.SetIsOn(isOn, false);
            return toggle;
        }

        public static void Stack(RectTransform card, float spacing, float paddingTop, float paddingBottom, params RectTransform[] children)
        {
            var group = card.gameObject.AddComponent<VerticalLayoutGroup>();
            group.childAlignment = TextAnchor.UpperCenter;
            group.childControlWidth = false;
            group.childControlHeight = false;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
            group.spacing = spacing;
            group.padding = new RectOffset(0, 0, Mathf.RoundToInt(paddingTop), Mathf.RoundToInt(paddingBottom));

            var height = paddingTop + paddingBottom + spacing * Mathf.Max(0, children.Length - 1);
            foreach (var child in children) height += child.sizeDelta.y;
            card.sizeDelta = new Vector2(card.sizeDelta.x, height);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        }

        public static Sprite Role(System.Collections.Generic.IReadOnlyDictionary<string, string> roles, string role) =>
            SpriteRoles.RequireAt(roles, role);
    }
}
