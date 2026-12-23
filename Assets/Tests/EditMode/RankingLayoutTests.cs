using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Poinpy.Tests
{
    public class RankingLayoutTests
    {
        [TestCase(1080, 1920)]
        [TestCase(1080, 2340)]
        [TestCase(1080, 2400)]
        [TestCase(1080, 1600)]
        public void RankingScreen_TabsListsAndAchievementRow_DoNotOverlapOrOverflow(int screenWidth, int screenHeight)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Hub), OpenSceneMode.Additive);
            try
            {
                var screen = Find(scene, "RankingScreen");
                Assert.IsNotNull(screen, "Hub.unity chưa có RankingScreen – chạy Poinpy/Build/Hub Scene.");
                screen.gameObject.SetActive(true);
                var panel = FindChild(screen, "AchievementPanel");
                var boardPanel = FindChild(screen, "BoardPanel");
                panel.gameObject.SetActive(true);
                boardPanel.gameObject.SetActive(true);
                var template = (RectTransform)FindChild(panel, "RowTemplate");
                template.gameObject.SetActive(true);

                var longTitles = new[]
                {
                    ("Chiến thắng đầu tiên", "Vượt ải Boss của cả 3 biome"),
                    ("Frozen Explorer", "Beat the boss of all 3 biomes"),
                };
                var view = template.GetComponent<AchievementRowView>();
                Prepare(screen, screenWidth, screenHeight, out var canvasRt, () =>
                    view.Bind("collector", longTitles[0].Item1, longTitles[0].Item2, 1000, 1000, 2000, true, false, null));
                var size = $"{screenWidth}x{screenHeight}";
                var bounds = canvasRt.rect;

                var back = WorldRect((RectTransform)FindChild(screen, "BackButton"));
                var title = WorldRect((RectTransform)FindChild(screen, "Title"));
                Assert.IsFalse(back.Overlaps(title), $"Tiêu đề chồng nút Back ({size})");
                var tabs = WorldRect((RectTransform)FindChild(screen, "Tabs"));
                Assert.GreaterOrEqual(tabs.xMin, bounds.xMin, $"Tab tràn trái ({size})");
                Assert.LessOrEqual(tabs.xMax, bounds.xMax, $"Tab tràn phải ({size})");
                Assert.LessOrEqual(tabs.yMax, back.yMin + 0.01f, $"Tab chồng hàng Back ({size})");
                var board = WorldRect((RectTransform)FindChild(boardPanel, "Viewport"));
                var ach = WorldRect((RectTransform)FindChild(panel, "Viewport"));
                foreach (var list in new[] { board, ach })
                {
                    Assert.GreaterOrEqual(list.xMin, bounds.xMin, $"Danh sách tràn trái ({size})");
                    Assert.LessOrEqual(list.xMax, bounds.xMax, $"Danh sách tràn phải ({size})");
                    Assert.LessOrEqual(list.yMax, tabs.yMin + 0.01f, $"Danh sách chồng tab ({size})");
                    Assert.Greater(list.height, 600f, $"Danh sách quá thấp ({size})");
                }

                foreach (var (name, desc) in longTitles)
                {
                    view.Bind("collector", name, desc, 1000, 1000, 2000, true, false, null);
                    Prepare(screen, screenWidth, screenHeight, out _, null);
                    var row = WorldRect(template);
                    Assert.GreaterOrEqual(row.xMin, ach.xMin - 0.01f, $"Dòng tràn trái ({size})");
                    Assert.LessOrEqual(row.xMax, ach.xMax + 0.01f, $"Dòng tràn phải ({size})");
                    var parts = new List<string>();
                    var rects = new Dictionary<string, Rect>();
                    foreach (var n in new[] { "Name", "Description", "Progress", "ProgressText", "RewardIcon", "Reward", "ClaimButton" })
                    {
                        var t = (RectTransform)FindChild(template, n);
                        Assert.IsNotNull(t, $"Thiếu {n} trong dòng thành tựu.");
                        rects[n] = WorldRect(t);
                        parts.Add(n);
                        Assert.GreaterOrEqual(rects[n].xMin, row.xMin - 0.01f, $"{n} tràn trái dòng ({size}, {name})");
                        Assert.LessOrEqual(rects[n].xMax, row.xMax + 0.01f, $"{n} tràn phải dòng ({size}, {name})");
                        Assert.GreaterOrEqual(rects[n].yMin, row.yMin - 0.01f, $"{n} tràn dưới dòng ({size}, {name})");
                        Assert.LessOrEqual(rects[n].yMax, row.yMax + 0.01f, $"{n} tràn trên dòng ({size}, {name})");
                    }
                    for (var i = 0; i < parts.Count; i++)
                        for (var j = i + 1; j < parts.Count; j++)
                            Assert.IsFalse(rects[parts[i]].Overlaps(rects[parts[j]]), $"{parts[i]} chồng {parts[j]} ({size}, {name})");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase("vi", 1080, 1920)]
        [TestCase("vi", 1080, 2400)]
        [TestCase("en", 1080, 1920)]
        [TestCase("en", 1080, 2400)]
        public void RunHeightTexts_FitTheirBoxes(string language, int screenWidth, int screenHeight)
        {
            var previous = Localization.Language;
            Localization.Load(Resources.Load<TextAsset>(Localization.ResourcePath).text);
            Localization.SetLanguage(language);
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Hub), OpenSceneMode.Additive);
            try
            {
                var screen = Find(scene, "RankingScreen");
                Assert.IsNotNull(screen, "Hub.unity chưa có RankingScreen – chạy Poinpy/Build/Hub Scene.");
                screen.gameObject.SetActive(true);
                var panel = FindChild(screen, "AchievementPanel");
                var boardPanel = FindChild(screen, "BoardPanel");
                panel.gameObject.SetActive(true);
                boardPanel.gameObject.SetActive(true);
                var template = FindChild(panel, "RowTemplate");
                template.gameObject.SetActive(true);
                var stats = FindChild(boardPanel, "StatsText").GetComponent<TMPro.TMP_Text>();
                var description = FindChild(template, "Description").GetComponent<TMPro.TMP_Text>();
                var title = Localization.Get("ach.height_500.name");
                var desc = Localization.Get("ach.height_500.desc");
                Assert.AreNotEqual("ach.height_500.desc", desc, "strings.csv thiếu khoá ach.height_500.desc");
                Prepare(screen, screenWidth, screenHeight, out _, () =>
                {
                    stats.text = Localization.Format("rank.stats", 99999, 999);
                    template.GetComponent<AchievementRowView>().Bind("height_500", title, desc, 500, 500, 300, true, false, null);
                });
                var size = $"{language} {screenWidth}x{screenHeight}";
                foreach (var text in new[] { stats, description })
                {
                    text.ForceMeshUpdate();
                    var box = text.rectTransform.rect;
                    Assert.LessOrEqual(text.textBounds.size.x, box.width + 0.5f, $"{text.name} tràn ngang ({size}): \"{text.text}\"");
                    Assert.LessOrEqual(text.textBounds.size.y, box.height + 0.5f, $"{text.name} tràn dọc ({size}): \"{text.text}\"");
                }
                Assert.GreaterOrEqual(stats.fontSize, stats.fontSizeMin, $"StatsText nhỏ hơn cỡ tối thiểu ({size})");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                Localization.SetLanguage(previous);
            }
        }

        private static void Prepare(Transform root, int screenWidth, int screenHeight, out RectTransform canvasRt, System.Action beforeLayout)
        {
            var canvas = root.GetComponentInParent<Canvas>();
            var scale = Mathf.Sqrt(screenWidth / 1080f * (screenHeight / 1920f));
            canvas.renderMode = RenderMode.WorldSpace;
            canvasRt = (RectTransform)canvas.transform;
            canvasRt.sizeDelta = new Vector2(screenWidth / scale, screenHeight / scale);
            canvasRt.localScale = Vector3.one;
            canvasRt.position = Vector3.zero;
            beforeLayout?.Invoke();
            Canvas.ForceUpdateCanvases();
            var groups = canvasRt.GetComponentsInChildren<LayoutGroup>(false);
            for (var pass = 0; pass < 2; pass++)
                foreach (var layout in groups)
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)layout.transform);
        }

        private static Rect WorldRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
        }

        private static Transform Find(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
            return null;
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}
