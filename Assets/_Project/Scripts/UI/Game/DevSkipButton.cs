using Poinpy.Core;
using Poinpy.Run;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class DevSkipButton : MonoBehaviour
    {
        public const string ObjectName = "DevSkipButton";
        private const int SortingOrder = 900;
        private static readonly Vector2 Size = new Vector2(220f, 64f);
        private static readonly Vector2 Margin = new Vector2(12f, 12f);

        private RunDirector director;

        public Button Button { get; private set; }

        public static DevSkipButton Create(RunDirector director)
        {
            if (!DevShortcuts.Enabled || director == null) return null;
            var root = new GameObject(ObjectName, typeof(RectTransform));
            root.transform.SetParent(director.transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            var buttonGo = new GameObject("Button", typeof(RectTransform));
            buttonGo.transform.SetParent(root.transform, false);
            var rect = (RectTransform)buttonGo.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-Margin.x, Margin.y);
            rect.sizeDelta = Size;
            var image = buttonGo.AddComponent<Image>();
            image.color = new Color(0.75f, 0.1f, 0.1f, 0.75f);
            var button = buttonGo.AddComponent<Button>();

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(buttonGo.transform, false);
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var label = labelGo.AddComponent<TextMeshProUGUI>();
            var font = FindObjectOfType<TMP_Text>(true);
            if (font != null && font != label) label.font = font.font;
            label.text = Localization.Get("dev.skip_stage");
            label.fontSize = 30f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;

            var view = root.AddComponent<DevSkipButton>();
            view.director = director;
            view.Button = button;
            button.onClick.AddListener(view.Click);
            return view;
        }

        public void Click()
        {
            if (director != null) director.DevSkipStage();
        }
    }
}
