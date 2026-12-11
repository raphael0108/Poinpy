using System;
using UnityEngine;

namespace Poinpy.Core
{
    /// <summary>
    /// Áp Chất lượng đồ hoạ lên máy: <c>Application.targetFrameRate</c> theo <see cref="GraphicsQuality"/> (vSync tắt để giới hạn có hiệu lực).
    /// Gọi <see cref="ApplySaved"/> ở Boot và <see cref="Set"/> khi người chơi đổi (đổi ngay, không cần khởi động lại, rồi ghi save).
    /// Hạt/mây/xoáy tự đọc <see cref="Current"/> mỗi lần dùng nên đổi có hiệu lực ngay trong cảnh đang chạy.
    /// Không đổi <c>QualitySettings</c> level: 6 mức của project không khác nhau ở thứ nào 2D/URP cần.
    /// </summary>
    public static class GraphicsQualityService
    {
        /// <summary>Phát khi mức được áp (tham số = mức đã chuẩn hoá).</summary>
        public static event Action<int> Changed;

        /// <summary>Mức đang dùng: từ save, không có save → mặc định.</summary>
        public static int Current
        {
            get
            {
                var save = SaveSystem.Instance;
                return save != null && save.Data != null && save.Data.settings != null
                    ? GraphicsQuality.Normalize(save.Data.settings.graphicsQuality)
                    : GraphicsQuality.Default;
            }
        }

        /// <summary>Áp mức đã lưu (Boot).</summary>
        public static void ApplySaved() => Apply(Current);

        /// <summary>Đổi mức: ghi save + áp ngay.</summary>
        public static void Set(int level)
        {
            level = GraphicsQuality.Normalize(level);
            var save = SaveSystem.Instance;
            if (save != null) save.SetGraphicsQuality(level);
            Apply(level);
        }

        public static void Apply(int level)
        {
            level = GraphicsQuality.Normalize(level);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = GraphicsQuality.TargetFrameRate(level, FeelConfig.Current);
            Changed?.Invoke(level);
        }
    }
}
