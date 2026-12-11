using System.Collections.Generic;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Build;
using Poinpy.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Poinpy.Tests
{
    /// <summary>Quy tắc icon trên nút chữ (UiFactory): khung icon khác màu nút; trong một popup hoặc mọi nút có icon hoặc không nút nào.</summary>
    public class UiIconRulesTests
    {
        private const string GameUi = "GameUI";

        [TestCase("UI_Button_02", UiButtonStyle.Orange)] // Play
        [TestCase("UI_Button_03", UiButtonStyle.Orange)] // Pause
        [TestCase("UI_Button_05", UiButtonStyle.Blue)]   // Home xanh
        [TestCase("UI_Button_08", UiButtonStyle.Purple)] // Video
        [TestCase("UI_Button_11", UiButtonStyle.Purple)] // Cài đặt
        public void FrameStyleOf_KnownPackIcons(string spriteName, UiButtonStyle expected)
        {
            Assert.AreEqual(expected, UiIconRules.FrameStyleOf(Sprite(spriteName)));
        }

        [Test]
        public void PlainIcons_HaveNoFrame_AndNeverClash()
        {
            Assert.IsNull(UiIconRules.FrameStyleOf(Sprite("HUD_Element_07")));
            Assert.IsNull(UiIconRules.FrameStyleOf(null));
            foreach (UiButtonStyle style in System.Enum.GetValues(typeof(UiButtonStyle)))
                Assert.IsFalse(UiIconRules.Clashes(style, null));
        }

        [Test]
        public void Resolve_DropsIconWhoseFrameMatchesButton_KeepsContrastingOne()
        {
            var play = Sprite("UI_Button_02");
            Assert.IsNull(UiIconRules.Resolve(UiButtonStyle.Orange, play), "Icon Play (khung cam) trên nút cam bị chìm → bỏ.");
            Assert.AreSame(play, UiIconRules.Resolve(UiButtonStyle.Blue, play), "Khung cam trên nút xanh dương đủ tương phản.");
            var home = Sprite("UI_Button_05");
            Assert.IsNull(UiIconRules.Resolve(UiButtonStyle.Blue, home));
            Assert.AreSame(home, UiIconRules.Resolve(UiButtonStyle.Orange, home));
        }

        [Test]
        public void InGamePopups_ButtonsAreUniform_AndIconsContrastWithButton()
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Game), OpenSceneMode.Additive);
            try
            {
                var canvas = Find(scene, GameUi);
                Assert.IsNotNull(canvas, "Game.unity chưa có GameUI – chạy Poinpy/Build/Game UI.");
                foreach (var popup in new[] { "PausePanel", "RevivePanel", "GameOverPanel", "RunCompletePanel" })
                {
                    var card = canvas.Find(popup + "/Card");
                    Assert.IsNotNull(card, popup);
                    var withIcon = 0;
                    var total = 0;
                    foreach (var button in card.GetComponentsInChildren<Button>(true))
                    {
                        total++;
                        var icon = button.transform.Find("Icon");
                        if (icon == null) continue;
                        withIcon++;
                        var element = button.GetComponent<UiSkinElement>();
                        var frame = UiIconRules.FrameStyleOf(icon.GetComponent<Image>().sprite);
                        Assert.IsFalse(element != null && UiIconRules.Clashes(element.Style, frame),
                            $"{popup}/{button.name}: khung icon trùng màu nút.");
                    }
                    Assert.Greater(total, 0, popup);
                    Assert.IsTrue(withIcon == 0 || withIcon == total, $"{popup}: {withIcon}/{total} nút có icon – phải đồng nhất.");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void GachaPullButtons_PriceSitsOnButtonFace_NoDarkPill()
        {
            var scene = EditorSceneManager.OpenScene(SceneLoader.GetScenePath(SceneId.Hub), OpenSceneMode.Additive);
            try
            {
                foreach (var name in new[] { "Pull1Button", "Pull10Button" })
                {
                    Transform button = null;
                    foreach (var root in scene.GetRootGameObjects())
                        foreach (var t in root.GetComponentsInChildren<Transform>(true))
                            if (t.name == name) button = t;
                    Assert.IsNotNull(button, name);
                    var row = button.Find("Content/PriceRow");
                    Assert.IsNotNull(row, name);
                    Assert.IsNull(row.GetComponent<Image>(), $"{name}: hàng giá không được có khung/nền riêng.");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static Sprite Sprite(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Sprite", new[] { "Assets/Art/Poinpy" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            Assert.Fail("Không tìm thấy sprite " + name);
            return null;
        }

        private static Transform Find(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            return null;
        }
    }
}
