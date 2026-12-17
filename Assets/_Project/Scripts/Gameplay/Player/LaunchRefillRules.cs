namespace Poinpy.Gameplay
{
    public enum RefillSource
    {
        Landing,
        Stomp,
        Fruit,
        Wall,
    }

    public static class LaunchRefillRules
    {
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
                default:
                    return false;
            }
        }
    }
}
