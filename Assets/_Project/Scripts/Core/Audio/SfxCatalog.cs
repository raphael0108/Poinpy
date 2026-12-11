using System;

namespace Poinpy.Core
{
    /// <summary>Nhóm hành vi của SFX khi Tạm dừng.</summary>
    public enum SfxKind
    {
        /// <summary>UI / màn đóng băng (chọn buff, Gacha, nút Tạm dừng…): vẫn phát khi game dừng.</summary>
        Ui,
        /// <summary>Gameplay: dừng hẳn khi Tạm dừng (đang phát bị cắt, mới không phát).</summary>
        Gameplay,
        /// <summary>Tiếng báo kết cục (chết, hết giờ): phát đúng lúc game vừa bị đóng băng nên không bị cắt.</summary>
        Stinger,
    }

    public static class SfxCatalog
    {
        public static SfxKind KindOf(SfxId id)
        {
            switch (id)
            {
                case SfxId.UiClick:
                case SfxId.PopupOpen:
                case SfxId.PopupClose:
                case SfxId.BuffPick:
                case SfxId.GachaShake:
                case SfxId.GachaSpin:
                case SfxId.GachaFlipCommon:
                case SfxId.GachaFlipRare:
                case SfxId.GachaFlipEpic:
                case SfxId.GachaFlipLegendary:
                case SfxId.PurchaseSuccess:
                case SfxId.NotEnoughCoins:
                case SfxId.SliderSample:
                    return SfxKind.Ui;
                case SfxId.PlayerHit:
                case SfxId.PlayerFall:
                case SfxId.TimeUp:
                    return SfxKind.Stinger;
                default:
                    return SfxKind.Gameplay;
            }
        }

        public static SfxId GachaFlip(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return SfxId.GachaFlipRare;
                case Rarity.Epic: return SfxId.GachaFlipEpic;
                case Rarity.Legendary: return SfxId.GachaFlipLegendary;
                default: return SfxId.GachaFlipCommon;
            }
        }

        public static SfxId ForDeath(DeathCause cause)
        {
            switch (cause)
            {
                case DeathCause.Fall: return SfxId.PlayerFall;
                case DeathCause.TimeUp: return SfxId.TimeUp;
                default: return SfxId.PlayerHit;
            }
        }

        public static SfxId[] All => (SfxId[])Enum.GetValues(typeof(SfxId));
    }
}
