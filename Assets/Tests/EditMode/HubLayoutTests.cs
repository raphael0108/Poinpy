using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Poinpy.Tests
{
    public class HubLayoutTests
    {
        [TestCase(1080, 1920)]
        [TestCase(1080, 2340)]
        [TestCase(1080, 2400)]
        [TestCase(1080, 1600)]
        public void Hub_BarsAndHome_DoNotOverlap(int screenWidth, int screenHeight)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Hub), OpenSceneMode.Additive);
            try
            {
                var root = Find(scene, "Hub");
                Assert.IsNotNull(root, "Hub.unity chưa có Hub – chạy Poinpy/Build/Hub Scene.");
                var size = Prepare(root, screenWidth, screenHeight, out var canvasRt);

                var top = new[] { "CoinBox", "BadgeBox", "SettingsButton" };
                var bottom = new[] { "GachaButton", "ShopButton", "PlayButton", "WardrobeButton", "RankingButton" };
                var home = new[] { "NamePlate", "BuffPanel" };
                var all = new List<string>();
                all.AddRange(top);
                all.AddRange(bottom);
                all.AddRange(home);

                var rects = new Dictionary<string, Rect>();
                foreach (var n in all)
                {
                    var t = FindChild(root, n);
                    Assert.IsNotNull(t, $"Thiếu {n} trong Hub.");
                    rects[n] = WorldRect((RectTransform)t);
                }

                var bounds = canvasRt.rect;
                foreach (var n in all)
                {
                    Assert.GreaterOrEqual(rects[n].xMin, bounds.xMin - 0.01f, $"{n} tràn trái ({size})");
                    Assert.LessOrEqual(rects[n].xMax, bounds.xMax + 0.01f, $"{n} tràn phải ({size})");
                    Assert.GreaterOrEqual(rects[n].yMin, bounds.yMin - 0.01f, $"{n} tràn dưới ({size})");
                    Assert.LessOrEqual(rects[n].yMax, bounds.yMax + 0.01f, $"{n} tràn trên ({size})");
                }

                for (var i = 0; i < all.Count; i++)
                    for (var j = i + 1; j < all.Count; j++)
                        Assert.IsFalse(rects[all[i]].Overlaps(rects[all[j]]),
                            $"{all[i]} chồng {all[j]} ở canvas {size}: {rects[all[i]]} vs {rects[all[j]]}");

                Assert.Greater(rects["PlayButton"].width, rects["GachaButton"].width, "Play phải to nhất.");
                Assert.Greater(rects["PlayButton"].height, rects["GachaButton"].height, "Play phải cao nhất.");
                var playX = rects["PlayButton"].center.x;
                Assert.AreEqual(bounds.center.x, playX, 1f, "Play phải nằm giữa.");
                Assert.AreEqual(rects["CoinBox"].height, rects["BadgeBox"].height, 0.5f);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase(1080, 1920)]
        [TestCase(1080, 2340)]
        [TestCase(1080, 2400)]
        public void GameHud_ShieldChip_IsFirstItemOfBuffRow_InBottomLeftCorner_AboveEnergyBar(int screenWidth, int screenHeight)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Game), OpenSceneMode.Additive);
            try
            {
                var hud = Find(scene, "Hud");
                Assert.IsNotNull(hud, "Game.unity chưa có Hud – chạy Poinpy/Build/Game UI.");
                Prepare(hud, screenWidth, screenHeight, out var canvasRt);

                var row = FindChild(hud, "BuffRow");
                var chip = FindChild(hud, "ShieldChip");
                var template = FindChild(hud, "BuffChipTemplate");
                var launch = FindChild(hud, "LaunchBox");
                var stagePlate = FindChild(hud, "StagePlate");
                var timerPlate = FindChild(hud, "TimerPlate");
                Assert.IsNotNull(row, "Thiếu BuffRow.");
                Assert.IsNotNull(chip, "Thiếu ShieldChip.");
                Assert.IsNull(launch, "Ô lượt phóng đã bỏ khỏi HUD – LaunchBox không được còn.");
                Assert.AreSame(row, chip.parent, "Khiên phải nằm trong hàng buff.");
                Assert.AreEqual(0, chip.GetSiblingIndex(), "Khiên phải đứng đầu hàng buff.");
                Assert.AreEqual(((RectTransform)template).sizeDelta, ((RectTransform)chip).sizeDelta, "Khiên cùng kích thước icon buff.");
                Assert.IsNotNull(chip.GetComponent<Image>(), "Khiên phải có nền như icon buff.");

                var wasActive = chip.gameObject.activeSelf;
                chip.gameObject.SetActive(true);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)row);
                var chipRect = WorldRect((RectTransform)chip);
                var energyRect = WorldRect((RectTransform)FindChild(hud, "EnergyBar"));
                var canvasRect = WorldRect(canvasRt);
                Assert.GreaterOrEqual(chipRect.yMin, energyRect.yMax, "Hàng buff phải nằm ngay trên thanh năng lượng.");
                Assert.Less(chipRect.yMax, canvasRect.yMin + canvasRect.height * 0.25f, "Hàng buff phải ở góc dưới màn.");
                Assert.Less(chipRect.xMax, canvasRect.center.x, "Hàng buff phải ở nửa trái màn.");
                Assert.IsFalse(chipRect.Overlaps(WorldRect((RectTransform)stagePlate)), "Hàng buff không được chạm thanh tên ải.");
                var rowRect = WorldRect((RectTransform)row);
                Assert.IsFalse(rowRect.Overlaps(WorldRect((RectTransform)timerPlate)), "Hàng buff không được chạm đồng hồ.");
                Assert.LessOrEqual(chipRect.xMax, canvasRt.rect.xMax - 100f, "Khiên không được chạm mép/thanh độ cao bên phải.");
                chip.gameObject.SetActive(wasActive);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static Vector2 Prepare(Transform root, int screenWidth, int screenHeight, out RectTransform canvasRt)
        {
            var canvas = root.GetComponentInParent<Canvas>();
            var scale = Mathf.Sqrt(screenWidth / 1080f * (screenHeight / 1920f));
            var size = new Vector2(screenWidth / scale, screenHeight / scale);
            canvas.renderMode = RenderMode.WorldSpace;
            canvasRt = (RectTransform)canvas.transform;
            canvasRt.sizeDelta = size;
            canvasRt.localScale = Vector3.one;
            canvasRt.position = Vector3.zero;
            Canvas.ForceUpdateCanvases();
            foreach (var layout in canvasRt.GetComponentsInChildren<LayoutGroup>(true))
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)layout.transform);
            return size;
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
