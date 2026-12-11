namespace Poinpy.Gameplay
{
    public enum RefillSource
    {
        /// <summary>Đáp xuống mặt trên đất/platform (<see cref="LandingRules"/>).</summary>
        Landing,
        /// <summary>Dẫm đầu quái.</summary>
        Stomp,
        /// <summary>Ăn quả – chỉ cộng điểm.</summary>
        Fruit,
        /// <summary>Chạm/nảy tường.</summary>
        Wall,
    }

    /// <summary>Luật hồi lượt phóng + reset combo. Một chỗ duy nhất quyết định.</summary>
    public static class LaunchRefillRules
    {
        /// <summary>Áp luật lên <paramref name="charges"/>.</summary>
        /// <returns>true nếu combo phải reset.</returns>
        public static bool Apply(RefillSource source, LaunchCharges charges, int stompRefill)
        {
            switch (source)
            {
                case RefillSource.Landing:
                    charges.RefillAll();
                    return true;
                case RefillSource.Stomp:
                    charges.Refill(stompRefill);
                    return false;
                default: // Fruit, Wall: không hồi, không reset
                    return false;
            }
        }
    }
}
