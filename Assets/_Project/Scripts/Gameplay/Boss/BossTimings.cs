namespace Poinpy.Gameplay
{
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
