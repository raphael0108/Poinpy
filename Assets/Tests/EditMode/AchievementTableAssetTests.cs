using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Bảng thành tựu thật: tổng thưởng 7.700 xu, mọi mục đạt được, "collector" không bắt buộc Legendary.</summary>
    public class AchievementTableAssetTests
    {
        private static AchievementTable RealTable()
        {
            var problems = new List<string>();
            var table = AchievementTable.Parse(Resources.Load<TextAsset>("Achievements").text, problems);
            Assert.IsEmpty(problems, string.Join("\n", problems));
            return table;
        }

        [Test]
        public void RewardsTotal_Is7700_For14Entries()
        {
            var table = RealTable();
            Assert.AreEqual(14, table.Count);
            Assert.AreEqual(7700, table.All.Sum(d => d.Reward));
        }

        [Test]
        public void Collector_IsReachableWithoutLegendary()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalog.AssetPath);
            Assert.IsNotNull(catalog);
            var total = catalog.Skins.Count();
            var nonLegendary = catalog.Skins.Count(s => s.rarity != Rarity.Legendary);
            Assert.GreaterOrEqual(total, 8, "Game phải có ≥ 8 skin.");
            var collector = RealTable().Find("collector");
            Assert.IsNotNull(collector);
            Assert.AreEqual(AchievementStat.SkinsOwned, collector.Stat);
            Assert.LessOrEqual(collector.Threshold, nonLegendary, "collector không được bắt buộc skin Legendary.");
        }
    }
}
