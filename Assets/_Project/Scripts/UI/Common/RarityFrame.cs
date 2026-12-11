using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Khung độ hiếm dùng chung (Hub, Tủ đồ, Shop, Gacha): viền màu + quầng sáng nhấp nháy theo <see cref="RarityStyle"/>.
    /// Cấu trúc do builder dựng: Glow (sau cùng, nới ra ngoài) → Frame (viền) → Inner (nền, nội dung đặt vào đây).
    /// </summary>
    public class RarityFrame : MonoBehaviour
    {
        private const float GlowPaddingPerScale = 30f; // glowScale 1.55 → quầng nới ~16px mỗi cạnh
        private const float GlowAlphaFactor = 0.55f;

        [SerializeField] private Image frame;
        [SerializeField] private Image glow;

        private RarityStyle style;

        public RarityStyle Style => style;

        public void Apply(RarityStyle value)
        {
            style = value;
            if (value == null) return;
            if (frame != null) frame.color = value.frameColor;
            if (glow != null)
            {
                glow.enabled = value.glowAlpha > 0f;
                UpdateGlow(1f);
            }
        }

        private void Update()
        {
            if (style == null || glow == null || !glow.enabled) return;
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * style.glowPulseSpeed * Mathf.PI * 2f);
            UpdateGlow(pulse);
        }

        private void UpdateGlow(float pulse)
        {
            var c = style.glowColor;
            c.a = style.glowAlpha * GlowAlphaFactor * Mathf.Lerp(0.55f, 1f, pulse);
            glow.color = c;
            var pad = Mathf.Max(0f, style.glowScale - 1f) * GlowPaddingPerScale * Mathf.Lerp(0.6f, 1f, pulse);
            var rt = glow.rectTransform;
            rt.offsetMin = new Vector2(-pad, -pad);
            rt.offsetMax = new Vector2(pad, pad);
        }
    }
}
