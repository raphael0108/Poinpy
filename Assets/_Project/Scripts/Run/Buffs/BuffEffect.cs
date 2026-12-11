namespace Poinpy.Run
{
    /// <summary>Loại hiệu ứng buff roguelike. Độ lớn nằm trong <c>GameBalance</c>.</summary>
    public enum BuffEffect
    {
        /// <summary>+units maxLaunchHeight.</summary>
        LaunchHeight = 0,
        /// <summary>Trường hút quả + Fruit Coin.</summary>
        FruitMagnet = 1,
        /// <summary>+1 mạng dự phòng.</summary>
        ExtraLife = 2,
        /// <summary>+1 lượt phóng, tối đa +2 trong run.</summary>
        ExtraLaunch = 3,
        /// <summary>+% coin cuối run, chỉ khi thắng.</summary>
        CoinBonus = 4,
        /// <summary>+% phạm vi dây (chỉ Co-op).</summary>
        RopeRange = 5,
    }
}
