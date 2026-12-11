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
        /// <summary>Đã đáp lên bục có mặt ở độ cao <see cref="TutorialSignal.Value"/> (đơn vị S của Intro Stage), bục bất kỳ kể cả không có zone.</summary>
        HeightReached
    }

    /// <summary>
    /// Một tín hiệu gameplay gửi vào <see cref="TutorialFlow"/>. <see cref="ZoneId"/> = -1 khi không gắn zone.
    /// <see cref="Value"/>: Launched → 1 nếu phóng từ mặt đất, 0 trên không; Fruit/CoinCollected → combo hiện tại.
    /// </summary>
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
