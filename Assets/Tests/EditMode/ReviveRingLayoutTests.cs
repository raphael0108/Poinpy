using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using Poinpy.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Poinpy.Tests
{
    /// <summary>
    /// Vòng đếm ngược Hồi sinh từng hiện thành ô vuông vàng vì sprite vòng là sprite sinh lúc chạy (không lưu được vào scene).
    /// Validator: mọi Image Filled trong các scene dựng bằng code phải có sprite là asset. Popup Hồi sinh: số nằm giữa vòng và vẽ trên vòng;
    /// hết lượt quảng cáo → ẩn vòng và thẻ co vừa nội dung.
    /// </summary>
    public class ReviveRingLayoutTests
    {
        [TestCase(SceneId.Boot)]
        [TestCase(SceneId.Hub)]
        [TestCase(SceneId.Game)]
        [TestCase(SceneId.Tutorial)]
        public void FilledImages_HaveAssetSprite(SceneId id)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(id), OpenSceneMode.Additive);
            try
            {
                foreach (var root in scene.GetRootGameObjects())
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                {
                    if (image.type != Image.Type.Filled) continue;
                    Assert.IsNotNull(image.sprite, $"{id}: Image Filled '{Path(image.transform)}' chưa có sprite (Unity sẽ vẽ ô vuông đặc).");
                    Assert.IsNotEmpty(UnityEditor.AssetDatabase.GetAssetPath(image.sprite),
                        $"{id}: Image Filled '{Path(image.transform)}' dùng sprite không phải asset (mất khi lưu scene).");
                }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RevivePanel_CardFitsContent(bool adAvailable)
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Game), OpenSceneMode.Additive);
            try
            {
                var panel = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<RevivePanel>(true)).FirstOrDefault();
                Assert.IsNotNull(panel, "Game.unity chưa có RevivePanel – chạy Poinpy/Build/Game Scene.");
                panel.Show(DeathCause.Fall, adAvailable, 0.6f);

                var card = (RectTransform)panel.transform.Find("Card");
                var rootRing = card.Find("CountdownRoot");
                Assert.IsNotNull(rootRing, "Thiếu CountdownRoot.");
                Assert.AreEqual(adAvailable, rootRing.gameObject.activeSelf, "Vòng/số đếm chỉ hiện khi còn lượt quảng cáo.");

                var group = card.GetComponent<VerticalLayoutGroup>();
                var visible = new List<RectTransform>();
                foreach (RectTransform child in card)
                    if (child.gameObject.activeSelf) visible.Add(child);

                var expected = group.padding.top + group.padding.bottom + visible.Sum(c => c.sizeDelta.y) + group.spacing * (visible.Count - 1);
                Assert.AreEqual(expected, card.rect.height, 0.5f, "Thẻ phải vừa nội dung (không chừa trống dưới đáy).");

                // Khối cuối cách đáy thẻ đúng lề dưới (không khoảng trống thừa).
                var corners = new Vector3[4];
                visible.Last().GetWorldCorners(corners);
                var lastBottom = card.InverseTransformPoint(corners[0]).y;
                Assert.AreEqual(group.padding.bottom, lastBottom - card.rect.yMin, 1f, "Khoảng trống đáy thẻ.");

                if (adAvailable)
                {
                    var ring = rootRing.Find("Ring").GetComponent<Image>();
                    var text = rootRing.Find("Countdown");
                    Assert.AreEqual(Image.Type.Filled, ring.type);
                    Assert.AreEqual(Image.FillMethod.Radial360, ring.fillMethod);
                    Assert.IsNotNull(ring.sprite);
                    Assert.Greater(text.GetSiblingIndex(), ring.transform.GetSiblingIndex(), "Số phải vẽ sau (trên) vòng.");
                    var tr = (RectTransform)text;
                    Assert.AreEqual(0.5f, tr.anchorMin.x);
                    Assert.AreEqual(Vector2.zero, tr.anchoredPosition, "Số phải nằm giữa vòng.");
                    Assert.Greater(text.GetComponent<TMPro.TMP_Text>().fontSize, 100f, "Số đếm phải to dễ đọc.");
                }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void CardHeight_SumsVisibleBlocks()
        {
            Assert.AreEqual(50f + 60f + 100f + 30f + 150f, ReviveRules.CardHeight(50f, 60f, 30f, new[] { 100f, 150f }), 0.001f);
            Assert.AreEqual(110f, ReviveRules.CardHeight(50f, 60f, 30f, new float[0]), 0.001f);
        }

        private static string Path(Transform t)
        {
            var s = t.name;
            for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
            return s;
        }
    }
}
