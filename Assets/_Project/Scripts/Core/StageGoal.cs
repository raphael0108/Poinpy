namespace Poinpy.Core
{
    /// <summary>Dòng mục tiêu hiện đầu mỗi ải (chuỗi nằm trong strings.csv, nhóm "Dòng mục tiêu đầu ải").</summary>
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

        /// <summary>Cài đặt "Hiện mục tiêu ải"; không có save (mở thẳng scene Game để thử) → bật.</summary>
        public static bool IsEnabled(SaveData data) => data == null || data.settings == null || data.settings.showStageGoal;
    }
}
