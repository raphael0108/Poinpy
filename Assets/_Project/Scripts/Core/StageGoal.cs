namespace Poinpy.Core
{
    public static class StageGoal
    {
        public static string KeyFor(StageType type)
        {
            switch (type)
            {
                case StageType.SpeedRush: return "stage.goal.speedrush";
                case StageType.Survival: return "stage.goal.survival";
                case StageType.Hybrid: return "stage.goal.hybrid";
                default: return "stage.goal.boss";
            }
        }

        public static bool IsEnabled(SaveData data) => data == null || data.settings == null || data.settings.showStageGoal;
    }
}
