using System;
using Poinpy.Core;

namespace Poinpy.Gameplay
{
    /// <summary>
    /// Bảng hệ số combo: dưới <see cref="StartLaunches"/> → <see cref="BaseMultiplier"/>;
    /// từ <see cref="StartLaunches"/> tới <see cref="MaxLaunches"/> nội suy tuyến tính
    /// <see cref="StartMultiplier"/> → <see cref="MaxMultiplier"/>; trên đó giữ <see cref="MaxMultiplier"/>.
    /// </summary>
    [Serializable]
    public readonly struct ComboRules
    {
        public readonly float BaseMultiplier;
        public readonly int StartLaunches;
        public readonly float StartMultiplier;
        public readonly int MaxLaunches;
        public readonly float MaxMultiplier;

        public ComboRules(float baseMultiplier, int startLaunches, float startMultiplier, int maxLaunches, float maxMultiplier)
        {
            BaseMultiplier = baseMultiplier;
            StartLaunches = startLaunches;
            StartMultiplier = startMultiplier;
            MaxLaunches = maxLaunches;
            MaxMultiplier = maxMultiplier;
        }

        public static ComboRules FromBalance(GameBalance b) =>
            new ComboRules(b.comboBaseMultiplier, b.comboStartLaunches, b.comboStartMultiplier, b.comboMaxLaunches, b.comboMaxMultiplier);

        public float GetMultiplier(int launches)
        {
            if (launches < StartLaunches) return BaseMultiplier;
            if (launches >= MaxLaunches || MaxLaunches <= StartLaunches) return MaxMultiplier;
            var t = (float)(launches - StartLaunches) / (MaxLaunches - StartLaunches);
            return StartMultiplier + (MaxMultiplier - StartMultiplier) * t;
        }
    }
}
