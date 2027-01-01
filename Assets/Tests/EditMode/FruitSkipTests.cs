using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Run;
using UnityEditor;

namespace Poinpy.Tests
{
    public class FruitSkipTests
    {
        private const int Seeds = 50;
        private static readonly StageType[] AllStages = { StageType.SpeedRush, StageType.Survival, StageType.Hybrid, StageType.Boss };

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

        private StageLayout Generate(StageType type, int seed, float? skipPercent = null)
        {
            var rules = GenerationRules.FromBalance(balance, type);
            rules.EnemyBehaviors = catalog.Get(seed % catalog.Count).EnemyBehaviors();
            if (skipPercent.HasValue) rules.FruitSkipPercent = skipPercent.Value;
            var layout = StageGenerator.Generate(pool.chunks, type, seed % catalog.Count, rules, seed);
            Assert.IsEmpty(layout.Errors, $"{type} seed {seed}");
            return layout;
        }

        private static string Key(LayoutSpawn s) =>
            $"{s.Kind}@{s.Cell.x},{s.Cell.y}:{s.Anchor}:{s.Position.x:0.###},{s.Position.y:0.###}:{s.Fruit}:{s.Travel.x},{s.Travel.y}:{s.Tag}:{s.Behavior}";

        private static List<string> NonFruit(StageLayout layout) =>
            layout.Spawns.Where(s => s.Kind != SpawnKind.Fruit).Select(Key).ToList();

        private static List<LayoutSpawn> Fruits(StageLayout layout) =>
            layout.Spawns.Where(s => s.Kind == SpawnKind.Fruit)
                .OrderBy(s => s.Cell.y).ThenBy(s => s.Cell.x).ToList();

        private const float Tolerance = 5f;

        // Ải 1 bỏ nhiều quả hơn (45%), ba ải còn lại 30%.
        private static float ExpectedSkip(StageType type) => type == StageType.SpeedRush ? 45f : 30f;

        [Test]
        public void ShippedAsset_SkipsPerStage_SpeedRush45_Others30()
        {
            foreach (var type in AllStages)
                Assert.AreEqual(ExpectedSkip(type), balance.GetStage(type).fruitSkipPercent, type.ToString());
            Assert.AreEqual(20, balance.energyPerFruit);
        }

        [Test]
        public void CodeDefaults_SkipPerStage_SpeedRush45_Others30()
        {
            var fresh = UnityEngine.ScriptableObject.CreateInstance<GameBalance>();
            try
            {
                foreach (var type in AllStages)
                    Assert.AreEqual(ExpectedSkip(type), fresh.GetStage(type).fruitSkipPercent, type.ToString());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fresh);
            }
        }

        [Test]
        public void Tutorial_DoesNotSkipFruit()
        {
            Assert.AreEqual(0f, TutorialStageLayout.Rules(balance).FruitSkipPercent);
        }

        [Test]
        public void SameSeed_SameFruitAfterSkip()
        {
            foreach (var type in AllStages)
            for (var seed = 0; seed < 5; seed++)
                CollectionAssert.AreEqual(Generate(type, seed).Spawns.Select(Key).ToList(),
                    Generate(type, seed).Spawns.Select(Key).ToList(), $"{type} seed {seed}");
        }

        [Test]
        public void FiftySeeds_FruitDropsByStagePercent_DangersAndCoinsUnchanged_SpreadEvenly()
        {
            // Số năng lượng dư dả để sàn năng lượng không giữ quả lại: chỉ kiểm phần bỏ quả theo %.
            balance = UnityEngine.Object.Instantiate(balance);
            balance.energyCostPerLaunch = 8;
            balance.energyPerFruit = 25;
            var table = new StringBuilder("[FruitSkip] ải | quả tb trước | quả tb sau | giảm\n");
            var failures = new List<string>();
            foreach (var type in AllStages)
            {
                var before = 0;
                var after = 0;
                for (var seed = 0; seed < Seeds; seed++)
                {
                    var full = Generate(type, seed, 0f);
                    var thinned = Generate(type, seed);

                    CollectionAssert.AreEqual(NonFruit(full), NonFruit(thinned),
                        $"{type} seed {seed}: quái/bẫy/coin/checkpoint/cổng phải giữ y như khi không bỏ quả");

                    var fullFruit = Fruits(full);
                    var kept = new HashSet<string>(Fruits(thinned).Select(Key));
                    var fullKeys = new HashSet<string>(fullFruit.Select(Key));
                    Assert.IsTrue(kept.IsSubsetOf(fullKeys), $"{type} seed {seed}: quả còn lại phải đúng chỗ cũ");

                    for (var i = 1; i < fullFruit.Count; i++)
                        Assert.IsFalse(!kept.Contains(Key(fullFruit[i - 1])) && !kept.Contains(Key(fullFruit[i])),
                            $"{type} seed {seed}: bỏ hai quả liền nhau theo chiều cao ở y {fullFruit[i - 1].Cell.y}–{fullFruit[i].Cell.y}");

                    before += fullFruit.Count;
                    after += kept.Count;
                }

                var drop = (1f - (float)after / before) * 100f;
                var expected = balance.GetStage(type).fruitSkipPercent;
                Assert.AreEqual(ExpectedSkip(type), expected, type.ToString());
                table.AppendLine($"{type} | {(float)before / Seeds:0.0} | {(float)after / Seeds:0.0} | {drop:0.0}% (cấu hình {expected:0}%)");
                if (drop < expected - Tolerance || drop > expected + Tolerance)
                    failures.Add($"{type}: giảm {drop:0.0}% (cần {expected - Tolerance:0}–{expected + Tolerance:0}%)");
            }

            TestContext.WriteLine(table.ToString());
            Assert.IsEmpty(failures, string.Join("; ", failures));
        }
    }
}
