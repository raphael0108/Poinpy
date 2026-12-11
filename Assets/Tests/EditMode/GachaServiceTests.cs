using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Gacha: tỷ lệ, pity, hoàn tiền, trừ coin.</summary>
    public class GachaServiceTests
    {
        private const float RollCommon = 0f;
        private const float RollLegend = 0.995f; // ≥ 99% → Legendary

        private GameBalance balance;
        private GachaConfig config;
        private string[][] ids;

        [SetUp]
        public void SetUp()
        {
            balance = ScriptableObject.CreateInstance<GameBalance>();
            config = GachaConfig.FromBalance(balance);
            ids = new string[4][];
            for (var r = 0; r < 4; r++)
                ids[r] = balance.skinRarities.Where(e => e.rarity == (Rarity)r).Select(e => e.skinId).ToArray();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(balance);

        private GachaService Service(IRandom random, GachaConfig cfg = null) => new GachaService(cfg ?? config, ids, random);

        private static SaveData Save(int coins, int pity = 0)
        {
            var d = SaveData.CreateDefault();
            d.coins = coins;
            d.gachaPity = pity;
            return d;
        }

        private static string Snapshot(SaveData d) => JsonUtility.ToJson(d);

        // ---------- Cấu hình ----------

        [Test]
        public void Config_FromBalance_MatchesGdd()
        {
            Assert.AreEqual(500, config.SingleCost);
            Assert.AreEqual(4500, config.TenCost);
            Assert.AreEqual(450, config.PricePerPull(GachaKind.Ten));
            Assert.AreEqual(250, config.RefundPerDuplicate(GachaKind.Single));
            Assert.AreEqual(225, config.RefundPerDuplicate(GachaKind.Ten));
            Assert.AreEqual(50, config.PityPulls);
        }

        // ---------- Phân bố ----------

        [Test]
        public void RawRoll_100kPulls_MatchesRates_WithinHalfPercent()
        {
            var service = Service(new SeededRandom(12345));
            var counts = new int[4];
            const int n = 100_000;
            for (var i = 0; i < n; i++) counts[(int)service.RollRarity()]++;

            var expected = new[] { 70f, 20f, 9f, 1f };
            for (var r = 0; r < 4; r++)
                Assert.AreEqual(expected[r], counts[r] * 100f / n, 0.5f, $"độ hiếm {(Rarity)r}");
        }

        [Test]
        public void FullSystem_100kPulls_LegendaryAboutTwoPointFivePercent_NeverLongerThanPityDrought()
        {
            var service = Service(new SeededRandom(777));
            var data = Save(int.MaxValue);
            const int n = 100_000;
            int legendary = 0, drought = 0, maxDrought = 0;
            for (var i = 0; i < n; i++)
            {
                data.coins = int.MaxValue; // chỉ đo phân bố, không đo kinh tế
                Assert.IsTrue(service.TryPull(data, GachaKind.Single, out var report));
                if (report.Pulls[0].Rarity == Rarity.Legendary) { legendary++; drought = 0; }
                else maxDrought = System.Math.Max(maxDrought, ++drought);
            }
            Assert.AreEqual(2.53f, legendary * 100f / n, 0.3f);
            Assert.LessOrEqual(maxDrought, config.PityPulls - 1, "không có chuỗi > 49 lượt không Legendary");
        }

        [Test]
        public void SkinWithinRarity_IsUniform()
        {
            var service = Service(new SeededRandom(99));
            var data = Save(int.MaxValue);
            var seen = ids[(int)Rarity.Common].ToDictionary(id => id, _ => 0);
            var commons = 0;
            for (var i = 0; i < 30_000; i++)
            {
                data.coins = int.MaxValue;
                service.TryPull(data, GachaKind.Single, out var r);
                if (r.Pulls[0].Rarity != Rarity.Common) continue;
                seen[r.Pulls[0].SkinId]++;
                commons++;
            }
            foreach (var kv in seen) Assert.AreEqual(1f / seen.Count, kv.Value / (float)commons, 0.02f, kv.Key);
        }

        // ---------- Pity ----------

        [Test]
        public void Pity_AlwaysCommonRolls_FiftiethPullIsLegendaryByPity_ThenResets()
        {
            var service = Service(new FakeRandom(RollCommon));
            var data = Save(int.MaxValue);
            for (var i = 1; i <= 120; i++)
            {
                data.coins = int.MaxValue;
                Assert.IsTrue(service.TryPull(data, GachaKind.Single, out var report));
                var p = report.Pulls[0];
                var expectLegend = i % 50 == 0;
                Assert.AreEqual(expectLegend, p.Rarity == Rarity.Legendary, $"lượt {i}");
                Assert.AreEqual(expectLegend, p.ByPity, $"lượt {i}");
                Assert.AreEqual(expectLegend ? 0 : i % 50, report.PityAfter, $"lượt {i}");
            }
        }

        [Test]
        public void Pity_NaturalLegendaryAtPullTen_ResetsAndNextForcedIsPullSixty()
        {
            var rolls = Enumerable.Repeat(RollCommon, 9).Append(RollLegend).ToArray();
            var service = Service(new FakeRandom(RollCommon, rolls));
            var data = Save(int.MaxValue);
            for (var i = 1; i <= 60; i++)
            {
                data.coins = int.MaxValue;
                service.TryPull(data, GachaKind.Single, out var report);
                var p = report.Pulls[0];
                if (i == 10)
                {
                    Assert.AreEqual(Rarity.Legendary, p.Rarity);
                    Assert.IsFalse(p.ByPity, "lượt 10 là Legendary tự nhiên");
                    Assert.AreEqual(0, data.gachaPity);
                }
                else if (i == 60) { Assert.AreEqual(Rarity.Legendary, p.Rarity); Assert.IsTrue(p.ByPity); }
                else Assert.AreNotEqual(Rarity.Legendary, p.Rarity, $"lượt {i}");
            }
        }

        [Test]
        public void Pity_CrossesTenPackBoundary_FifthPullOfPackIsForced()
        {
            var service = Service(new FakeRandom(RollCommon));
            var data = Save(10_000, pity: 45);
            Assert.IsTrue(service.TryPull(data, GachaKind.Ten, out var report));
            for (var i = 0; i < 10; i++)
            {
                Assert.AreEqual(i == 4, report.Pulls[i].Rarity == Rarity.Legendary, $"lượt {i + 1} trong gói");
                Assert.AreEqual(i == 4, report.Pulls[i].ByPity);
            }
            Assert.AreEqual(45, report.PityBefore);
            Assert.AreEqual(5, report.PityAfter);
            Assert.AreEqual(5, data.gachaPity);
        }

        [Test]
        public void Pity_Disabled_WhenPityPullsZero()
        {
            var cfg = new GachaConfig(500, 4500, 10, new[] { 70f, 20f, 9f, 1f }, 0, 0.5f);
            var service = Service(new FakeRandom(RollCommon), cfg);
            var data = Save(int.MaxValue);
            for (var i = 0; i < 100; i++)
            {
                data.coins = int.MaxValue;
                service.TryPull(data, GachaKind.Single, out var r);
                Assert.AreNotEqual(Rarity.Legendary, r.Pulls[0].Rarity);
            }
        }

        // ---------- Hoàn tiền ----------

        [Test]
        public void Single_Duplicate_RefundsTwoHundredFifty()
        {
            var service = Service(new FakeRandom(RollCommon)); // Classic_Cat (đã sở hữu)
            var data = Save(500);
            Assert.IsTrue(service.TryPull(data, GachaKind.Single, out var report));
            Assert.IsFalse(report.Pulls[0].IsNew);
            Assert.AreEqual(250, report.Pulls[0].Refund);
            Assert.AreEqual(250, report.TotalRefund);
            Assert.AreEqual(250, data.coins);
            Assert.AreEqual(500, report.CoinsBefore);
            Assert.AreEqual(250, report.CoinsAfter);
        }

        [Test]
        public void Single_NewSkin_NoRefund_AndOwned()
        {
            var data = Save(500);
            data.ownedSkins.Clear();
            var service = Service(new FakeRandom(RollCommon));
            Assert.IsTrue(service.TryPull(data, GachaKind.Single, out var report));
            Assert.IsTrue(report.Pulls[0].IsNew);
            Assert.AreEqual(0, report.TotalRefund);
            Assert.AreEqual(0, data.coins);
            CollectionAssert.Contains(data.ownedSkins, report.Pulls[0].SkinId);
        }

        [Test]
        public void Ten_Duplicates_RefundTwoHundredTwentyFiveEach_AndSameSkinInPackCountsAsDuplicate()
        {
            var data = Save(4500);
            data.ownedSkins.Clear(); // lượt 1 mới, lượt 2–10 trùng lượt 1 trong cùng gói
            var service = Service(new FakeRandom(RollCommon));
            Assert.IsTrue(service.TryPull(data, GachaKind.Ten, out var report));
            Assert.IsTrue(report.Pulls[0].IsNew);
            Assert.AreEqual(9, report.Pulls.Count(p => !p.IsNew));
            Assert.IsTrue(report.Pulls.Skip(1).All(p => p.Refund == 225));
            Assert.AreEqual(9 * 225, report.TotalRefund);
            Assert.AreEqual(9 * 225, data.coins, "4500 − 4500 + hoàn");
        }

        [Test]
        public void LegendaryDuplicate_StillRefunds_AndResetsPity()
        {
            var data = Save(500, pity: 49);
            SkinInventory.Grant(data, "Golden_King");
            var service = Service(new FakeRandom(RollCommon));
            Assert.IsTrue(service.TryPull(data, GachaKind.Single, out var report));
            Assert.AreEqual("Golden_King", report.Pulls[0].SkinId);
            Assert.IsTrue(report.Pulls[0].ByPity);
            Assert.IsFalse(report.Pulls[0].IsNew);
            Assert.AreEqual(250, report.Pulls[0].Refund);
            Assert.AreEqual(0, data.gachaPity);
        }

        [Test]
        public void OwningAllEight_EveryPullRefunds()
        {
            var data = Save(0);
            foreach (var id in ids.SelectMany(a => a)) SkinInventory.Grant(data, id);
            var service = Service(new SeededRandom(5));
            for (var i = 0; i < 200; i++)
            {
                data.coins = 4500;
                Assert.IsTrue(service.TryPull(data, GachaKind.Ten, out var r));
                Assert.IsTrue(r.Pulls.All(p => !p.IsNew && p.Refund == 225));
                Assert.AreEqual(2250, data.coins);
                Assert.AreEqual(8, data.ownedSkins.Count);
            }
        }

        // ---------- Trừ coin ----------

        [Test]
        public void Ten_ChargesFourThousandFiveHundred_NotFiveThousand()
        {
            var data = Save(5000);
            foreach (var id in ids.SelectMany(a => a)) SkinInventory.Grant(data, id); // toàn bộ trùng
            var service = Service(new SeededRandom(1));
            Assert.IsTrue(service.TryPull(data, GachaKind.Ten, out var report));
            Assert.AreEqual(4500, report.Cost);
            Assert.AreEqual(5000 - 4500 + 10 * 225, data.coins);
        }

        [Test]
        public void NotEnoughCoins_ReturnsFalse_SaveUnchanged()
        {
            var service = Service(new SeededRandom(3));

            var d1 = Save(4499, pity: 7);
            var before1 = Snapshot(d1);
            Assert.IsFalse(service.TryPull(d1, GachaKind.Ten, out var r1));
            Assert.IsNull(r1);
            Assert.AreEqual(before1, Snapshot(d1));

            var d2 = Save(499, pity: 7);
            var before2 = Snapshot(d2);
            Assert.IsFalse(service.TryPull(d2, GachaKind.Single, out _));
            Assert.AreEqual(before2, Snapshot(d2));

            Assert.IsFalse(service.CanAfford(d1, GachaKind.Ten));
            Assert.IsTrue(service.CanAfford(d1, GachaKind.Single));
        }

        [Test]
        public void Coins_NeverNegative_OverManyPulls()
        {
            var service = Service(new SeededRandom(42));
            var data = Save(10_000);
            for (var i = 0; i < 2000; i++)
            {
                service.TryPull(data, i % 3 == 0 ? GachaKind.Ten : GachaKind.Single, out _);
                Assert.GreaterOrEqual(data.coins, 0);
            }
        }

        // ---------- Tỷ lệ bất thường ----------

        [Test]
        public void Rates_NotSummingToHundred_AreNormalised_NoCrash()
        {
            var scaled = new GachaConfig(500, 4500, 10, new[] { 140f, 40f, 18f, 2f }, 50, 0.5f); // gấp đôi
            var service = Service(new SeededRandom(8), scaled);
            var counts = new int[4];
            for (var i = 0; i < 50_000; i++) counts[(int)service.RollRarity()]++;
            Assert.AreEqual(70f, counts[0] * 100f / 50_000, 1f);
            Assert.AreEqual(1f, counts[3] * 100f / 50_000, 0.5f);
        }

        [Test]
        public void Rates_AllZero_FallsBackWithoutCrash()
        {
            var zero = new GachaConfig(500, 4500, 10, new[] { 0f, 0f, 0f, 0f }, 50, 0.5f);
            var service = Service(new SeededRandom(8), zero);
            var data = Save(500);
            Assert.DoesNotThrow(() => service.TryPull(data, GachaKind.Single, out _));
        }

        [Test]
        public void EmptyCatalog_TryPullReturnsFalse()
        {
            var service = new GachaService(config, new string[4][], new SeededRandom(1));
            var data = Save(5000);
            var before = Snapshot(data);
            Assert.IsFalse(service.TryPull(data, GachaKind.Single, out _));
            Assert.AreEqual(before, Snapshot(data));
        }
    }
}
