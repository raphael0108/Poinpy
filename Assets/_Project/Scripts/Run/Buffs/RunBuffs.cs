using System;

namespace Poinpy.Run
{
    /// <summary>
    /// Buff roguelike đã chọn trong một run và tổng hiệu ứng. Cộng dồn khi chọn trùng;
    /// trường hút không tăng bán kính, +lượt phóng bị chặn ở <see cref="BuffRules.ExtraLaunchCap"/>. Mất khi hết run.
    /// </summary>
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

        /// <summary>Có còn đáng đưa vào 3 lựa chọn không (không cộng dồn được nữa thì loại).</summary>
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

        /// <returns>false nếu buff không còn nhận được (đã đạt giới hạn).</returns>
        public bool Add(BuffEffect effect)
        {
            if (!CanOffer(effect)) return false;
            counts[(int)effect]++;
            return true;
        }

        /// <summary>+units vào <c>maxLaunchHeight</c>.</summary>
        public float LaunchHeightBonus => Count(BuffEffect.LaunchHeight) * rules.LaunchHeightPerStack;

        /// <summary>Bán kính trường hút quả + Fruit Coin; 0 = chưa có.</summary>
        public float MagnetRadius => Count(BuffEffect.FruitMagnet) > 0 ? rules.MagnetRadius : 0f;

        public int ExtraLaunches =>
            Math.Min(Count(BuffEffect.ExtraLaunch) * rules.ExtraLaunchPerStack, rules.ExtraLaunchCap);

        /// <summary>+% coin cuối run (chỉ áp khi thắng).</summary>
        public float CoinBonus => Count(BuffEffect.CoinBonus) * rules.CoinBonusPerStack;

        public float RopeRangeBonus => Count(BuffEffect.RopeRange) * rules.RopeRangePerStack;

        public int ExtraLivesRemaining => Math.Max(0, Count(BuffEffect.ExtraLife) * rules.ExtraLifePerStack - extraLivesUsed);

        /// <summary>Dùng 1 mạng dự phòng: lần chết kế tiếp tự hồi sinh. false nếu hết.</summary>
        public bool TryConsumeExtraLife()
        {
            if (ExtraLivesRemaining <= 0) return false;
            extraLivesUsed++;
            return true;
        }

        public int MaxLaunches(int baseMaxLaunches) => baseMaxLaunches + ExtraLaunches;

        /// <summary>
        /// Độ cao đỉnh tối đa hiệu dụng: <c>(maxLaunchHeight + buff roguelike) × (1 + buff skin)</c>.
        /// </summary>
        public static float EffectiveMaxLaunchHeight(float baseHeight, float roguelikeBonusUnits, float skinHeightBonus) =>
            (baseHeight + roguelikeBonusUnits) * (1f + skinHeightBonus);
    }
}
