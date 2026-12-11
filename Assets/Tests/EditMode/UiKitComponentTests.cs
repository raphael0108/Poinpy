using NUnit.Framework;
using Poinpy.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poinpy.Tests
{
    public class UiKitComponentTests
    {
        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
        }

        private static UiSkin Skin => AssetDatabase.LoadAssetAtPath<UiSkin>(UiSkin.AssetPath);

        [Test]
        public void SkinElement_Button_UsesSpriteSwapWithAllThreeStates()
        {
            root = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UiSkinElement));
            var element = root.GetComponent<UiSkinElement>();
            element.ConfigureButton(UiButtonStyle.Blue, UiButtonShape.Large);
            element.Apply(Skin);

            var expected = Skin.Buttons(UiButtonStyle.Blue, UiButtonShape.Large);
            var button = root.GetComponent<Button>();
            Assert.AreEqual(Selectable.Transition.SpriteSwap, button.transition);
            Assert.AreSame(expected.normal, root.GetComponent<Image>().sprite);
            Assert.AreSame(expected.pressed, button.spriteState.pressedSprite);
            Assert.AreSame(expected.disabled, button.spriteState.disabledSprite);
            Assert.AreEqual(Color.white, root.GetComponent<Image>().color);
        }

        [Test]
        public void SkinElement_SwapsWhenSkinSpritesChange_WithoutRebuildingTheScreen()
        {
            var skin = ScriptableObject.CreateInstance<UiSkin>();
            var a = Sprite.Create(new Texture2D(8, 8), new Rect(0, 0, 8, 8), Vector2.one * 0.5f);
            var b = Sprite.Create(new Texture2D(8, 8), new Rect(0, 0, 8, 8), Vector2.one * 0.5f);
            root = new GameObject("Frame", typeof(RectTransform), typeof(Image), typeof(UiSkinElement));
            var element = root.GetComponent<UiSkinElement>();
            element.ConfigureSlot(UiSkinSlot.Popup);

            skin.Set(UiSkinSlot.Popup, a);
            element.Apply(skin);
            Assert.AreSame(a, root.GetComponent<Image>().sprite);

            skin.Set(UiSkinSlot.Popup, b); // đổi kit chỉ ở một chỗ
            element.Apply(skin);
            Assert.AreSame(b, root.GetComponent<Image>().sprite);
            Assert.AreEqual(Image.Type.Sliced, root.GetComponent<Image>().type);

            Object.DestroyImmediate(skin);
            Object.DestroyImmediate(a.texture);
            Object.DestroyImmediate(b.texture);
        }

        [Test]
        public void SkinElement_WithNullSkin_KeepsCurrentSprite()
        {
            root = new GameObject("Frame", typeof(RectTransform), typeof(Image), typeof(UiSkinElement));
            var image = root.GetComponent<Image>();
            var before = image.sprite;
            root.GetComponent<UiSkinElement>().Apply(null);
            Assert.AreSame(before, image.sprite);
        }

        [Test]
        public void Switch_TogglesOnClick_FiresEvent_AndMovesKnob()
        {
            root = new GameObject("Switch", typeof(RectTransform), typeof(Image), typeof(UiSwitch));
            var track = (RectTransform)root.transform;
            track.sizeDelta = new Vector2(144f, 72f);
            var knobGo = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knobGo.transform.SetParent(root.transform, false);
            var knob = (RectTransform)knobGo.transform;
            knob.anchorMin = knob.anchorMax = knob.pivot = new Vector2(0f, 0.5f);
            knob.sizeDelta = Vector2.one * 60f;

            var toggle = root.GetComponent<UiSwitch>();
            toggle.Bind(root.GetComponent<Image>(), knob);
            var events = 0;
            var last = false;
            toggle.Changed += value => { events++; last = value; };

            toggle.SetIsOn(false, false);
            Assert.AreEqual(UiSwitch.KnobMargin, knob.anchoredPosition.x, 0.01f);

            toggle.SetIsOn(true);
            Assert.IsTrue(toggle.IsOn);
            Assert.AreEqual(1, events);
            Assert.IsTrue(last);
            Assert.AreEqual(144f - 60f - UiSwitch.KnobMargin, knob.anchoredPosition.x, 0.01f);

            toggle.SetIsOn(true); // không đổi → không bắn lại
            Assert.AreEqual(1, events);
        }

        [Test]
        public void ProgressBar_ValueSetsFillAnchor_AndClamps()
        {
            root = new GameObject("Bar", typeof(RectTransform), typeof(UiProgressBar));
            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(root.transform, false);
            var fill = (RectTransform)fillGo.transform;
            var bar = root.GetComponent<UiProgressBar>();
            bar.Bind(fill);

            bar.Value = 0.35f;
            Assert.AreEqual(0.35f, fill.anchorMax.x, 0.0001f);
            bar.Value = 5f;
            Assert.AreEqual(1f, fill.anchorMax.x, 0.0001f);
            bar.Value = -1f;
            Assert.AreEqual(0f, fill.anchorMax.x, 0.0001f);
            Assert.AreEqual(0f, bar.Value);
        }

        [Test]
        public void ButtonFeedback_FiresClickedEvent_OncePerClick()
        {
            root = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UiButtonFeedback));
            var button = root.GetComponent<Button>();
            var clicks = 0;
            Button sender = null;
            void Handler(Button b) { clicks++; sender = b; }
            UiButtonFeedback.Clicked += Handler;
            try
            {
                var feedback = root.GetComponent<UiButtonFeedback>();
                feedback.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Left });
                Assert.AreEqual(1, clicks);
                Assert.AreSame(button, sender);

                button.interactable = false; // nút mờ không phát tiếng
                feedback.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Left });
                feedback.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Right });
                Assert.AreEqual(1, clicks);
            }
            finally
            {
                UiButtonFeedback.Clicked -= Handler;
            }
        }
    }
}
