namespace Poinpy.Run
{
    /// <summary>Loại đối tượng sau khi SpawnResolver đã quyết (không còn Slot).</summary>
    public enum SpawnKind
    {
        PlayerStart = 0,
        Checkpoint = 1,
        Portal = 2,
        Fruit = 3,
        Coin = 4,
        Enemy = 5,
        StaticHazard = 6,
        MovingHazard = 7,
        /// <summary>Vùng của Intro Stage; <see cref="LayoutSpawn.Tag"/> = zoneId.</summary>
        TutorialZone = 8,
    }
}
