using System;
using UnityEngine;

namespace Poinpy.Core
{
    public static class GraphicsQualityService
    {
        public static event Action<int> Changed;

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

        public static void ApplySaved() => Apply(Current);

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
