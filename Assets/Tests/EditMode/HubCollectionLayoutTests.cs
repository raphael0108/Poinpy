using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Poinpy.Tests
{
    /// <summary>
    /// Tủ đồ / Shop: ô đủ to để bấm, lưới không tràn ngang, các khối trong ô và trong header không chồng nhau ở các tỉ lệ dọc
    /// (cùng cách dựng canvas hiệu dụng như HubLayoutTests).
    /// </summary>
    public class HubCollectionLayoutTests
    {
        private const float MinTapSize = 200f; // px canvas (≈ 9 mm trên máy 6")

        [TestCase("ShopScreen", 1080, 1920)]
        [TestCase("ShopScreen", 1080, 2340)]
        [TestCase("ShopScreen", 1080, 2400)]
        [TestCase("ShopScreen", 1080, 1600)]
        [TestCase("WardrobeScreen", 1080, 1920)]
        [TestCase("WardrobeScreen", 1080, 2340)]
        [TestCase("WardrobeScreen", 1080, 2400)]
        [TestCase("WardrobeScreen", 1080, 1600)]
        public void Screen_GridAndHeader_DoNotOverlapOrOverflow(string screenName, int screenWidth, int screenHeight)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Hub), OpenSceneMode.Additive);
            try
            {
                var screen = Find(scene, screenName);
                Assert.IsNotNull(screen, $"Hub.unity chưa có {screenName} – chạy Poinpy/Build/Hub Scene.");
                screen.gameObject.SetActive(true); // layout chỉ tính cho object đang bật
                Prepare(screen, screenWidth, screenHeight, out var canvasRt);
                var bounds = canvasRt.rect;
                var size = $"{screenWidth}x{screenHeight}";

                var viewport = WorldRect((RectTransform)FindChild(screen, "Viewport"));
                var back = WorldRect((RectTransform)FindChild(screen, "BackButton"));
                var title = WorldRect((RectTransform)FindChild(screen, "Title"));
                Assert.IsFalse(back.Overlaps(title), $"Tiêu đề chồng nút Back ({size})");
                Assert.GreaterOrEqual(viewport.xMin, bounds.xMin, $"Lưới tràn trái ({size})");
                Assert.LessOrEqual(viewport.xMax, bounds.xMax, $"Lưới tràn phải ({size})");
                Assert.LessOrEqual(viewport.yMax, back.yMin + 0.01f, $"Lưới chồng hàng Back ({size})");

                if (screenName == "WardrobeScreen") CheckWardrobeHeader(screen, viewport, size);

                var cards = new List<Transform>();
                foreach (var t in screen.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Card_")) cards.Add(t);
                Assert.AreEqual(8, cards.Count, "Phải có đủ 8 ô skin.");

                var rects = new List<Rect>();
                foreach (var card in cards)
                {
                    var r = WorldRect((RectTransform)card);
                    Assert.GreaterOrEqual(r.width, MinTapSize, $"{card.name} quá hẹp để bấm ({size})");
                    Assert.GreaterOrEqual(r.height, MinTapSize, $"{card.name} quá thấp để bấm ({size})");
                    Assert.GreaterOrEqual(r.xMin, viewport.xMin - 0.01f, $"{card.name} tràn trái viewport ({size})");
                    Assert.LessOrEqual(r.xMax, viewport.xMax + 0.01f, $"{card.name} tràn phải viewport ({size})");
                    foreach (var other in rects) Assert.IsFalse(r.Overlaps(other), $"{card.name} chồng ô khác ({size})");
                    rects.Add(r);
                    CheckCardContents(card, r, size);
                }

                // Số hàng quá viewport (Shop) thì phải cuộn được: nội dung cao hơn khung nhìn.
                var grid = (RectTransform)FindChild(screen, "Grid");
                var scroll = screen.GetComponentInChildren<ScrollRect>(true);
                Assert.IsNotNull(scroll, "Thiếu ScrollRect.");
                Assert.AreSame(grid, scroll.content);
                Assert.IsFalse(scroll.horizontal);
                Assert.IsTrue(scroll.vertical);
                if (screenName == "ShopScreen")
                    Assert.Greater(grid.rect.height, viewport.height - 1f, $"Shop phải có nội dung cuộn ({size})");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void CheckWardrobeHeader(Transform screen, Rect viewport, string size)
        {
            var names = new[] { "PreviewFrame", "Name", "Rarity", "BuffPanel", "ActionSlot" };
            var rects = new Dictionary<string, Rect>();
            foreach (var n in names)
            {
                var t = FindChild(screen, n);
                Assert.IsNotNull(t, $"Thiếu {n} trong Tủ đồ.");
                rects[n] = WorldRect((RectTransform)t);
                Assert.GreaterOrEqual(rects[n].yMin, viewport.yMax - 0.01f, $"{n} chồng lưới ({size})");
            }
            for (var i = 0; i < names.Length; i++)
                for (var j = i + 1; j < names.Length; j++)
                    Assert.IsFalse(rects[names[i]].Overlaps(rects[names[j]]), $"{names[i]} chồng {names[j]} ({size}): {rects[names[i]]} vs {rects[names[j]]}");
            Assert.GreaterOrEqual(rects["ActionSlot"].height, MinTapSize / 2f, $"Nút Trang bị quá thấp ({size})");
        }

        private static void CheckCardContents(Transform card, Rect cardRect, string size)
        {
            var parts = new List<string>();
            foreach (var n in new[] { "Pose", "Name", "Rarity", "Price", "Status" })
                if (FindChild(card, n) != null) parts.Add(n);
            var rects = new Dictionary<string, Rect>();
            foreach (var n in parts)
            {
                rects[n] = WorldRect((RectTransform)FindChild(card, n));
                Assert.GreaterOrEqual(rects[n].xMin, cardRect.xMin - 0.01f, $"{card.name}/{n} tràn trái ({size})");
                Assert.LessOrEqual(rects[n].xMax, cardRect.xMax + 0.01f, $"{card.name}/{n} tràn phải ({size})");
                Assert.GreaterOrEqual(rects[n].yMin, cardRect.yMin - 0.01f, $"{card.name}/{n} tràn dưới ({size})");
                Assert.LessOrEqual(rects[n].yMax, cardRect.yMax + 0.01f, $"{card.name}/{n} tràn trên ({size})");
            }
            for (var i = 0; i < parts.Count; i++)
                for (var j = i + 1; j < parts.Count; j++)
                {
                    if (parts[i] == "Price" && parts[j] == "Status") continue; // cùng một dải đáy, chỉ hiện một
                    Assert.IsFalse(rects[parts[i]].Overlaps(rects[parts[j]]), $"{card.name}: {parts[i]} chồng {parts[j]} ({size})");
                }
        }

        private static void Prepare(Transform root, int screenWidth, int screenHeight, out RectTransform canvasRt)
        {
            var canvas = root.GetComponentInParent<Canvas>();
            var scale = Mathf.Sqrt(screenWidth / 1080f * (screenHeight / 1920f));
            canvas.renderMode = RenderMode.WorldSpace;
            canvasRt = (RectTransform)canvas.transform;
            canvasRt.sizeDelta = new Vector2(screenWidth / scale, screenHeight / scale);
            canvasRt.localScale = Vector3.one;
            canvasRt.position = Vector3.zero;
            Canvas.ForceUpdateCanvases();
            // Từ ngoài vào trong để LayoutGroup/ContentSizeFitter lồng nhau ổn định.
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
