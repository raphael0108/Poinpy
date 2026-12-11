namespace Poinpy.Run
{
    /// <summary>11 bước của Intro Stage. Giá trị = chỉ số bước. Ngắm + Phóng đã gộp thành <see cref="Launch"/>; Fruit/Combo là thẻ ghi chú; Chọn buff nằm trong <see cref="Portal"/>; <see cref="Complete"/> là màn "Bạn đã sẵn sàng!".</summary>
    public enum TutorialStepId
    {
        Welcome = 0,
        Launch = 1,
        Charges = 2,
        WallBounce = 3,
        Dive = 4,
        Fruit = 5,
        Combo = 6,
        Stomp = 7,
        Hazard = 8,
        Portal = 9,
        Complete = 10
    }
}
