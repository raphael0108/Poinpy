using Poinpy.Run;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.DebugTools
{
    /// <summary>
    /// Poinpy/Debug/Set Stage Timer To 12s: đặt đồng hồ Speed Rush còn 12 giây để thử nhanh cảnh báo (đỏ + đập + nhấp nháy + tích tắc ≤ 10s).
    /// Chỉ dùng khi đang Play và đang ở ải Speed Rush.
    /// </summary>
    public static class StageTimerDebugMenu
    {
        public const float Seconds = 12f;

        [MenuItem("Poinpy/Debug/Set Stage Timer To 12s", priority = 46)]
        private static void SetTimer()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[StageTimerDebugMenu] Chỉ dùng được khi đang Play (vào ải Speed Rush rồi chạy lại).");
                return;
            }
            var clock = Object.FindObjectOfType<SpeedRushClock>();
            if (clock == null || !clock.Active)
            {
                Debug.LogWarning("[StageTimerDebugMenu] Không có đồng hồ: ải hiện tại không phải Speed Rush.");
                return;
            }
            clock.DebugSetRemaining(Seconds);
            Debug.Log($"[StageTimerDebugMenu] Đã đặt đồng hồ ải = {Seconds:0}s.");
        }

        [MenuItem("Poinpy/Debug/Set Stage Timer To 12s", true)]
        private static bool SetTimerValidate() => EditorApplication.isPlaying;
    }
}
