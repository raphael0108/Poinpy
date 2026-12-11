using System;
using System.Collections.Generic;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>
    /// Bộ UI kit: mọi khung/nút/thanh dùng trong game lấy sprite từ đây (qua <see cref="UiSkinElement"/> và <c>UiFactory</c>).
    /// Muốn đổi diện mạo chỉ cần thay sprite trong asset này (hoặc chạy lại <c>Poinpy/Art/Build UI Skin</c>).
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/UI Skin", fileName = "UiSkin")]
    public class UiSkin : ScriptableObject
    {
        public const string ResourceName = "UiSkin";
        public const string AssetPath = "Assets/_Project/Data/Resources/UiSkin.asset";

        public static readonly int StyleCount = Enum.GetValues(typeof(UiButtonStyle)).Length;
        private static readonly int SlotCount = Enum.GetValues(typeof(UiSkinSlot)).Length;

        [SerializeField] private Sprite[] slots = new Sprite[SlotCount];
        [SerializeField] private UiButtonSprites[] largeButtons = new UiButtonSprites[StyleCount];
        [SerializeField] private UiButtonSprites[] iconButtons = new UiButtonSprites[StyleCount];

        private static UiSkin current;

        /// <summary>Skin dùng lúc chạy (Resources/UiSkin). Null nếu chưa dựng bằng menu.</summary>
        public static UiSkin Current
        {
            get
            {
                if (current == null) current = Resources.Load<UiSkin>(ResourceName);
                return current;
            }
        }

        public Sprite Get(UiSkinSlot slot) => EnsureSlots()[(int)slot];

        public UiButtonSprites Buttons(UiButtonStyle style, UiButtonShape shape) =>
            ButtonArray(shape)[(int)style];

        public void Set(UiSkinSlot slot, Sprite sprite) => EnsureSlots()[(int)slot] = sprite;

        public void SetButtons(UiButtonStyle style, UiButtonShape shape, UiButtonSprites sprites) =>
            ButtonArray(shape)[(int)style] = sprites;

        /// <summary>Tên các mảnh còn thiếu (rỗng = đủ bộ). Dùng cho test và log của builder.</summary>
        public List<string> MissingEntries()
        {
            var missing = new List<string>();
            foreach (UiSkinSlot slot in Enum.GetValues(typeof(UiSkinSlot)))
                if (Get(slot) == null) missing.Add(slot.ToString());
            foreach (UiButtonShape shape in Enum.GetValues(typeof(UiButtonShape)))
            foreach (UiButtonStyle style in Enum.GetValues(typeof(UiButtonStyle)))
                if (!Buttons(style, shape).IsComplete) missing.Add($"{shape}/{style}");
            return missing;
        }

        private UiButtonSprites[] ButtonArray(UiButtonShape shape)
        {
            var array = shape == UiButtonShape.Large ? largeButtons : iconButtons;
            if (array == null || array.Length != StyleCount)
            {
                array = new UiButtonSprites[StyleCount];
                if (shape == UiButtonShape.Large) largeButtons = array;
                else iconButtons = array;
            }
            return array;
        }

        private Sprite[] EnsureSlots()
        {
            if (slots == null || slots.Length != SlotCount)
            {
                var old = slots;
                slots = new Sprite[SlotCount];
                if (old != null) Array.Copy(old, slots, Mathf.Min(old.Length, SlotCount));
            }
            return slots;
        }
    }
}
