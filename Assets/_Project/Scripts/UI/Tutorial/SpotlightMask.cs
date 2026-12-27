using Poinpy.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class SpotlightMask : MonoBehaviour
    {
        [SerializeField] private Image top;
        [SerializeField] private Image bottom;
        [SerializeField] private Image left;
        [SerializeField] private Image right;

        private CanvasGroup group;
        private float alpha;

        public bool IsShown { get; private set; }
        public Rect Hole { get; private set; }
        public bool IsFadingOut => !IsShown && gameObject.activeSelf;
        public float Alpha => alpha;

        public void DisableRaycasts()
        {
            foreach (var tile in new[] { top, bottom, left, right })
                if (tile != null) tile.raycastTarget = false;
            if (group == null && !TryGetComponent(out group)) group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        public void Show(Rect hole)
        {
            DisableRaycasts();
            var x0 = Mathf.Clamp01(hole.xMin);
            var y0 = Mathf.Clamp01(hole.yMin);
            var x1 = Mathf.Clamp01(hole.xMax);
            var y1 = Mathf.Clamp01(hole.yMax);
            Hole = Rect.MinMaxRect(x0, y0, x1, y1);
            IsShown = true;
            if (!gameObject.activeSelf) SetAlpha(0f);
            gameObject.SetActive(true);
            if (FadeSeconds <= 0f) SetAlpha(1f);
            Anchor(top, 0f, y1, 1f, 1f);
            Anchor(bottom, 0f, 0f, 1f, y0);
            Anchor(left, 0f, y0, x0, y1);
            Anchor(right, x1, y0, 1f, y1);
        }

        public void Hide()
        {
            IsShown = false;
            if (!gameObject.activeInHierarchy || FadeSeconds <= 0f) SetAlpha(0f);
        }

        private static float FadeSeconds => FeelConfig.Current.tutorialSwitchSeconds;

        private void SetAlpha(float value)
        {
            alpha = Mathf.Clamp01(value);
            if (group != null) group.alpha = alpha;
            if (!IsShown && alpha <= 0f && gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void Update()
        {
            var seconds = FadeSeconds;
            SetAlpha(Mathf.MoveTowards(alpha, IsShown ? 1f : 0f, seconds > 0f ? Time.unscaledDeltaTime / seconds : 1f));
        }

        private static void Anchor(Image tile, float x0, float y0, float x1, float y1)
        {
            var rt = tile.rectTransform;
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            tile.gameObject.SetActive(x1 > x0 && y1 > y0);
        }
    }
}
