namespace Poinpy.Gameplay
{
    /// <summary>Thời lượng các pha (giây), lấy từ <c>BossBalance</c>.</summary>
    public readonly struct BossTimings
    {
        public readonly float Cooldown;
        public readonly float Telegraph;
        public readonly float Attack;

        public BossTimings(float cooldown, float telegraph, float attack)
        {
            Cooldown = cooldown;
            Telegraph = telegraph;
            Attack = attack;
        }
    }
}
