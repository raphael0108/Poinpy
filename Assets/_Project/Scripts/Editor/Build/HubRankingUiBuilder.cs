using System.Collections.Generic;
using Poinpy.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Editor.Build
{
    /// <summary>
    /// Màn "Xếp hạng &amp; Thành tựu" của Hub: khung chung (Back + tiêu đề), hàng 2 tab, danh sách cuộn cho mỗi tab.
    /// Dòng bảng xếp hạng / thành tựu chỉ dựng MỘT MẪU (tắt sẵn) – <see cref="RankingScreen"/> nhân bản lúc chạy theo dữ liệu thật.
    /// Kích thước tính cho canvas hẹp nhất hỗ trợ ≈ 920px (nội dung 872px).
    /// </summary>
    internal static class HubRankingUiBuilder
    {
        public const float TabHeight = 100f;
        public const float TabGap = 16f;
        public const float BoardRowHeight = 132f;
        public const float AchievementRowHeight = 176f;
        public const float RowSpacing = 14f;
        public const float FooterHeight = 80f;
        public const float HighlightBorder = 5f;
        public const float HintHeight = 70f;

        private static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        private static readonly Color Soft = new Color(1f, 1f, 1f, 0.78f);

        public static GameObject Build(Transform root, IReadOnlyDictionary<string, string> roles, out Button back)
        {
            var screen = HubCollectionUiBuilder.BuildFrameScreen(root, "RankingScreen", "rank.title", out var content, out back);

            // Hàng tab ngay dưới hàng Back + tiêu đề.
            var tabsTop = HubCollectionUiBuilder.RowTop + HubCollectionUiBuilder.RowHeight + HubCollectionUiBuilder.HeaderGap;
            var tabRow = UiFactory.Rect(content, "Tabs");
            tabRow.anchorMin = new Vector2(0f, 1f);
            tabRow.anchorMax = new Vector2(1f, 1f);
            tabRow.pivot = new Vector2(0.5f, 1f);
            tabRow.offsetMin = new Vector2(HubUiBuilder.SideMargin, -(tabsTop + TabHeight));
            tabRow.offsetMax = new Vector2(-HubUiBuilder.SideMargin, -tabsTop);
            var layout = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            layout.spacing = TabGap;
            var boardTab = UiFactory.Button(tabRow, "BoardTab", "rank.tab.board", UiFactory.Orange, new Vector2(400f, TabHeight));
            var achievementTab = UiFactory.Button(tabRow, "AchievementTab", "rank.tab.ach", UiFactory.Orange, new Vector2(400f, TabHeight));
            var dot = UiFactory.Panel(achievementTab.transform, "NotifyDot", new Color(0.95f, 0.15f, 0.2f), true);
            dot.raycastTarget = false;
            UiFactory.Place(dot.rectTransform, new Vector2(1f, 1f), new Vector2(-14f, -14f), Vector2.one * 34f);
            dot.gameObject.SetActive(false);

            var listTop = tabsTop + TabHeight + 16f;

            // ----- Tab Xếp hạng -----
            var boardPanel = UiFactory.Rect(content, "BoardPanel");
            UiFactory.Stretch(boardPanel);
            var boardList = BuildList(boardPanel, listTop, FooterHeight + 24f, out var boardContent);
            var boardTemplate = BuildBoardRow(boardContent);
            // Gợi ý khi bảng chưa đầy (con của Content → nằm cuối danh sách).
            var hint = UiFactory.Text(boardContent, "FewRunsHint", "rank.more", 36, new Color(1f, 1f, 1f, 0.5f));
            hint.enableWordWrapping = true;
            hint.raycastTarget = false;
            hint.gameObject.AddComponent<LayoutElement>().preferredHeight = HintHeight;
            hint.gameObject.SetActive(false);
            var empty = UiFactory.Text(boardPanel, "EmptyLabel", "rank.empty", 52, Soft);
            empty.enableWordWrapping = true;
            UiFactory.Place(empty.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 240f));
            var stats = UiFactory.Text(boardPanel, "StatsText", null, 38, Soft);
            stats.enableAutoSizing = true;
            stats.fontSizeMax = 38;
            stats.fontSizeMin = 24;
            UiFactory.Place(stats.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(860f, FooterHeight));
            boardList.transform.SetAsFirstSibling();

            // ----- Tab Thành tựu -----
            var achievementPanel = UiFactory.Rect(content, "AchievementPanel");
            UiFactory.Stretch(achievementPanel);
            BuildList(achievementPanel, listTop, 24f, out var achievementContent);
            var achievementTemplate = BuildAchievementRow(achievementContent, UiFactory.Role(roles, "UI_Icon_Ranking"),
                UiFactory.Role(roles, "UI_Icon_Coin"));

            var component = screen.AddComponent<RankingScreen>();
            EditorSerialized.Set(component, "boardTab", boardTab);
            EditorSerialized.Set(component, "achievementTab", achievementTab);
            EditorSerialized.Set(component, "achievementTabDot", dot.gameObject);
            EditorSerialized.Set(component, "boardPanel", boardPanel.gameObject);
            EditorSerialized.Set(component, "achievementPanel", achievementPanel.gameObject);
            EditorSerialized.Set(component, "boardContent", boardContent);
            EditorSerialized.Set(component, "boardTemplate", boardTemplate);
            EditorSerialized.Set(component, "emptyLabel", empty.gameObject);
            EditorSerialized.Set(component, "fewRunsHint", hint.gameObject);
            EditorSerialized.Set(component, "statsText", stats);
            EditorSerialized.Set(component, "achievementContent", achievementContent);
            EditorSerialized.Set(component, "achievementTemplate", achievementTemplate);
            achievementPanel.gameObject.SetActive(false);
            return screen;
        }

        /// <summary>ScrollRect dọc: Scroll → Viewport (RectMask2D) → Content (VerticalLayoutGroup, cao theo số dòng).</summary>
        private static RectTransform BuildList(Transform parent, float topInset, float bottomInset, out RectTransform content)
        {
            var scrollImage = UiFactory.Panel(parent, "Scroll", Color.clear, false); // raycast để kéo cả ở khe giữa các dòng
            var scrollRt = scrollImage.rectTransform;
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(HubUiBuilder.SideMargin, bottomInset);
            scrollRt.offsetMax = new Vector2(-HubUiBuilder.SideMargin, -topInset);

            var viewport = UiFactory.Rect(scrollRt, "Viewport");
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = UiFactory.Rect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            column.spacing = RowSpacing;
            column.padding = new RectOffset(0, 0, 8, 24);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 60f;
            return scrollRt;
        }

        private static LeaderboardRowView BuildBoardRow(Transform parent)
        {
            var row = UiFactory.Pill(parent, "RowTemplate");
            row.raycastTarget = false;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = BoardRowHeight;

            // Viền vàng = ô bo góc vàng phủ kín dòng + một Pill tối (cùng kiểu dòng) thụt vào 5px → nền dòng giữ tối, chữ không đổi tương phản.
            var highlight = UiFactory.Panel(row.transform, "Highlight", Gold, true);
            highlight.raycastTarget = false;
            UiFactory.Stretch(highlight.rectTransform);
            var inner = UiFactory.Pill(highlight.transform, "Inner");
            inner.raycastTarget = false;
            UiFactory.Stretch(inner.rectTransform);
            inner.rectTransform.offsetMin = new Vector2(HighlightBorder, HighlightBorder);
            inner.rectTransform.offsetMax = new Vector2(-HighlightBorder, -HighlightBorder);
            highlight.rectTransform.SetAsFirstSibling();

            var rank = UiFactory.Text(row.transform, "Rank", null, 60, Color.white);
            rank.fontStyle = FontStyles.Bold;
            // Cột hạng rộng 150 (tới x=170) + tự co chữ cho "#10"/"#100"; điểm/thông tin bắt đầu từ x=190 → có khe ≥ 20px.
            rank.enableAutoSizing = true;
            rank.fontSizeMax = 60;
            rank.fontSizeMin = 34;
            UiFactory.Place(rank.rectTransform, new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(150f, 90f));
            var score = UiFactory.Text(row.transform, "Score", null, 58, Color.white, TextAlignmentOptions.MidlineLeft);
            score.fontStyle = FontStyles.Bold;
            UiFactory.Place(score.rectTransform, new Vector2(0f, 1f), new Vector2(190f, -12f), new Vector2(330f, 66f));
            var info = UiFactory.Text(row.transform, "Info", null, 32, Soft, TextAlignmentOptions.MidlineLeft);
            info.enableAutoSizing = true;
            info.fontSizeMax = 32;
            info.fontSizeMin = 20;
            UiFactory.Place(info.rectTransform, new Vector2(0f, 0f), new Vector2(190f, 14f), new Vector2(450f, 44f));
            var outcome = UiFactory.Text(row.transform, "Outcome", null, 44, Color.white, TextAlignmentOptions.MidlineRight);
            outcome.fontStyle = FontStyles.Bold;
            UiFactory.Place(outcome.rectTransform, new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(190f, 56f));
            // Nhãn "Vừa chơi": pill vàng đặc + chữ tím đậm (tương phản cao), không dựa vào nền dòng.
            var latestPill = UiFactory.Panel(row.transform, "LatestPill", Gold, true);
            latestPill.raycastTarget = false;
            UiFactory.Place(latestPill.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, 14f), new Vector2(190f, 40f));
            var latest = UiFactory.Text(latestPill.transform, "LatestTag", null, 28, new Color(0.16f, 0.07f, 0.34f), TextAlignmentOptions.Center);
            latest.fontStyle = FontStyles.Bold;
            latest.enableAutoSizing = true;
            latest.fontSizeMax = 28;
            latest.fontSizeMin = 18;
            UiFactory.Stretch(latest.rectTransform);

            var view = row.gameObject.AddComponent<LeaderboardRowView>();
            EditorSerialized.Set(view, "rankText", rank);
            EditorSerialized.Set(view, "scoreText", score);
            EditorSerialized.Set(view, "infoText", info);
            EditorSerialized.Set(view, "outcomeText", outcome);
            EditorSerialized.Set(view, "latestTag", latest);
            EditorSerialized.Set(view, "latestPill", latestPill.gameObject);
            EditorSerialized.Set(view, "highlight", highlight.gameObject);
            EditorSerialized.Set(view, "highlightBorder", highlight);
            row.gameObject.SetActive(false);
            return view;
        }

        private static AchievementRowView BuildAchievementRow(Transform parent, Sprite trophy, Sprite coin)
        {
            var row = UiFactory.CardFrame(parent, "RowTemplate");
            row.raycastTarget = false;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = AchievementRowHeight;

            var icon = UiFactory.Panel(row.transform, "Icon", Color.white, false);
            icon.sprite = trophy;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UiFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(24f, 0f), Vector2.one * 92f);

            var title = UiFactory.Text(row.transform, "Name", null, 44, Color.white, TextAlignmentOptions.MidlineLeft);
            title.fontStyle = FontStyles.Bold;
            title.enableAutoSizing = true;
            title.fontSizeMax = 44;
            title.fontSizeMin = 26;
            UiFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(136f, -14f), new Vector2(480f, 54f));
            var description = UiFactory.Text(row.transform, "Description", null, 30, Soft, TextAlignmentOptions.MidlineLeft);
            description.enableAutoSizing = true;
            description.fontSizeMax = 30;
            description.fontSizeMin = 20;
            UiFactory.Place(description.rectTransform, new Vector2(0f, 1f), new Vector2(136f, -68f), new Vector2(480f, 42f));

            var bar = UiFactory.ProgressBar(row.transform, "Progress", new Vector2(290f, 26f), 0f);
            UiFactory.Place((RectTransform)bar.transform, new Vector2(0f, 0f), new Vector2(136f, 24f), new Vector2(290f, 26f));
            var progress = UiFactory.Text(row.transform, "ProgressText", null, 30, Soft, TextAlignmentOptions.MidlineLeft);
            UiFactory.Place(progress.rectTransform, new Vector2(0f, 0f), new Vector2(436f, 17f), new Vector2(160f, 40f));

            var rewardIcon = UiFactory.Panel(row.transform, "RewardIcon", Color.white, false);
            rewardIcon.sprite = coin;
            rewardIcon.preserveAspect = true;
            rewardIcon.raycastTarget = false;
            UiFactory.Place(rewardIcon.rectTransform, new Vector2(1f, 1f), new Vector2(-24f - 118f, -18f), Vector2.one * 48f);
            var reward = UiFactory.Text(row.transform, "Reward", null, 44, Gold, TextAlignmentOptions.MidlineRight);
            reward.fontStyle = FontStyles.Bold;
            UiFactory.Place(reward.rectTransform, new Vector2(1f, 1f), new Vector2(-24f, -14f), new Vector2(114f, 56f));
            reward.enableAutoSizing = true;
            reward.fontSizeMax = 44;
            reward.fontSizeMin = 24;

            var claim = UiFactory.Button(row.transform, "ClaimButton", "ach.claim", UiFactory.Orange, new Vector2(190f, 76f));
            UiFactory.Place((RectTransform)claim.transform, new Vector2(1f, 0f), new Vector2(-24f, 18f), new Vector2(190f, 76f));
            var claimed = UiFactory.Text(row.transform, "ClaimedLabel", "ach.claimed", 36, new Color(0.45f, 0.9f, 0.55f));
            claimed.fontStyle = FontStyles.Bold;
            UiFactory.Place(claimed.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, 30f), new Vector2(190f, 50f));

            var view = row.gameObject.AddComponent<AchievementRowView>();
            EditorSerialized.Set(view, "nameText", title);
            EditorSerialized.Set(view, "descriptionText", description);
            EditorSerialized.Set(view, "progressBar", bar);
            EditorSerialized.Set(view, "progressText", progress);
            EditorSerialized.Set(view, "rewardText", reward);
            EditorSerialized.Set(view, "claimButton", claim);
            EditorSerialized.Set(view, "claimedLabel", claimed.gameObject);
            row.gameObject.SetActive(false);
            return view;
        }
    }
}
