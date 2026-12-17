using NUnit.Framework;
using Poinpy.Core;
using Poinpy.UI;

namespace Poinpy.Tests
{
    public class CoinFormatTests
    {
        [TestCase(0, "0")]
        [TestCase(85, "85")]
        [TestCase(1200, "1.200")]
        [TestCase(9999, "9.999")]
        [TestCase(10000, "10.000")]
        [TestCase(12500, "12.500")]
        [TestCase(99999, "99.999")]
        [TestCase(100000, "100K")]
        [TestCase(125999, "125.9K")]
        [TestCase(999999, "999.9K")]
        [TestCase(1000000, "1M")]
        [TestCase(1250000, "1.2M")]
        [TestCase(9708444, "9.7M")]
        [TestCase(2147483647, "2.1B")]
        [TestCase(-12500, "-12.500")]
        [TestCase(-125000, "-125K")]
        public void Short_FormatsLargeNumbersCompactly(long value, string expected)
        {
            Assert.AreEqual(expected, CoinFormat.Short(value, "vi"));
        }

        [TestCase(999, "999")]
        [TestCase(1200, "1,200")]
        [TestCase(10000, "10,000")]
        [TestCase(99999, "99,999")]
        [TestCase(100000, "100K")]
        [TestCase(125999, "125.9K")]
        [TestCase(-12500, "-12,500")]
        public void Short_English_UsesCommaGrouping(long value, string expected)
        {
            Assert.AreEqual(expected, CoinFormat.Short(value, "en"));
        }

        [Test]
        public void Short_FollowsCurrentLocalizationLanguage()
        {
            Localization.SetLanguage("en");
            try { Assert.AreEqual("10,000", CoinFormat.Short(10000)); }
            finally { Localization.SetLanguage("vi"); }
            Assert.AreEqual("10.000", CoinFormat.Short(10000));
        }

        [Test]
        public void Full_NeverAbbreviates()
        {
            Assert.AreEqual("1.250.000", CoinFormat.Full(1250000, "vi"));
            Assert.AreEqual("1,250,000", CoinFormat.Full(1250000, "en"));
        }

        [Test]
        public void Short_NeverLongerThanSixCharsForAnyInt()
        {
            foreach (var v in new long[] { 9999, 10000, 99999, 999999, 9999999, 99999999, 999999999, int.MaxValue })
                Assert.LessOrEqual(CoinFormat.Short(v, "vi").Length, 6, v.ToString());
        }
    }
}
