using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Poinpy.Tests
{
    public class HudLayoutTests
    {
        private const float CornerMaxInset = 60f;
        private const float BuffAboveBarMaxGap = 30f;
        private const float HintBesideBarMaxGap = 40f;

        [TestCase(450, 800)]
        [TestCase(720, 1280)]
        [TestCase(1080, 1920)]
        [TestCase(1080, 2340)]
        [TestCase(1080, 2400)]
        [TestCase(1080, 1600)]
        public void Hud_DoesNotOverlap_EnergyAndBuffsInBottomLeftCorner(int screenWidth, int screenHeight)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Game), OpenSceneMode.Additive);
            try
            {
                var hud = FindInScene(scene, "Hud");
                Assert.IsNotNull(hud, "Game.unity chưa có Hud – chạy Poinpy/Build/Game UI.");
                var canvasRt = Prepare(hud, screenWidth, screenHeight, out var size);

                var names = new[] { "CoinBox", "ScorePlate", "PauseButton", "StagePlate", "TimerPlate", "ComboPlate", "BuffRow", "EnergyBar", "EnergyEmptyHint" };
                var rects = Measure(hud, names);
                var bounds = canvasRt.rect;
                bounds.position += (Vector2)canvasRt.position;
                foreach (var n in names)
                {
                    Assert.GreaterOrEqual(rects[n].xMin, bounds.xMin - 0.01f, $"{n} tràn trái ({size})");
                    Assert.LessOrEqual(rects[n].xMax, bounds.xMax + 0.01f, $"{n} tràn phải ({size})");
                    Assert.GreaterOrEqual(rects[n].yMin, bounds.yMin - 0.01f, $"{n} tràn dưới ({size})");
                    Assert.LessOrEqual(rects[n].yMax, bounds.yMax + 0.01f, $"{n} tràn trên ({size})");
                }

                for (var i = 0; i < names.Length; i++)
                    for (var j = i + 1; j < names.Length; j++)
                        Assert.IsFalse(rects[names[i]].Overlaps(rects[names[j]]),
                            $"{names[i]} chồng {names[j]} ở canvas {size}: {rects[names[i]]} vs {rects[names[j]]}");

                var heightBar = FindChild(hud, "HeightBar");
                Assert.IsNotNull(heightBar);
                var heightRect = WorldRect((RectTransform)heightBar);
                foreach (var n in new[] { "BuffRow", "EnergyBar", "EnergyEmptyHint" })
                    Assert.IsFalse(rects[n].Overlaps(heightRect), $"{n} chồng HeightBar ở canvas {size}: {rects[n]} vs {heightRect}");

                AssertBottomLeftCorner(rects, bounds, size);

                Assert.AreEqual(bounds.center.x, rects["TimerPlate"].center.x, 0.5f, "Đồng hồ phải ở giữa.");
                Assert.AreEqual(266f, bounds.yMax - rects["TimerPlate"].yMax, 0.5f, "Đồng hồ phải giữ vị trí cũ.");

                var strip = Poinpy.UI.TutorialPanelPlacement.StripRect();
                foreach (var n in new[] { "BuffRow", "EnergyBar", "EnergyEmptyHint" })
                {
                    var top = (rects[n].yMax - bounds.yMin) / bounds.height;
                    Assert.Less(top, strip.yMin, $"{n} chạm dải chữ Tutorial ở canvas {size}.");
                    foreach (var other in new[] { "PausePanel/Card", "StageGoalBanner" })
                    {
                        var t = FindPath(hud.root, other);
                        Assert.IsNotNull(t, $"Thiếu {other}.");
                        Assert.IsFalse(rects[n].Overlaps(WorldRect((RectTransform)t)), $"{n} chồng {other} ở canvas {size}.");
                    }
                }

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

        [TestCase(450, 800)]
        [TestCase(720, 1280)]
        [TestCase(1080, 1920)]
        [TestCase(1080, 2340)]
        [TestCase(1080, 2400)]
        [TestCase(1080, 1600)]
        public void EnemyFirstLine_NearTop_DoesNotOverlapStripEnergyBuffsOrHud(int screenWidth, int screenHeight)
        {
            foreach (var id in new[] { SceneId.Game, SceneId.Tutorial })
            {
                var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(id), OpenSceneMode.Additive);
                try
                {
                    var hud = FindInScene(scene, "Hud");
                    Assert.IsNotNull(hud, $"{id}: chưa có Hud.");
                    var canvasRt = Prepare(hud, screenWidth, screenHeight, out var size);
                    var bounds = canvasRt.rect;
                    bounds.position += (Vector2)canvasRt.position;

                    var lineT = FindChild(hud, "EnemyFirstLine");
                    Assert.IsNotNull(lineT, $"{id}: thiếu EnemyFirstLine – chạy Poinpy/Build/Game UI.");
                    var line = WorldRect((RectTransform)lineT);
                    Assert.GreaterOrEqual(line.xMin, bounds.xMin, $"{id}: dòng tràn trái ({size}).");
                    Assert.LessOrEqual(line.xMax, bounds.xMax, $"{id}: dòng tràn phải ({size}).");

                    var strip = Poinpy.UI.TutorialPanelPlacement.StripRect();
                    var top = (line.yMax - bounds.yMin) / bounds.height;
                    var bottom = (line.yMin - bounds.yMin) / bounds.height;
                    Assert.LessOrEqual(top, strip.yMin, $"{id}: dòng chạm dải chữ Tutorial ({size}).");
                    Assert.Greater(bottom, 0.55f, $"{id}: dòng phải ở gần trên đầu màn ({size}).");

                    var names = new[] { "CoinBox", "ScorePlate", "PauseButton", "StagePlate", "TimerPlate", "ComboPlate", "BuffRow", "EnergyBar", "EnergyEmptyHint", "HeightBar" };
                    var rects = Measure(hud, names);
                    foreach (var n in names)
                        Assert.IsFalse(line.Overlaps(rects[n]), $"{id}: dòng chồng {n} ở canvas {size}: {line} vs {rects[n]}");
                    var banner = FindPath(hud.root, "StageGoalBanner");
                    if (banner != null)
                        Assert.IsFalse(line.Overlaps(WorldRect((RectTransform)banner)), $"{id}: dòng chồng StageGoalBanner ở canvas {size}.");

                    foreach (var g in lineT.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                        Assert.IsFalse(g.raycastTarget, $"{id}: EnemyFirstLine/{g.name} chặn chạm.");
                    foreach (var g in FindChild(hud, "EnemyArrows").GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                        Assert.IsFalse(g.raycastTarget, $"{id}: EnemyArrows/{g.name} chặn chạm.");
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [Test]
        public void EnemyAlerts_Wired_GameAnnounces_TutorialOnlyExclamation()
        {
            foreach (var id in new[] { SceneId.Game, SceneId.Tutorial })
            {
                var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(id), OpenSceneMode.Additive);
                try
                {
                    var hud = FindInScene(scene, "Hud");
                    var director = hud.GetComponent<Poinpy.Gameplay.EnemyAlertDirector>();
                    Assert.IsNotNull(director, $"{id}: Hud thiếu EnemyAlertDirector.");
                    var so = new SerializedObject(director);
                    Assert.IsNotNull(so.FindProperty("arrows").objectReferenceValue, $"{id}: chưa gán mũi tên.");
                    Assert.IsNotNull(so.FindProperty("firstLine").objectReferenceValue, $"{id}: chưa gán dòng lần đầu.");
                    var frames = so.FindProperty("alertFrames");
                    Assert.Greater(frames.arraySize, 0, $"{id}: thiếu hình dấu \"!\".");
                    Assert.IsNotNull(frames.GetArrayElementAtIndex(0).objectReferenceValue);
                    Assert.AreEqual(id == SceneId.Game, director.AnnounceFirstKinds, $"{id}: chỉ Game hiện dòng lần đầu gặp.");
                    var template = new SerializedObject(FindChild(hud, "EnemyArrows").GetComponent<Poinpy.UI.EnemyEdgeArrows>())
                        .FindProperty("template").objectReferenceValue as RectTransform;
                    Assert.IsNotNull(template, $"{id}: chưa gán mẫu mũi tên.");
                    Assert.IsFalse(template.gameObject.activeSelf, "Mẫu mũi tên phải tắt sẵn.");
                    Assert.IsNotNull(template.Find("Pointer"), "Mẫu mũi tên thiếu Pointer.");
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [TestCase(450, 800)]
        [TestCase(720, 1280)]
        [TestCase(1080, 1920)]
        public void EnergyAndBuffs_StayInsideSafeArea(int screenWidth, int screenHeight)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Game), OpenSceneMode.Additive);
            try
            {
                var hud = FindInScene(scene, "Hud");
                Assert.IsNotNull(hud, "Game.unity chưa có Hud – chạy Poinpy/Build/Game UI.");
                var safe = (RectTransform)FindChild(hud, "SafeArea");
                Assert.IsNotNull(safe.GetComponent<Poinpy.UI.SafeAreaFitter>(), "SafeArea phải có SafeAreaFitter.");
                safe.anchorMin = new Vector2(0.04f, 0.05f);
                safe.anchorMax = new Vector2(0.96f, 0.94f);
                safe.offsetMin = safe.offsetMax = Vector2.zero;
                Prepare(hud, screenWidth, screenHeight, out var size);

                var rects = Measure(hud, new[] { "BuffRow", "EnergyBar", "EnergyEmptyHint" });
                AssertBottomLeftCorner(rects, WorldRect(safe), size);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void EnergyAndBuffs_NeverBlockTouches_AndFadeWithCat()
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Game), OpenSceneMode.Additive);
            try
            {
                var hud = FindInScene(scene, "Hud");
                Assert.IsNotNull(hud, "Game.unity chưa có Hud – chạy Poinpy/Build/Game UI.");
                foreach (var n in new[] { "BuffRow", "EnergyBar", "EnergyEmptyHint" })
                    foreach (var g in FindChild(hud, n).GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                        Assert.IsFalse(g.raycastTarget, $"{n}/{g.name} chặn chạm.");

                var fade = FindChild(hud, "SafeArea").GetComponent<Poinpy.UI.HudCornerFade>();
                Assert.IsNotNull(fade, "SafeArea thiếu HudCornerFade – chạy Poinpy/Build/Game UI.");
                var so = new SerializedObject(fade);
                Assert.IsNotNull(so.FindProperty("energyBar").objectReferenceValue, "HudCornerFade chưa gán thanh năng lượng.");
                var areas = so.FindProperty("areas");
                var areaNames = new HashSet<string>();
                for (var i = 0; i < areas.arraySize; i++) areaNames.Add(areas.GetArrayElementAtIndex(i).objectReferenceValue.name);
                CollectionAssert.IsSupersetOf(areaNames, new[] { "BuffRow", "EnergyBar" }, "Mờ theo cả thanh lẫn hàng buff.");
                var groups = so.FindProperty("groups");
                var groupNames = new HashSet<string>();
                for (var i = 0; i < groups.arraySize; i++)
                {
                    var g = (CanvasGroup)groups.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.IsFalse(g.blocksRaycasts, $"{g.name}: CanvasGroup chặn chạm.");
                    groupNames.Add(g.name);
                }
                CollectionAssert.Contains(groupNames, "BuffRow");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void AssertBottomLeftCorner(Dictionary<string, Rect> rects, Rect safe, Vector2 size)
        {
            var bar = rects["EnergyBar"];
            var buffs = rects["BuffRow"];
            var hint = rects["EnergyEmptyHint"];

            Assert.Greater(bar.xMin, safe.xMin, $"Thanh năng lượng phải cách mép trái vùng an toàn ({size}).");
            Assert.LessOrEqual(bar.xMin - safe.xMin, CornerMaxInset, $"Thanh năng lượng phải sát mép trái ({size}).");
            Assert.Greater(bar.yMin, safe.yMin, $"Thanh năng lượng phải cách mép dưới vùng an toàn ({size}).");
            Assert.LessOrEqual(bar.yMin - safe.yMin, CornerMaxInset, $"Thanh năng lượng phải sát mép dưới ({size}).");
            Assert.Less(bar.xMax, safe.center.x, $"Thanh năng lượng phải ở nửa trái ({size}).");

            Assert.GreaterOrEqual(buffs.yMin, bar.yMax, $"Hàng buff phải nằm trên thanh năng lượng ({size}).");
            Assert.LessOrEqual(buffs.yMin - bar.yMax, BuffAboveBarMaxGap, $"Hàng buff phải ngay trên thanh ({size}).");
            Assert.AreEqual(bar.xMin, buffs.xMin, 0.5f, $"Hàng buff thẳng mép trái với thanh ({size}).");
            Assert.Less(buffs.yMax, safe.yMin + safe.height * 0.25f, $"Hàng buff phải ở góc dưới ({size}).");
            Assert.Less(buffs.xMax, safe.center.x, $"Hàng buff phải ở nửa trái ({size}).");

            Assert.GreaterOrEqual(hint.xMin, bar.xMax, $"Dòng nhắc bên phải thanh ({size}).");
            Assert.LessOrEqual(hint.xMin - bar.xMax, HintBesideBarMaxGap, $"Dòng nhắc phải sát thanh ({size}).");
            Assert.Greater(hint.yMax, bar.yMin, $"Dòng nhắc cùng dải với thanh ({size}).");
            Assert.Less(hint.yMin, bar.yMax, $"Dòng nhắc cùng dải với thanh ({size}).");
            Assert.LessOrEqual(hint.xMax, safe.xMax, $"Dòng nhắc tràn phải vùng an toàn ({size}).");
            Assert.Less(hint.yMax, safe.yMin + safe.height * 0.25f, $"Dòng nhắc không được lên giữa màn ({size}).");
        }

        [TestCase(450, 800)]
        [TestCase(720, 1280)]
        [TestCase(1080, 1920)]
        [TestCase(1080, 2340)]
        [TestCase(1080, 1600)]
        public void EnemyFirstLine_LowSlot_StaysOffHud_AndAbovePlayer(int screenWidth, int screenHeight)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Game), OpenSceneMode.Additive);
            try
            {
                var hud = FindInScene(scene, "Hud");
                Assert.IsNotNull(hud);
                var canvasRt = Prepare(hud, screenWidth, screenHeight, out var size);
                var bounds = canvasRt.rect;
                bounds.position += (Vector2)canvasRt.position;
                var lineRt = (RectTransform)FindChild(hud, "EnemyFirstLine");
                var home = lineRt.anchorMin.y;
                var low = home - Poinpy.UI.EnemyFirstLineView.LowSlotDrop;
                lineRt.anchorMin = new Vector2(lineRt.anchorMin.x, low);
                lineRt.anchorMax = new Vector2(lineRt.anchorMax.x, low);
                Canvas.ForceUpdateCanvases();
                var line = WorldRect(lineRt);
                var bottom = (line.yMin - bounds.yMin) / bounds.height;
                var top = (line.yMax - bounds.yMin) / bounds.height;
                Assert.Less(top, home - 0.01f, $"ô dưới phải thấp hơn hẳn ô mặc định ({size})");
                Assert.Greater(bottom, 1f - 0.62f + 0.08f, $"ô dưới không được xuống tới mèo (camera giữ mèo ở 38% màn) ({size})");
                var names = new[] { "CoinBox", "ScorePlate", "PauseButton", "StagePlate", "TimerPlate", "ComboPlate", "BuffRow", "EnergyBar", "EnergyEmptyHint", "HeightBar" };
                var rects = Measure(hud, names);
                foreach (var n in names)
                    Assert.IsFalse(line.Overlaps(rects[n]), $"ô dưới chồng {n} ở canvas {size}");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static RectTransform Prepare(Transform hud, int screenWidth, int screenHeight, out Vector2 size)
        {
            var canvas = hud.GetComponentInParent<Canvas>();
            var scale = Mathf.Sqrt(screenWidth / 1080f * (screenHeight / 1920f));
            size = new Vector2(screenWidth / scale, screenHeight / scale);
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRt = (RectTransform)canvas.transform;
            canvasRt.sizeDelta = size;
            canvasRt.localScale = Vector3.one;
            canvasRt.position = Vector3.zero;
            Canvas.ForceUpdateCanvases();
            foreach (var layout in canvasRt.GetComponentsInChildren<UnityEngine.UI.LayoutGroup>(true))
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)layout.transform);
            return canvasRt;
        }

        private static Dictionary<string, Rect> Measure(Transform hud, string[] names)
        {
            var rects = new Dictionary<string, Rect>();
            foreach (var n in names)
            {
                var t = FindChild(hud, n);
                Assert.IsNotNull(t, $"Thiếu {n} trong Hud.");
                rects[n] = WorldRect((RectTransform)t);
            }
            return rects;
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

        private static Transform FindPath(Transform root, string path)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var found = t.Find(path);
                if (found != null) return found;
            }
            return null;
        }
    }
}
