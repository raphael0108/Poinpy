namespace Poinpy.Meta
{
    /// <summary>Một thành tựu (một dòng Achievements.csv): chỉ số theo dõi, ngưỡng đạt, thưởng xu. Tên + mô tả ở strings.csv (<c>ach.&lt;id&gt;.name/desc</c>).</summary>
    public sealed class AchievementDef
    {
        public readonly string Id;
        public readonly AchievementStat Stat;
        public readonly int Threshold;
        public readonly int Reward;

        public AchievementDef(string id, AchievementStat stat, int threshold, int reward)
        {
            Id = id;
            Stat = stat;
            Threshold = threshold;
            Reward = reward;
        }

        public string NameKey => $"ach.{Id}.name";
        public string DescriptionKey => $"ach.{Id}.desc";
    }
}
