using System;

namespace Poinpy.Run
{
    public class RunBuffs
    {
        private readonly BuffRules rules;
        private readonly int[] counts = new int[Enum.GetValues(typeof(BuffEffect)).Length];
        private int extraLivesUsed;

        public RunBuffs(BuffRules rules)
        {
            this.rules = rules;
        }

        public int Count(BuffEffect effect) => counts[(int)effect];

        public int TotalPicked
        {
            get
            {
                var sum = 0;
                foreach (var c in counts) sum += c;
                return sum;
            }
        }

        public bool CanOffer(BuffEffect effect)
        {
            switch (effect)
            {
                case BuffEffect.FruitMagnet: return Count(effect) == 0;
                case BuffEffect.ExtraLaunch:
                    return rules.ExtraLaunchPerStack > 0 && ExtraLaunches < rules.ExtraLaunchCap;
                default: return true;
            }
        }

        public bool Add(BuffEffect effect)
        {
            if (!CanOffer(effect)) return false;
            counts[(int)effect]++;
            return true;
        }

        public float LaunchHeightBonus => Count(BuffEffect.LaunchHeight) * rules.LaunchHeightPerStack;

        public float MagnetRadius => Count(BuffEffect.FruitMagnet) > 0 ? rules.MagnetRadius : 0f;

        public int ExtraLaunches =>
            Math.Min(Count(BuffEffect.ExtraLaunch) * rules.ExtraLaunchPerStack, rules.ExtraLaunchCap);

        public float CoinBonus => Count(BuffEffect.CoinBonus) * rules.CoinBonusPerStack;

        public float RopeRangeBonus => Count(BuffEffect.RopeRange) * rules.RopeRangePerStack;

        public int ExtraLivesRemaining => Math.Max(0, Count(BuffEffect.ExtraLife) * rules.ExtraLifePerStack - extraLivesUsed);

        public bool TryConsumeExtraLife()
        {
            if (ExtraLivesRemaining <= 0) return false;
            extraLivesUsed++;
            return true;
        }

        public int MaxLaunches(int baseMaxLaunches) => baseMaxLaunches + ExtraLaunches;

        public static float EffectiveMaxLaunchHeight(float baseHeight, float roguelikeBonusUnits, float skinHeightBonus) =>
            (baseHeight + roguelikeBonusUnits) * (1f + skinHeightBonus);
    }
}
