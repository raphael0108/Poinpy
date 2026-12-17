using System;
using UnityEngine.Serialization;

namespace Poinpy.Core
{
    [Serializable]
    public class SkinRarityBuff
    {
        public Rarity rarity;
        public float coinBonus;
        [FormerlySerializedAs("launchForceBonus")]
        public float launchHeightBonus;
        [FormerlySerializedAs("extraAirLaunches")]
        public int extraLaunches;
        public int shieldsPerStage;

        public SkinRarityBuff(Rarity rarity, float coinBonus, float launchHeightBonus, int extraLaunches, int shieldsPerStage)
        {
            this.rarity = rarity;
            this.coinBonus = coinBonus;
            this.launchHeightBonus = launchHeightBonus;
            this.extraLaunches = extraLaunches;
            this.shieldsPerStage = shieldsPerStage;
        }
    }
}
