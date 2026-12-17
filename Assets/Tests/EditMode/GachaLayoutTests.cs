using NUnit.Framework;
using Poinpy.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Poinpy.Tests
{
    /// <summary>
    /// Màn Gacha: nút quay không chồng chữ/giá, nút Tỷ lệ ngay dưới máy (giữa), thanh pity chiếm hết ngang, máy đủ lớn,
    /// 10 ô lưới không chồng nhau ở các tỉ lệ dọc (cách dựng canvas hiệu dụng như HubCollectionLayoutTests).
    /// </summary>
    public class GachaLayoutTests
    {
        [TestCase(1080, 1920)]
        [TestCase(1080, 2340)]
        [TestCase(1080, 2400)]
        [TestCase(1080, 1600)]
        public void Gacha_Layout_NoOverlapAndBalanced(int screenWidth, int screenHeight)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Hub), OpenSceneMode.Additive);
            try
            {
                var screen = Find(scene, "GachaScreen");
                Assert.IsNotNull(screen, "Hub.unity chưa có GachaScreen – chạy Poinpy/Build/Hub Scene.");
                screen.gameObject.SetActive(true);
                Prepare(screen, screenWidth, screenHeight, out var canvasRt);
                var size = $"{screenWidth}x{screenHeight}";
                var bounds = canvasRt.rect;

                // 1) Nút quay: tên nằm trên hàng giá, hai khối không chồng nhau; cả hai nằm trong nút.
                foreach (var button in new[] { "Pull1Button", "Pull10Button" })
                {
                    var root = RectOf(screen, button);
                    var label = RectOf(screen, button, "Label");
                    var row = RectOf(screen, button, "PriceRow");
                    Assert.IsFalse(label.Overlaps(row), $"{button}: tên chồng hàng giá ({size}) {label} vs {row}");
                    Assert.Greater(label.center.y, row.center.y, $"{button}: tên phải ở trên giá ({size})");
                    Assert.GreaterOrEqual(label.yMin, row.yMax - 0.01f, $"{button}: tên thấp hơn đỉnh hàng giá ({size})");
                    Assert.GreaterOrEqual(row.yMin, root.yMin - 0.01f, $"{button}: hàng giá tràn dưới ({size})");
                    Assert.LessOrEqual(label.yMax, root.yMax + 0.01f, $"{button}: tên tràn trên ({size})");
                }

                // 2) Pity chiếm hết chiều ngang (trừ lề), không có nút Tỷ lệ cạnh nó.
                var pity = RectOf(screen, "PityBar");
                var rate = RectOf(screen, "RateButton");
                var machine = RectOf(screen, "Machine");
                Assert.AreEqual(bounds.width - 2f * 24f, pity.width, 2f, $"Pity phải chiếm hết ngang ({size})");
                Assert.IsFalse(pity.Overlaps(rate), $"Tỷ lệ chồng pity ({size})");

                // 3) Tỷ lệ: ngay dưới máy, căn giữa, nhỏ hơn nút Quay.
                var pull1 = RectOf(screen, "Pull1Button");
                Assert.Less(rate.yMax, machine.yMin + 0.01f, $"Tỷ lệ phải dưới máy ({size})");
                Assert.AreEqual(bounds.center.x, rate.center.x, 1f, $"Tỷ lệ phải căn giữa ({size})");
                Assert.Less(rate.width, pull1.width, $"Tỷ lệ phải nhỏ hơn nút Quay ({size})");
                Assert.Greater(rate.yMin, pull1.yMax, $"Tỷ lệ chồng hàng nút ({size})");
                Assert.Less(machine.yMax, pity.yMin, $"Máy chồng pity ({size})");

                // 4) Máy ≥ 1.5× bản cũ (600) và cụm [máy + Tỷ lệ] cân giữa đáy NextLabel (dưới pity) ↔ hàng nút.
                Assert.GreaterOrEqual(machine.height, 899f, $"Máy phải phóng ~1.5× ({size})");
                var nextLabel = RectOf(screen, "PityBar", "NextLabel"); // vùng NextLabel treo dưới pity luôn được chừa chỗ
                var gapTop = nextLabel.yMin - machine.yMax;
                var gapBottom = rate.yMin - pull1.yMax;
                Assert.AreEqual(gapTop, gapBottom, 2f, $"Cụm máy phải cân giữa ({size})");
                Assert.Greater(gapTop, 0f);

                // 5) Lưới x10: 10 ô, không chồng nhau, nằm trong sân khấu.
                var grid = Find(screen, "ResultGrid");
                Assert.IsNotNull(grid, "Thiếu ResultGrid.");
                grid.gameObject.SetActive(true);
                Prepare(screen, screenWidth, screenHeight, out canvasRt);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)grid);
                var cells = new System.Collections.Generic.List<Rect>();
                for (var i = 0; i < 10; i++)
                {
                    var r = WorldRect((RectTransform)Find(grid, "Cell" + i));
                    Assert.Greater(r.width, 300f, $"Cell{i} quá hẹp ({size})");
                    Assert.Greater(r.height, 150f, $"Cell{i} quá thấp ({size})");
                    foreach (var other in cells) Assert.IsFalse(r.Overlaps(other), $"Cell{i} chồng ô khác ({size})");
                    Assert.Less(r.yMax, pity.yMin + 0.01f, $"Cell{i} chồng pity ({size})");
                    Assert.Greater(r.yMin, pull1.yMax - 0.01f, $"Cell{i} chồng hàng nút ({size})");
                    cells.Add(r);
                    var face = WorldRect((RectTransform)Find(Find(grid, "Cell" + i), "Square"));
                    var rarity = WorldRect((RectTransform)Find(Find(grid, "Cell" + i), "Rarity"));
                    var badge = WorldRect((RectTransform)Find(Find(grid, "Cell" + i), "BadgeRow"));
                    Assert.IsFalse(face.Overlaps(rarity), $"Cell{i}: thẻ chồng chữ độ hiếm ({size})");
                    Assert.IsFalse(face.Overlaps(badge), $"Cell{i}: thẻ chồng nhãn ({size})");
                    Assert.IsFalse(rarity.Overlaps(badge), $"Cell{i}: độ hiếm chồng nhãn ({size})");
                    Assert.AreEqual(face.width, face.height, 1f, $"Cell{i}: mặt thẻ phải vuông ({size})");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static Rect RectOf(Transform root, string name, string child = null)
        {
            var t = Find(root, name);
            Assert.IsNotNull(t, $"Thiếu {name}.");
            if (child != null)
            {
                t = Find(t, child);
                Assert.IsNotNull(t, $"Thiếu {name}/{child}.");
            }
            return WorldRect((RectTransform)t);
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

        private static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}
