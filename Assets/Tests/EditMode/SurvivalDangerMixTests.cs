using System.Linq;
using System.Text;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;

namespace Poinpy.Tests
{
    public class SurvivalDangerMixTests
    {
        private const int Seeds = 50;
        private const float MaxGap = 0.15f;

        private GameBalance balance;
        private ChunkPool pool;
        private BiomeCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            balance = AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
            pool = AssetDatabase.LoadAssetAtPath<ChunkPool>(ChunkPool.AssetPath);
            catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            Assert.IsNotNull(balance);
            Assert.IsNotNull(pool, "chạy Poinpy/Build/Starter Chunks");
            Assert.IsNotNull(catalog, "chạy Poinpy/Build/Run Data");
        }

        private struct Mix
        {
            public float Enemy, Static, Moving, Fruit;
            public float Hazard => Static + Moving;
            public float Total => Enemy + Hazard;
            public float Gap => Enemy <= 0f && Hazard <= 0f ? 0f : System.Math.Abs(Enemy - Hazard) / System.Math.Max(Enemy, Hazard);
        }

        private Mix Average(float? enemyRate = null, float? hazardRate = null)
        {
            var mix = new Mix();
            for (var seed = 0; seed < Seeds; seed++)
            {
                var rules = GenerationRules.FromBalance(balance, StageType.Survival);
                rules.EnemyBehaviors = catalog.Get(seed % catalog.Count).EnemyBehaviors();
                if (enemyRate.HasValue) rules.EnemyRate = enemyRate.Value;
                if (hazardRate.HasValue) rules.HazardRate = hazardRate.Value;
                var layout = StageGenerator.Generate(pool.chunks, StageType.Survival, seed % catalog.Count, rules, seed);
                Assert.IsEmpty(layout.Errors, $"seed {seed}");
                mix.Enemy += layout.SpawnsOf(SpawnKind.Enemy).Count();
                mix.Static += layout.SpawnsOf(SpawnKind.StaticHazard).Count();
                mix.Moving += layout.SpawnsOf(SpawnKind.MovingHazard).Count();
                mix.Fruit += layout.SpawnsOf(SpawnKind.Fruit).Count();
            }

            mix.Enemy /= Seeds;
            mix.Static /= Seeds;
            mix.Moving /= Seeds;
            mix.Fruit /= Seeds;
            return mix;
        }

        private static string Row(string label, Mix m) =>
            $"{label} | {m.Enemy:0.0} | {m.Static:0.0} | {m.Moving:0.0} | {m.Total:0.0} | {m.Fruit:0.0} | {m.Gap * 100f:0.0}%";

        [Test]
        public void FiftySeeds_EnemiesAndHazards_WithinFifteenPercent()
        {
            var stage = balance.GetStage(StageType.Survival);
            Assert.AreEqual(100f, stage.RateSum, 0.0001f);

            var before = Average(45f, 35f);
            var after = Average();
            TestContext.WriteLine(new StringBuilder("[SurvivalMix] tỷ lệ | quái | bẫy đứng yên | bẫy di chuyển | tổng | quả | chênh quái/bẫy\n")
                .AppendLine(Row("trước 20/45/35", before))
                .AppendLine(Row($"sau {stage.fruitRate:0}/{stage.enemyRate:0}/{stage.hazardRate:0}", after)).ToString());

            Assert.LessOrEqual(after.Gap, MaxGap,
                $"ải 2: quái tb {after.Enemy:0.0} so với bẫy tb {after.Hazard:0.0} (đứng yên {after.Static:0.0} + di chuyển {after.Moving:0.0})");
        }
    }
}
