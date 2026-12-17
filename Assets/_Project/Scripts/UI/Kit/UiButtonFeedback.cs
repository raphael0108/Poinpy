using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Poinpy.UI
{
    [RequireComponent(typeof(Button))]
    public class UiButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        public const float PressedScale = 0.95f;
        public const float PressOffset = 4f;
        public const float Seconds = 0.06f;

        public static event Action<Button> Clicked;

        private Button button;
        private RectTransform rect;
        private bool pressed;
        private float amount;
        private float appliedOffset;

        private void Awake()
        {
            button = GetComponent<Button>();
            rect = (RectTransform)transform;
        }

        private void OnDisable() => ResetPress();

        public void OnPointerDown(PointerEventData eventData) => pressed = button != null && button.IsInteractable();

        public void OnPointerUp(PointerEventData eventData) => pressed = false;

        public void OnPointerExit(PointerEventData eventData) => pressed = false;

        public void OnPointerClick(PointerEventData eventData)
        {
            var target = button != null ? button : GetComponent<Button>();
            if (eventData.button != PointerEventData.InputButton.Left || !target.IsInteractable()) return;
            Clicked?.Invoke(target);
        }

        private void Update()
        {
            var target = pressed ? 1f : 0f;
            if (Mathf.Approximately(amount, target)) return;
            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime / Seconds);
            Apply();
        }

        private void Apply()
        {
            rect.localScale = Vector3.one * Mathf.Lerp(1f, PressedScale, amount);
            ShiftChildren(-PressOffset * amount);
        }

        private void ShiftChildren(float offset)
        {
            var delta = offset - appliedOffset;
            if (Mathf.Approximately(delta, 0f)) return;
            appliedOffset = offset;
            foreach (RectTransform child in transform)
                child.anchoredPosition += new Vector2(0f, delta);
        }

        private void ResetPress()
        {
            pressed = false;
            amount = 0f;
            if (rect == null) return;
            rect.localScale = Vector3.one;
            ShiftChildren(0f);
        }
    }
}
