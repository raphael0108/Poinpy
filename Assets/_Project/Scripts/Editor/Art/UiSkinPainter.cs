using Poinpy.UI;
using UnityEngine;

namespace Poinpy.Editor.Art
{
    public enum UiButtonState
    {
        Normal,
        Pressed,
        Disabled,
    }

    /// <summary>
    /// Vẽ từng mảnh UI kit bằng code: tông tím đậm + cam, viền kem, bóng đáy, nét mượt. Thuần pixel nên test được.
    /// Một pixel sprite = một đơn vị canvas (PPU 100) nên viền 9-slice và độ lún nút đo đúng bằng px màn hình tham chiếu.
    /// </summary>
    public static class UiSkinPainter
    {
        public const int PressDepth = 4;     // nút lún: mặt hạ 4px (khớp UiButtonFeedback.PressOffset)
        public const int LedgeNormal = 10;   // dải cạnh dày phía dưới
        public const int LedgePressed = 6;
        public const float PressedDarken = 0.75f; // 0.88 cũ quá giống Normal; tối thêm ~15% (0.88 × 0.85)

        public static readonly Color Outline = new Color(0.10f, 0.05f, 0.22f, 1f);
        public static readonly Color Cream = new Color(1f, 0.906f, 0.659f, 1f); // #FFE7A8
        public static readonly Color PopupTop = new Color(0.28f, 0.19f, 0.52f, 1f);
        public static readonly Color PopupBottom = new Color(0.17f, 0.10f, 0.34f, 1f);

        public static Color BaseColor(UiButtonStyle style)
        {
            switch (style)
            {
                case UiButtonStyle.Orange: return new Color(1f, 0.60f, 0.12f);
                case UiButtonStyle.Blue: return new Color(0.22f, 0.58f, 0.98f);
                case UiButtonStyle.Green: return new Color(0.25f, 0.72f, 0.38f);
                case UiButtonStyle.Purple: return new Color(0.55f, 0.34f, 0.95f);
                default: return new Color(0.55f, 0.56f, 0.66f);
            }
        }

        /// <summary>Kiểu nút gần nhất với một màu (builder cũ truyền màu; kit chỉ có 5 kiểu).</summary>
        public static UiButtonStyle NearestStyle(Color color)
        {
            var best = UiButtonStyle.Orange;
            var bestDistance = float.MaxValue;
            foreach (UiButtonStyle style in System.Enum.GetValues(typeof(UiButtonStyle)))
            {
                var c = BaseColor(style);
                var d = (c.r - color.r) * (c.r - color.r) + (c.g - color.g) * (c.g - color.g) + (c.b - color.b) * (c.b - color.b);
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = style;
            }
            return best;
        }

        // ---------- Nút ----------

        public static UiPaintCanvas Button(UiButtonShape shape, UiButtonStyle style, UiButtonState state)
        {
            var large = shape == UiButtonShape.Large;
            var width = large ? 128 : 112;
            var height = large ? 96 : 112;
            var radius = large ? 30f : 34f;
            var border = large ? 32f : 40f;
            var canvas = new UiPaintCanvas(width, height, new Vector4(border, border, border, border));

            var pressed = state == UiButtonState.Pressed;
            var disabled = state == UiButtonState.Disabled;
            var top = height - (pressed ? PressDepth : 0);
            var ledge = pressed ? LedgePressed : LedgeNormal;

            var face = disabled ? new Color(0.50f, 0.50f, 0.58f) : BaseColor(style);
            if (pressed) face *= PressedDarken;
            var faceTop = Color.Lerp(face, Color.white, disabled ? 0.05f : 0.20f);
            var faceBottom = face * 0.94f;
            var ledgeColor = face * 0.58f;
            var outline = disabled ? new Color(0.17f, 0.15f, 0.26f) : Outline;
            faceTop.a = faceBottom.a = ledgeColor.a = 1f;

            canvas.FillRoundRect(0f, 0f, width, top, radius, UiPaintCanvas.Solid(outline));
            canvas.FillRoundRect(3f, 3f, width - 3f, top - 3f, radius - 3f, UiPaintCanvas.Solid(ledgeColor));
            canvas.FillRoundRect(3f, ledge, width - 3f, top - 3f, radius - 3f,
                UiPaintCanvas.Vertical(faceTop, faceBottom, top - 3f, ledge));
            if (!disabled)
            {
                var glossTop = top - 8f;
                canvas.FillRoundRect(10f, glossTop - 14f, width - 10f, glossTop, 7f,
                    UiPaintCanvas.Vertical(new Color(1f, 1f, 1f, pressed ? 0.16f : 0.30f), new Color(1f, 1f, 1f, 0.04f), glossTop, glossTop - 14f));
            }
            return canvas;
        }

        // ---------- Khung ----------

        public static UiPaintCanvas Popup()
        {
            const int size = 192;
            var canvas = new UiPaintCanvas(size, size, new Vector4(64f, 64f, 64f, 64f));
            canvas.FillRoundRect(0f, 0f, size, size, 48f, UiPaintCanvas.Solid(Outline));
            canvas.FillRoundRect(3f, 3f, size - 3f, size - 3f, 45f, UiPaintCanvas.Solid(Cream));
            canvas.FillRoundRect(7f, 7f, size - 7f, size - 7f, 41f, UiPaintCanvas.Solid(new Color(0.16f, 0.09f, 0.33f)));
            canvas.FillRoundRect(9f, 9f, size - 9f, size - 9f, 39f, UiPaintCanvas.Vertical(PopupTop, PopupBottom, size - 9f, 9f));
            canvas.FillRoundRect(22f, size - 28f, size - 22f, size - 13f, 7f,
                UiPaintCanvas.Vertical(new Color(1f, 1f, 1f, 0.14f), new Color(1f, 1f, 1f, 0.02f), size - 13f, size - 28f));
            canvas.FillRoundRect(16f, 9f, size - 16f, 21f, 6f, UiPaintCanvas.Solid(new Color(0f, 0f, 0f, 0.16f)));
            return canvas;
        }

        public static UiPaintCanvas Card()
        {
            const int size = 128;
            var canvas = new UiPaintCanvas(size, size, new Vector4(44f, 44f, 44f, 44f));
            canvas.FillRoundRect(0f, 0f, size, size, 32f, UiPaintCanvas.Solid(Outline));
            canvas.FillRoundRect(3f, 3f, size - 3f, size - 3f, 29f,
                UiPaintCanvas.Vertical(new Color(0.31f, 0.21f, 0.57f), new Color(0.22f, 0.14f, 0.43f), size - 3f, 3f));
            canvas.FillRoundRect(14f, size - 20f, size - 14f, size - 8f, 6f,
                UiPaintCanvas.Vertical(new Color(1f, 1f, 1f, 0.10f), new Color(1f, 1f, 1f, 0.02f), size - 8f, size - 20f));
            canvas.FillRoundRect(10f, 3f, size - 10f, 11f, 4f, UiPaintCanvas.Solid(new Color(0f, 0f, 0f, 0.14f)));
            return canvas;
        }

        public static UiPaintCanvas Pill()
        {
            const int width = 96;
            const int height = 64;
            var canvas = new UiPaintCanvas(width, height, new Vector4(32f, 32f, 32f, 32f));
            canvas.FillRoundRect(0f, 0f, width, height, 32f, UiPaintCanvas.Solid(new Color(0.36f, 0.27f, 0.62f, 0.95f)));
            canvas.FillRoundRect(2f, 2f, width - 2f, height - 2f, 30f, UiPaintCanvas.Solid(new Color(0.08f, 0.05f, 0.18f, 0.94f)));
            canvas.FillRoundRect(14f, height - 16f, width - 14f, height - 7f, 4f,
                UiPaintCanvas.Vertical(new Color(1f, 1f, 1f, 0.09f), new Color(1f, 1f, 1f, 0.01f), height - 7f, height - 16f));
            return canvas;
        }

        // ---------- Thanh / slider / công tắc ----------

        /// <summary>Rãnh tối hình viên thuốc (thanh tiến độ cao 48, slider cao 32).</summary>
        public static UiPaintCanvas Track(int height)
        {
            const int width = 96;
            var half = height * 0.5f;
            var canvas = new UiPaintCanvas(width, height, new Vector4(half, half, half, half));
            canvas.FillRoundRect(0f, 0f, width, height, half, UiPaintCanvas.Solid(Outline));
            canvas.FillRoundRect(3f, 3f, width - 3f, height - 3f, half - 3f, UiPaintCanvas.Solid(new Color(0.07f, 0.04f, 0.16f)));
            canvas.FillRoundRect(half * 0.6f, height - 9f, width - half * 0.6f, height - 3f, 3f, UiPaintCanvas.Solid(new Color(0f, 0f, 0f, 0.35f)));
            canvas.FillRoundRect(half * 0.6f, 3f, width - half * 0.6f, 6f, 1.5f, UiPaintCanvas.Solid(new Color(1f, 1f, 1f, 0.07f)));
            return canvas;
        }

        /// <summary>Phần đầy: cam sáng dần lên trên, có dải bóng.</summary>
        public static UiPaintCanvas Fill(int height, Color baseColor)
        {
            const int width = 96;
            var half = height * 0.5f;
            var canvas = new UiPaintCanvas(width, height, new Vector4(half, half, half, half));
            var top = Color.Lerp(baseColor, Color.white, 0.35f);
            var bottom = baseColor * 0.82f;
            top.a = bottom.a = 1f;
            canvas.FillRoundRect(0f, 0f, width, height, half, UiPaintCanvas.Vertical(top, bottom, height, 0f));
            canvas.FillRoundRect(half * 0.6f, height * 0.58f, width - half * 0.6f, height - 3f, Mathf.Max(2f, height * 0.18f),
                UiPaintCanvas.Vertical(new Color(1f, 1f, 1f, 0.35f), new Color(1f, 1f, 1f, 0.05f), height - 3f, height * 0.58f));
            return canvas;
        }

        public static UiPaintCanvas Knob(int size)
        {
            var canvas = new UiPaintCanvas(size, size, Vector4.zero);
            var c = size * 0.5f;
            var r = size * 0.5f - 3f;
            canvas.FillCircle(c, c - 2f, r, UiPaintCanvas.Solid(new Color(0f, 0f, 0f, 0.30f)));
            canvas.FillCircle(c, c, r, UiPaintCanvas.Solid(Outline));
            canvas.FillCircle(c, c, r - 3f, UiPaintCanvas.Solid(Cream));
            canvas.FillCircle(c, c, r - 6f,
                UiPaintCanvas.Vertical(Color.white, new Color(0.88f, 0.85f, 0.96f), c + r - 6f, c - r + 6f));
            return canvas;
        }

        public static UiPaintCanvas Switch(bool on)
        {
            const int width = 128;
            const int height = 64;
            var canvas = new UiPaintCanvas(width, height, new Vector4(32f, 32f, 32f, 32f));
            var face = on ? new Color(0.25f, 0.72f, 0.38f) : new Color(0.42f, 0.42f, 0.50f);
            canvas.FillRoundRect(0f, 0f, width, height, 32f, UiPaintCanvas.Solid(Outline));
            canvas.FillRoundRect(3f, 3f, width - 3f, height - 3f, 29f,
                UiPaintCanvas.Vertical(Color.Lerp(face, Color.white, 0.12f), face * 0.8f, height - 3f, 3f));
            canvas.FillRoundRect(20f, height - 12f, width - 20f, height - 5f, 3f, UiPaintCanvas.Solid(new Color(0f, 0f, 0f, 0.22f)));
            return canvas;
        }

        /// <summary>Vành tròn trắng (tô màu bằng Image.color) cho vòng đếm ngược Filled/Radial360.</summary>
        public static UiPaintCanvas Ring()
        {
            const int size = 256;
            var canvas = new UiPaintCanvas(size, size, Vector4.zero);
            canvas.FillRing(size * 0.5f, size * 0.5f, size * 0.5f - 2f, size * 0.5f - 26f, Color.white);
            return canvas;
        }

        // ---------- Icon ----------

        public static UiPaintCanvas Tick()
        {
            var canvas = new UiPaintCanvas(64, 64, Vector4.zero);
            var knee = new Vector2(27f, 20f);
            Stroke(canvas, (new Vector2(14f, 34f), knee), (knee, new Vector2(51f, 46f)));
            return canvas;
        }

        public static UiPaintCanvas Cross()
        {
            var canvas = new UiPaintCanvas(64, 64, Vector4.zero);
            Stroke(canvas, (new Vector2(18f, 18f), new Vector2(46f, 46f)), (new Vector2(18f, 46f), new Vector2(46f, 18f)));
            return canvas;
        }

        /// <summary>Viền tối cho mọi đoạn trước, rồi nét trắng đè lên (để chỗ giao nhau không bị viền cắt).</summary>
        private static void Stroke(UiPaintCanvas canvas, params (Vector2 a, Vector2 b)[] segments)
        {
            foreach (var (a, b) in segments)
                canvas.FillSegment(a, b, 8f, new Color(Outline.r, Outline.g, Outline.b, 0.85f));
            foreach (var (a, b) in segments)
                canvas.FillSegment(a, b, 5f, Color.white);
        }
    }
}
