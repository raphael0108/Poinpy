namespace Poinpy.Core
{
    /// <summary>
    /// Tên mọi hiệu ứng âm thanh. Bảng <see cref="AudioLibrary"/> ánh xạ tên → AudioClip (thay file thật bằng cách kéo thả vào bảng).
    /// Tên file theo quy ước <c>SFX_&lt;Id&gt;*.wav</c>. Chỉ THÊM ở cuối: giá trị enum được lưu trong asset.
    /// </summary>
    public enum SfxId
    {
        UiClick = 0,
        PopupOpen,
        PopupClose,
        AimStart,
        Launch,
        LaunchAir,
        Land,
        DiveStart,
        WallBounce,
        Stomp,
        FruitCollect,
        CoinPickup,
        ComboUp,
        ShieldBreak,
        Checkpoint,
        PlayerHit,
        PlayerFall,
        TimeUp,
        Revive,
        BuffPick,
        Portal,
        GachaShake,
        GachaSpin,
        GachaFlipCommon,
        GachaFlipRare,
        GachaFlipEpic,
        GachaFlipLegendary,
        PurchaseSuccess,
        NotEnoughCoins,
        TimerTick,
        TimerTickUrgent,
        SliderSample,
    }
}
