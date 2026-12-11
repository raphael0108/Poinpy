namespace Poinpy.Gameplay
{
    public enum GestureKind
    {
        /// <summary>Không làm gì (giữ lâu mà kéo chưa đủ xa).</summary>
        None,
        /// <summary>Chạm rồi thả nhanh, gần như không kéo → Dậm xuống.</summary>
        Tap,
        /// <summary>Kéo đủ xa → phóng.</summary>
        Launch,
    }

    /// <summary>
    /// Phân loại một lần chạm/nhấn chuột trái. Kéo đủ xa luôn là phóng (bất kể nhanh hay chậm),
    /// nên chạm nhanh để dậm không xung đột với kéo-thả phóng.
    /// </summary>
    public static class PointerGesture
    {
        /// <param name="heldSeconds">Thời gian giữ, giây thật (không bị slow-mo).</param>
        /// <param name="dragDistance">Độ kéo, units.</param>
        public static GestureKind Classify(float heldSeconds, float dragDistance, float tapMaxDuration, float minDragDistance)
        {
            if (dragDistance >= minDragDistance) return GestureKind.Launch;
            return heldSeconds <= tapMaxDuration ? GestureKind.Tap : GestureKind.None;
        }

        /// <summary>
        /// Đã đến lúc hiện đường ngắm + slow-mo chưa? Chỉ khi chắc chắn không còn là chạm nhanh
        /// (kéo đủ xa hoặc giữ quá tapMaxDuration), để chạm nhanh không làm nháy đường ngắm.
        /// </summary>
        public static bool ShouldShowAim(float heldSeconds, float dragDistance, float tapMaxDuration, float minDragDistance) =>
            dragDistance >= minDragDistance || heldSeconds > tapMaxDuration;
    }
}
