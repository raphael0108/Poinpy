using System;
using Poinpy.Core;

namespace Poinpy.Run
{
    [Flags]
    public enum StageMask
    {
        None = 0,
        SpeedRush = 1,
        Survival = 2,
        Hybrid = 4,
        Boss = 8,
        All = 15,
    }

    public static class StageMaskExtensions
    {
        public static StageMask Of(StageType type) => (StageMask)(1 << (int)type);

        public static bool Includes(this StageMask mask, StageType type) => (mask & Of(type)) != 0;
    }
}
