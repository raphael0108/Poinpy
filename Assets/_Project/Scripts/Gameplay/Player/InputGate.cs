using System;
using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Cổng input của tutorial. Mặc định <see cref="All"/> → run thật không đổi hành vi.
    /// <see cref="pressArea"/> là Rect chuẩn hoá (0..1, gốc dưới-trái); chỉ có tác dụng khi <see cref="hasPressArea"/>.
    /// </summary>
    [Serializable]
    public struct InputGate
    {
        public bool allowAim;
        public bool allowLaunch;
        public bool allowDive;
        public bool hasPressArea;
        public Rect pressArea;

        public static InputGate All => new InputGate { allowAim = true, allowLaunch = true, allowDive = true };
        public static InputGate None => default;

        public InputGate WithPressArea(Rect normalized)
        {
            hasPressArea = true;
            pressArea = normalized;
            return this;
        }

        /// <summary>Nhấn tại <paramref name="screenPos"/> có được nhận không (nhấn ngoài vùng cho phép bị bỏ).</summary>
        public bool AllowsPress(Vector2 screenPos, Vector2 screenSize)
        {
            if (!allowAim && !allowDive) return false;
            if (!hasPressArea) return true;
            if (screenSize.x <= 0f || screenSize.y <= 0f) return true;
            return pressArea.Contains(new Vector2(screenPos.x / screenSize.x, screenPos.y / screenSize.y));
        }

        /// <summary>Hiện đường ngắm/slow-mo khi đang giữ (cần allowAim).</summary>
        public bool AllowsAimView => allowAim;

        /// <summary>Thả tay sau khi kéo đủ xa có phóng không; false = chỉ huỷ ngắm.</summary>
        public bool AllowsLaunch => allowAim && allowLaunch;

        /// <summary>Chạm nhanh / phím S có dậm không.</summary>
        public bool AllowsDive => allowDive;
    }
}
