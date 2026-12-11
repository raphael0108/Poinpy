namespace Poinpy.Core
{
    /// <summary>Kiểu hành vi của quái thường – sinh map cần biết để không tạo chỗ bất khả thi.</summary>
    public enum EnemyBehavior
    {
        /// <summary>Đi tuần trên platform (Slime, Snail, Mushroom, Cactus).</summary>
        Patrol = 0,
        /// <summary>Bay ngang lượn sin, không chiếm chỗ đáp thật (Bat, Ghost, Bird).</summary>
        Flyer = 1,
        /// <summary>Đứng yên một chỗ trên platform, chặn đường đi bộ (Flower).</summary>
        Stationary = 2,
    }
}
