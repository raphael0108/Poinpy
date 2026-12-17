using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    [RequireComponent(typeof(PopupAnimator))]
    public class ConfirmPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text message;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        public const float OverlayAlpha = 0.8f;

        private PopupAnimator animator;
        private Action onYes;
        private bool wired;

        public bool IsOpen => gameObject.activeSelf;

        private void Wire()
        {
            if (wired) return;
            wired = true;
            animator = GetComponent<PopupAnimator>();
            EnsureOverlay();
            yesButton.onClick.AddListener(Yes);
            noButton.onClick.AddListener(Close);
        }

        private void EnsureOverlay()
        {
            var rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var overlay = GetComponent<Image>();
            if (overlay == null) overlay = gameObject.AddComponent<Image>();
            var c = overlay.color;
            overlay.color = new Color(0f, 0f, 0f, Mathf.Max(c.a, OverlayAlpha));
            overlay.raycastTarget = true;
        }

        public void Show(string text, Action yes)
        {
            Wire();
            message.text = text;
            onYes = yes;
            animator.Open();
        }

        public void Close()
        {
            Wire();
            onYes = null;
            animator.Close();
        }

        private void Yes()
        {
            var callback = onYes;
            Close();
            callback?.Invoke();
        }
    }
}
