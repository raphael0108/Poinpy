using NUnit.Framework;
using Poinpy.Editor.Build;

namespace Poinpy.Tests
{
    public class UiFontCharsetTests
    {
        [Test]
        public void Charset_CoversAllVietnameseLetters()
        {
            const string needed = "ăâđêôơưàáảãạằắẳẵặầấẩẫậèéẻẽẹềếểễệìíỉĩịòóỏõọồốổỗộờớởỡợùúủũụừứửữựỳýỷỹỵ" +
                                  "ĂÂĐÊÔƠƯÀÁẢÃẠẰẮẲẴẶẦẤẨẪẬÈÉẺẼẸỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌỒỐỔỖỘỜỚỞỠỢÙÚỦŨỤỪỨỬỮỰỲÝỶỸỴ";
            foreach (var c in needed)
                Assert.IsTrue(UiFontBuilder.VietnameseCharacters.IndexOf(c) >= 0, $"thiếu '{c}'");
        }

        [Test]
        public void Charset_HasEnDashUsedByStageLabel()
        {
            Assert.IsTrue(UiFontBuilder.VietnameseCharacters.IndexOf('–') >= 0, "thiếu '–' (hud.stage_label)");
        }

        [Test]
        public void Charset_HasAsciiAndNoDuplicates()
        {
            var s = UiFontBuilder.VietnameseCharacters;
            foreach (var c in "AZaz09 !?+-.,:%/()") Assert.IsTrue(s.IndexOf(c) >= 0, $"thiếu '{c}'");
            Assert.AreEqual(s.Length, new System.Collections.Generic.HashSet<char>(s).Count);
        }
    }
}
