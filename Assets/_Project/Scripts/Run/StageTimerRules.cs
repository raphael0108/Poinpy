using System;
using Poinpy.Core;

namespace Poinpy.Run
{
    public static class StageTimerRules
    {
        public static bool HasTimer(StageType type, GameBalance balance) =>
            balance != null && balance.timedStages != null && Array.IndexOf(balance.timedStages, type) >= 0;
    }
}
