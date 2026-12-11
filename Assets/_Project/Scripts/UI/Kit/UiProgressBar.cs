using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Thanh tiến độ 0..1: phần đầy là con của rãnh, co theo anchor (không dùng Image.Filled để 9-slice không méo).</summary>
    public class UiProgressBar : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [Range(0f, 1f)] [SerializeField] private float value;

        public float Value
        {
            get => value;
            set
            {
                this.value = Mathf.Clamp01(value);
                Refresh();
            }
        }

        public void Bind(RectTransform fillRect) => fill = fillRect;

        private void Awake() => Refresh();

        private void OnValidate() => Refresh();

        public void Refresh()
        {
            if (fill == null) return;
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(value, 1f);
        }
    }
}
