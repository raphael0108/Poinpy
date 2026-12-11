using System;
using UnityEngine.Serialization;

namespace Poinpy.Core
{
    /// <summary>Buff đi kèm skin theo độ hiếm. Tỷ lệ dạng 0.05 = +5%.</summary>
    [Serializable]
    public class SkinRarityBuff
    {
        public Rarity rarity;
        public float coinBonus;
        /// <summary>+% <c>maxLaunchHeight</c> (Epic +5%), thay "+% lực phóng".</summary>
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
