using System;

namespace Poinpy.Core
{
    public enum SfxKind
    {
        Ui,
        Gameplay,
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
