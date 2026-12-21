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

        public bool IsShown { get; private set; }
        public Rect Hole { get; private set; }

        public void DisableRaycasts()
        {
            foreach (var tile in new[] { top, bottom, left, right })
                if (tile != null) tile.raycastTarget = false;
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
            gameObject.SetActive(true);
            Anchor(top, 0f, y1, 1f, 1f);
            Anchor(bottom, 0f, 0f, 1f, y0);
            Anchor(left, 0f, y0, x0, y1);
            Anchor(right, x1, y0, 1f, y1);
        }

        public void Hide()
        {
            IsShown = false;
            gameObject.SetActive(false);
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
