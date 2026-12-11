using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Poinpy.Tests
{
    /// <summary>
    /// HUD trong Game.unity không được chồng nhau ở các tỉ lệ dọc: mô phỏng canvas ScaleWithScreenSize (1080x1920, match 0.5)
    /// bằng canvas WorldSpace có đúng kích thước canvas hiệu dụng rồi so các khung.
    /// </summary>
    public class HudLayoutTests
    {
        // Màn → canvas hiệu dụng: scale = sqrt((w/1080)*(h/1920)); canvas = màn / scale.
        [TestCase(1080, 1920)]
        [TestCase(1080, 2340)]
        [TestCase(1080, 2400)]
        [TestCase(1080, 1600)]
        public void TopHud_DoesNotOverlap(int screenWidth, int screenHeight)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Game), OpenSceneMode.Additive);
            try
            {
                var hud = FindInScene(scene, "Hud");
                Assert.IsNotNull(hud, "Game.unity chưa có Hud – chạy Poinpy/Build/Game UI.");
                var canvas = hud.GetComponentInParent<Canvas>();
                var scale = Mathf.Sqrt(screenWidth / 1080f * (screenHeight / 1920f));
                var size = new Vector2(screenWidth / scale, screenHeight / scale);

                canvas.renderMode = RenderMode.WorldSpace;
                var canvasRt = (RectTransform)canvas.transform;
                canvasRt.sizeDelta = size;
                canvasRt.localScale = Vector3.one;
                canvasRt.position = Vector3.zero;
                Canvas.ForceUpdateCanvases();
                foreach (var layout in hud.GetComponentsInChildren<UnityEngine.UI.LayoutGroup>(true))
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)layout.transform);

                var names = new[] { "CoinBox", "ScorePlate", "PauseButton", "StagePlate", "TimerPlate", "ComboPlate" };
                var rects = new Dictionary<string, Rect>();
                foreach (var n in names)
                {
                    var t = FindChild(hud.transform, n);
                    Assert.IsNotNull(t, $"Thiếu {n} trong Hud.");
                    rects[n] = WorldRect((RectTransform)t);
                }

                var bounds = canvasRt.rect;
                bounds.position += (Vector2)canvasRt.position;
                foreach (var n in names)
                {
                    Assert.GreaterOrEqual(rects[n].xMin, bounds.xMin - 0.01f, $"{n} tràn trái ({size})");
                    Assert.LessOrEqual(rects[n].xMax, bounds.xMax + 0.01f, $"{n} tràn phải ({size})");
                }

                for (var i = 0; i < names.Length; i++)
                    for (var j = i + 1; j < names.Length; j++)
                        Assert.IsFalse(rects[names[i]].Overlaps(rects[names[j]]),
                            $"{names[i]} chồng {names[j]} ở canvas {size}: {rects[names[i]]} vs {rects[names[j]]}");

                // Hàng trên: cùng chiều cao, khe giữa các khung bằng nhau.
                Assert.AreEqual(rects["CoinBox"].height, rects["ScorePlate"].height, 0.5f);
                Assert.AreEqual(rects["CoinBox"].height, rects["PauseButton"].height, 0.5f);
                var gapLeft = rects["ScorePlate"].xMin - rects["CoinBox"].xMax;
                var gapRight = rects["PauseButton"].xMin - rects["ScorePlate"].xMax;
                Assert.AreEqual(gapLeft, gapRight, 0.5f, "Khe trái/phải của hàng trên phải bằng nhau.");
                Assert.Greater(gapLeft, 20f, "Khe quá hẹp.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static Rect WorldRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y);
        }

        private static Transform FindInScene(Scene scene, string name)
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
