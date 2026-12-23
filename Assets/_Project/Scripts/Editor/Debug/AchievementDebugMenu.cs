using System;
using Poinpy.Core;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.DebugTools
{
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
                d.stats.bestHeight = Math.Max(d.stats.bestHeight, 500f);
            });
        }
    }
}
