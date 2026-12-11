using System.Collections.Generic;
using Poinpy.Run;
using Poinpy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Màn Tutorial Hub (UiFactory + TMP, không dùng PNG có chữ vẽ sẵn): tiêu đề + phụ đề, 5 thẻ bài
    /// (số thứ tự, tên, mô tả ngắn, dấu OK nếu xong trong phiên) xếp dọc bằng VerticalLayoutGroup, nút "Chơi toàn bộ" dưới đáy.
    /// </summary>
    internal static class HubTutorialUiBuilder
    {
        public const float CardHeight = 180f;
        public const float CardSpacing = 14f;
        public const float PlayAllHeight = 140f;
        public const float SubtitleHeight = 60f;


        public static GameObject Build(Transform root, out Button back)
        {
            var screen = HubCollectionUiBuilder.BuildFrameScreen(root, "TutorialHubScreen", "tut.hub.title", out var content, out back);

            var subtitleTop = HubCollectionUiBuilder.RowTop + HubCollectionUiBuilder.RowHeight + 16f;
            var subtitle = UiFactory.Text(content, "Subtitle", "tut.hub.subtitle", 40, new Color(1f, 1f, 1f, 0.75f));
            subtitle.enableAutoSizing = true;
            subtitle.fontSizeMax = 40;
            subtitle.fontSizeMin = 26;
            var srt = subtitle.rectTransform;
            srt.anchorMin = new Vector2(0f, 1f);
            srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(0.5f, 1f);
            srt.offsetMin = new Vector2(HubUiBuilder.SideMargin, -(subtitleTop + SubtitleHeight));
            srt.offsetMax = new Vector2(-HubUiBuilder.SideMargin, -subtitleTop);

            var listTop = subtitleTop + SubtitleHeight + 16f;
            var list = UiFactory.Rect(content, "Lessons");
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = new Vector2(1f, 1f);
            list.pivot = new Vector2(0.5f, 1f);
            var lessons = TutorialSteps.Lessons;
            var listHeight = lessons.Length * CardHeight + (lessons.Length - 1) * CardSpacing;
            list.offsetMin = new Vector2(HubUiBuilder.SideMargin, -(listTop + listHeight));
            list.offsetMax = new Vector2(-HubUiBuilder.SideMargin, -listTop);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = CardSpacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var buttons = new List<Button>();
            var badges = new List<GameObject>();
            for (var i = 0; i < lessons.Length; i++)
            {
                buttons.Add(BuildCard(list, i, lessons[i], out var badge));
                badges.Add(badge);
            }

            var playAll = UiFactory.Button(content, "PlayAllButton", "tut.hub.play_all", UiFactory.Orange, new Vector2(760f, PlayAllHeight));
            UiFactory.Place((RectTransform)playAll.transform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(760f, PlayAllHeight));

            var component = screen.AddComponent<TutorialHubScreen>();
            EditorSerialized.SetObjects(component, "lessonButtons", buttons.ToArray());
            EditorSerialized.SetObjects(component, "doneBadges", badges.ToArray());
            EditorSerialized.Set(component, "playAllButton", playAll);
            return screen;
        }

        private static Button BuildCard(Transform parent, int index, TutorialLesson lesson, out GameObject doneBadge)
        {
            var card = UiFactory.CardFrame(parent, "Lesson_" + (index + 1));
            var element = card.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = CardHeight;
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;

            // Ô số = mặt nút kit tím (huy hiệu tĩnh), cùng ngôn ngữ hình với nút.
            card.gameObject.AddComponent<UiButtonFeedback>();
            var number = UiFactory.Badge(card.transform, "Number", UiButtonStyle.Purple, UiButtonShape.Icon, Vector2.one * 108f);
            UiFactory.Place(number.rectTransform, new Vector2(0f, 0.5f), new Vector2(28f, 0f), Vector2.one * 108f);
            number.rectTransform.pivot = new Vector2(0f, 0.5f);
            var numberText = UiFactory.Text(number.transform, "Value", null, 60, Color.white);
            UiFactory.Stretch(numberText.rectTransform);
            numberText.text = (index + 1).ToString();
            numberText.fontStyle = FontStyles.Bold;
            numberText.rectTransform.offsetMin = new Vector2(0f, UiFactory.ButtonLabelLift); // chữ giữa mặt nút (trừ dải cạnh đáy)

            const float left = 150f;
            const float right = 150f;
            var title = UiFactory.Text(card.transform, "Title", lesson.TitleKey, 52, Color.white, TextAlignmentOptions.BottomLeft);
            Row(title, 0.5f, 1f, left, right);
            title.fontStyle = FontStyles.Bold;
            title.enableAutoSizing = true;
            title.fontSizeMax = 52;
            title.fontSizeMin = 32;
            var desc = UiFactory.Text(card.transform, "Desc", lesson.DescKey, 38, new Color(1f, 1f, 1f, 0.75f), TextAlignmentOptions.TopLeft);
            Row(desc, 0f, 0.5f, left, right);
            desc.enableWordWrapping = true;
            desc.enableAutoSizing = true;
            desc.fontSizeMax = 38;
            desc.fontSizeMin = 24;

            // Dấu hoàn thành = mặt nút kit xanh lá + dấu tick của kit.
            var badge = UiFactory.Badge(card.transform, "DoneBadge", UiButtonStyle.Green, UiButtonShape.Icon, Vector2.one * 96f);
            UiFactory.Place(badge.rectTransform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), Vector2.one * 96f);
            badge.rectTransform.pivot = new Vector2(1f, 0.5f);
            var tick = UiFactory.Skinned(badge.transform, "Tick", UiSkinSlot.IconTick);
            tick.raycastTarget = false;
            UiFactory.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, UiFactory.ButtonLabelLift * 0.5f), Vector2.one * 60f);
            badge.gameObject.SetActive(false);
            doneBadge = badge.gameObject;
            return button;
        }

        /// <summary>Hàng chữ nằm trong nửa [yMin, yMax] của thẻ, chừa lề trái/phải.</summary>
        private static void Row(TMP_Text text, float yMin, float yMax, float left, float right)
        {
            var rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, yMin);
            rt.anchorMax = new Vector2(1f, yMax);
            rt.offsetMin = new Vector2(left, 4f);
            rt.offsetMax = new Vector2(-right, -4f);
        }
    }
}
