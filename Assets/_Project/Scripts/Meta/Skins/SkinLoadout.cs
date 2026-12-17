using System;
using System.Collections.Generic;
using Poinpy.Core;

namespace Poinpy.Meta
{
    public readonly struct SkinLoadout
    {
        public readonly string SkinId;
        public readonly Rarity Rarity;
        public readonly float CoinBonus;
        public readonly float LaunchHeightBonus;
        public readonly int ExtraLaunches;
        public readonly int ShieldsPerStage;

        public SkinLoadout(string skinId, Rarity rarity, float coinBonus, float launchHeightBonus, int extraLaunches, int shieldsPerStage)
        {
            SkinId = skinId;
            Rarity = rarity;
            CoinBonus = coinBonus;
            LaunchHeightBonus = launchHeightBonus;
            ExtraLaunches = extraLaunches;
            ShieldsPerStage = shieldsPerStage;
        }

        public static SkinLoadout From(GameBalance balance, string skinId)
        {
            if (balance == null) throw new ArgumentNullException(nameof(balance));
            if (!balance.TryGetSkinRarity(skinId, out var rarity))
            {
                skinId = balance.defaultSkinId;
                if (!balance.TryGetSkinRarity(skinId, out rarity)) rarity = Rarity.Common;
            }
            var buff = balance.GetSkinBuff(rarity);
            return new SkinLoadout(skinId, rarity, buff.coinBonus, buff.launchHeightBonus, buff.extraLaunches, buff.shieldsPerStage);
        }

        public static SkinLoadout None(string skinId = null) => new SkinLoadout(skinId, Rarity.Common, 0f, 0f, 0, 0);

        public bool HasAnyBuff => CoinBonus > 0f || LaunchHeightBonus > 0f || ExtraLaunches > 0 || ShieldsPerStage > 0;

        public List<SkinBuffLine> BuffLines()
        {
            var lines = new List<SkinBuffLine>();
            if (CoinBonus > 0f) lines.Add(new SkinBuffLine(SkinBuffKind.Coin, (int)Math.Round(CoinBonus * 100f)));
            if (LaunchHeightBonus > 0f) lines.Add(new SkinBuffLine(SkinBuffKind.Height, (int)Math.Round(LaunchHeightBonus * 100f)));
            if (ExtraLaunches > 0) lines.Add(new SkinBuffLine(SkinBuffKind.Launch, ExtraLaunches));
            if (ShieldsPerStage > 0) lines.Add(new SkinBuffLine(SkinBuffKind.Shield, ShieldsPerStage));
            return lines;
        }
    }
}
