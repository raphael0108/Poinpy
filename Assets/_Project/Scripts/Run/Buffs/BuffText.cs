using System.Globalization;
using Poinpy.Core;

namespace Poinpy.Run
{
    /// <summary>Số hiển thị trong mô tả buff ({0} của strings.csv), lấy từ <see cref="BuffRules"/> (= GameBalance) để không lệch số thật.</summary>
    public static class BuffText
    {
        public static string Value(BuffEffect effect, BuffRules rules)
        {
            switch (effect)
            {
                case BuffEffect.LaunchHeight: return Number(rules.LaunchHeightPerStack);
                case BuffEffect.FruitMagnet: return Number(rules.MagnetRadius);
                case BuffEffect.ExtraLife: return rules.ExtraLifePerStack.ToString(CultureInfo.InvariantCulture);
                case BuffEffect.ExtraLaunch: return rules.ExtraLaunchPerStack.ToString(CultureInfo.InvariantCulture);
                case BuffEffect.CoinBonus: return Number(rules.CoinBonusPerStack * 100f);
                case BuffEffect.RopeRange: return Number(rules.RopeRangePerStack * 100f);
                default: return string.Empty;
            }
        }

        public static string Description(RoguelikeBuff buff, BuffRules rules) =>
            Localization.Format(buff.descriptionKey, Value(buff.effect, rules));

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
