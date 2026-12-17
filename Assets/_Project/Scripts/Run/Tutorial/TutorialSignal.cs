namespace Poinpy.Run
{
    public enum TutorialSignalKind
    {
        Confirm,
        AimHeld,
        Launched,
        Landed,
        ZoneEntered,
        PassedThrough,
        WallBounced,
        DiveStarted,
        FruitCollected,
        CoinCollected,
        EnemyKilled,
        Died,
        BuffPicked,
        PortalReached,
        HeightReached
    }

    public readonly struct TutorialSignal
    {
        public readonly TutorialSignalKind Kind;
        public readonly int ZoneId;
        public readonly int Value;

        public TutorialSignal(TutorialSignalKind kind, int zoneId = -1, int value = 0)
        {
            Kind = kind;
            ZoneId = zoneId;
            Value = value;
        }
    }
}
