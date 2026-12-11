using Poinpy.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Lớp hiệu ứng toàn màn hình trong trận: chớp màu ngắn (chết = trắng) và vignette đỏ viền màn. Tự dựng Canvas Overlay lúc chạy
    /// (dưới màn chuyển cảnh, trên HUD), không chặn chạm (không raycast). Chạy theo thời gian thật nên vẫn mờ dần trong hit-stop/Tạm dừng.
    /// <see cref="FeelDirector"/> tạo và gọi. Màu + thời lượng ở <see cref="FeelConfig"/>.
    /// </summary>
    public class ScreenFxLayer : MonoBehaviour
    {
        private const int SortingOrder = 900;
        private const int VignetteSize = 128;

        private static Sprite vignetteSprite;

        private Image flash;
        private Image vignette;
        private Color flashColor;
        private Color vignetteColor;
        private float flashLeft;
        private float flashTotal = 1f;
        private float vignetteLeft;
        private float vignetteTotal = 1f;

        /// <summary>Độ đậm hiện tại 0..1 (test).</summary>
        public float FlashAlpha => flash != null ? flash.color.a : 0f;
        public float VignetteAlpha => vignette != null ? vignette.color.a : 0f;

        /// <summary>Số lần chớp / vignette đã phát (test).</summary>
        public int FlashCount { get; private set; }
        public int VignetteCount { get; private set; }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            flash = BuildImage("Flash", null);
            vignette = BuildImage("Vignette", Vignette());
            Hide();
        }

        private Image BuildImage(string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        public void Flash(Color color, float seconds)
        {
            flashColor = color;
            flashTotal = flashLeft = Mathf.Max(0.01f, seconds);
            FlashCount++;
            flash.enabled = true;
            flash.color = color;
        }

        public void RedVignette(Color color, float seconds)
        {
            vignetteColor = color;
            vignetteTotal = vignetteLeft = Mathf.Max(0.01f, seconds);
            VignetteCount++;
            vignette.enabled = true;
            vignette.color = color;
        }

        public void Hide()
        {
            flashLeft = vignetteLeft = 0f;
            if (flash != null) flash.enabled = false;
            if (vignette != null) vignette.enabled = false;
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            Fade(flash, ref flashLeft, flashTotal, flashColor, dt, 2f);
            Fade(vignette, ref vignetteLeft, vignetteTotal, vignetteColor, dt, 1.2f);
        }

        private static void Fade(Image image, ref float left, float total, Color color, float dt, float exponent)
        {
            if (left <= 0f) return;
            left -= dt;
            if (left <= 0f)
            {
                color.a = 0f; // tắt hẳn: không để lại alpha của frame cuối (FlashAlpha/VignetteAlpha đọc được 0)
                image.color = color;
                image.enabled = false;
                return;
            }
            color.a *= Mathf.Pow(left / total, exponent); // chớp tắt nhanh (mũ lớn), vignette lùi chậm hơn
            image.color = color;
        }

        /// <summary>Sprite vignette vẽ bằng code: giữa trong suốt, viền đậm dần (trắng, nhuộm màu lúc phát).</summary>
        private static Sprite Vignette()
        {
            if (vignetteSprite != null) return vignetteSprite;
            var tex = new Texture2D(VignetteSize, VignetteSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
                name = "Vignette",
            };
            var pixels = new Color32[VignetteSize * VignetteSize];
            for (var y = 0; y < VignetteSize; y++)
            for (var x = 0; x < VignetteSize; x++)
            {
                var dx = (x + 0.5f) / VignetteSize * 2f - 1f;
                var dy = (y + 0.5f) / VignetteSize * 2f - 1f;
                var d = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f; // 0 giữa → 1 góc
                var a = Mathf.SmoothStep(0.35f, 1f, d);
                pixels[y * VignetteSize + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            vignetteSprite = Sprite.Create(tex, new Rect(0, 0, VignetteSize, VignetteSize), new Vector2(0.5f, 0.5f), 100f);
            vignetteSprite.hideFlags = HideFlags.HideAndDontSave;
            return vignetteSprite;
        }
    }
}
