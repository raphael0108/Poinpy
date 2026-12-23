using NUnit.Framework;
using Poinpy.Core;

namespace Poinpy.Tests
{
    public class LocalizationTableTests
    {
        [Test]
        public void Parse_BasicRows()
        {
            var t = LocalizationTable.Parse("key,vi,en\nhello,Xin chào,Hello\nbye,Tạm biệt,Bye\n");
            Assert.IsTrue(t.TryGet("vi", "hello", out var vi));
            Assert.AreEqual("Xin chào", vi);
            Assert.IsTrue(t.TryGet("en", "bye", out var en));
            Assert.AreEqual("Bye", en);
            Assert.AreEqual(2, t.Count("vi"));
        }

        [Test]
        public void Parse_QuotedCellsWithCommaAndEscapedQuote_AndCrlf()
        {
            var t = LocalizationTable.Parse("key,vi,en\r\nk,\"a, b\",\"say \"\"hi\"\"\"\r\n");
            t.TryGet("vi", "k", out var vi);
            t.TryGet("en", "k", out var en);
            Assert.AreEqual("a, b", vi);
            Assert.AreEqual("say \"hi\"", en);
        }

        [Test]
        public void Parse_SkipsCommentsAndBlankLines()
        {
            var t = LocalizationTable.Parse("key,vi,en\n# nhóm\n\nk,v,e\n");
            Assert.AreEqual(1, t.Count("vi"));
            Assert.IsFalse(t.TryGet("vi", "# nhóm", out _));
        }

        [Test]
        public void Parse_BackslashN_BecomesNewline()
        {
            var t = LocalizationTable.Parse("key,vi,en\nk,dòng1\\ndòng2,l1\\nl2");
            t.TryGet("vi", "k", out var vi);
            Assert.AreEqual("dòng1\ndòng2", vi);
        }

        [Test]
        public void TryGet_MissingKeyOrLanguageOrEmptyCell_ReturnsFalse()
        {
            var t = LocalizationTable.Parse("key,vi,en\nk,có,\n");
            Assert.IsFalse(t.TryGet("vi", "nope", out _));
            Assert.IsFalse(t.TryGet("fr", "k", out _));
            Assert.IsFalse(t.TryGet("en", "k", out _), "ô trống coi như chưa dịch");
        }

        [Test]
        public void Parse_EmptyInput_GivesEmptyTable()
        {
            Assert.AreEqual(0, LocalizationTable.Parse("").Count("vi"));
            Assert.AreEqual(0, LocalizationTable.Parse(null).Count("vi"));
        }

        [Test]
        public void Localization_FallsBackToViThenKey_AndFormats()
        {
            Localization.Load("key,vi,en\nonly_vi,Chỉ có vi,\nboth,Cả hai,Both\ncombo,Combo x{0},Combo x{0}\n");
            Localization.SetLanguage("en");
            try
            {
                Assert.AreEqual("Both", Localization.Get("both"));
                Assert.AreEqual("Chỉ có vi", Localization.Get("only_vi"));
                Assert.AreEqual("unknown.key", Localization.Get("unknown.key"));
                Assert.AreEqual("Combo x1.5", Localization.Format("combo", "1.5"));
            }
            finally
            {
                Localization.SetLanguage("vi");
                Localization.Load(null);
            }
        }

        [Test]
        public void ShippedCsv_HasEveryKeyInBothLanguages()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>(
                "Assets/_Project/Data/Resources/Localization/strings.csv");
            Assert.IsNotNull(asset, "thiếu strings.csv");
            var t = LocalizationTable.Parse(asset.text);
            Assert.Greater(t.Count("vi"), 0);
            Assert.AreEqual(t.Count("vi"), t.Count("en"), "mỗi key phải có cả vi và en");
        }

        private static LocalizationTable LoadShipped()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>(
                "Assets/_Project/Data/Resources/Localization/strings.csv");
            Assert.IsNotNull(asset, "thiếu strings.csv");
            return LocalizationTable.Parse(asset.text);
        }

        [TestCase("tut.lesson.1.desc", "Chạm, kéo, thả để phóng", "Touch, drag, release to launch")]
        [TestCase("tut.lesson.2.desc", "Lượt phóng, nảy tường, dậm xuống", "Launches, wall bounce and dive")]
        [TestCase("tut.lesson.3.desc", "Trái cây, coin và combo", "Fruit, coins and combo")]
        public void ShippedCsv_LessonDescriptions_KeepCommasInsideTheirCell(string key, string vi, string en)
        {
            var t = LoadShipped();
            Assert.IsTrue(t.TryGet("vi", key, out var gotVi));
            Assert.IsTrue(t.TryGet("en", key, out var gotEn));
            Assert.AreEqual(vi, gotVi);
            Assert.AreEqual(en, gotEn);
        }

        [TestCase("buff.fruitmagnet.desc", "Pulls fruit and coins within {0} units")]
        [TestCase("buff.skin.coin", "+{0}% coin")]
        [TestCase("tut.lesson.3.desc", "Fruit, coins and combo")]
        public void ShippedCsv_English_SaysCoinNotFruitCoin(string key, string en)
        {
            var t = LoadShipped();
            Assert.IsTrue(t.TryGet("en", key, out var got));
            Assert.AreEqual(en, got);
            StringAssert.DoesNotContain("Fruit Coin", got);
        }

        [Test]
        public void ShippedCsv_ReviveBoss_SaysHitByBoss()
        {
            var t = LoadShipped();
            Assert.IsTrue(t.TryGet("vi", "revive.boss", out var vi));
            Assert.AreEqual("Bạn trúng đòn của boss!", vi);
        }

        [Test]
        public void ShippedCsv_Vietnamese_UsesConsistentTerms()
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>(
                "Assets/_Project/Data/Resources/Localization/strings.csv");
            var t = LocalizationTable.Parse(asset.text);
            foreach (var line in asset.text.Split('\n'))
            {
                var key = line.Split(',')[0].Trim();
                if (key.Length == 0 || key[0] == '#' || !t.TryGet("vi", key, out var vi)) continue;
                Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(vi, @"\bxu\b"), key + ": dùng coin thay xu");
                StringAssert.DoesNotContain("Fruit Coin", vi, key);
                StringAssert.DoesNotContain("Legendary", vi, key);
                StringAssert.DoesNotContain("Portal", vi, key);
            }
        }
    }
}
