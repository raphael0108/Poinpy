using System;
using Poinpy.Core;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.DebugTools
{
    /// <summary>
    /// Poinpy/Debug/Grant achievement progress (test save): đẩy bộ đếm vừa đủ ngưỡng cho 5 thành tựu đầu (first_run, fruit_100,
    /// stomp_50, combo_10, height_300) để thử chấm đỏ Hub + nhận thưởng nhanh. Đang Play → SaveSystem sống phát popup; không Play
    /// → mở game sẽ thấy chấm đỏ. Dùng chung bảo vệ save thật của <see cref="MetaDebugMenu.GuardedEdit"/>.
    /// </summary>
    public static class AchievementDebugMenu
    {
        [MenuItem("Poinpy/Debug/Grant achievement progress (test save)", priority = 65)]
        private static void GrantProgress()
        {
            MetaDebugMenu.GuardedEdit("cấp tiến độ thành tựu (5 mục đầu)", d =>
            {
                if (d.stats == null) d.stats = new PlayerStats();
                d.stats.runsPlayed = Math.Max(d.stats.runsPlayed, 1);
                d.stats.fruits = Math.Max(d.stats.fruits, 100);
                d.stats.stomps = Math.Max(d.stats.stomps, 50);
                d.stats.bestCombo = Math.Max(d.stats.bestCombo, 10);
                d.stats.bestHeight = Math.Max(d.stats.bestHeight, 300f);
            });
        }
    }
}
