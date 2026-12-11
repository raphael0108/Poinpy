using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Gắn vào Image (và Button) để lấy sprite từ <see cref="UiSkin"/>: mọi màn dùng kit qua đây nên thay kit không cần dựng lại scene.
    /// Skin thiếu thì giữ sprite đang có.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public class UiSkinElement : MonoBehaviour
    {
        [SerializeField] private bool isButton;
        [SerializeField] private UiSkinSlot slot;
        [SerializeField] private UiButtonStyle style;
        [SerializeField] private UiButtonShape shape;

        public bool IsButton => isButton;
        public UiSkinSlot Slot => slot;
        public UiButtonStyle Style => style;
        public UiButtonShape Shape => shape;

        public void ConfigureSlot(UiSkinSlot value)
        {
            isButton = false;
            slot = value;
        }

        public void ConfigureButton(UiButtonStyle styleValue, UiButtonShape shapeValue)
        {
            isButton = true;
            style = styleValue;
            shape = shapeValue;
        }

        private void Awake() => Apply(UiSkin.Current);

        public void Apply(UiSkin skin)
        {
            if (skin == null) return;
            var image = GetComponent<Image>();
            if (isButton) ApplyButton(skin, image);
            else ApplySlot(skin, image);
        }

        private void ApplySlot(UiSkin skin, Image image)
        {
            var sprite = skin.Get(slot);
            if (sprite == null) return;
            image.sprite = sprite;
            var isIcon = slot == UiSkinSlot.IconTick || slot == UiSkinSlot.IconCross || slot == UiSkinSlot.Ring || slot == UiSkinSlot.SliderKnob
                         || slot == UiSkinSlot.SwitchKnob;
            image.type = isIcon ? Image.Type.Simple : Image.Type.Sliced;
            image.preserveAspect = isIcon;
        }

        private void ApplyButton(UiSkin skin, Image image)
        {
            var sprites = skin.Buttons(style, shape);
            if (!sprites.IsComplete) return;
            image.sprite = sprites.normal;
            image.type = Image.Type.Sliced;
            image.color = Color.white;

            var button = GetComponent<Button>();
            if (button == null) return;
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = sprites.normal,
                selectedSprite = sprites.normal,
                pressedSprite = sprites.pressed,
                disabledSprite = sprites.disabled,
            };
        }
    }
}
