using System.IO;
using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Gameplay;
using Poinpy.Run;
using UnityEditor;

namespace Poinpy.Tests
{
    /// <summary>Asset dữ liệu do menu <c>Poinpy/Build/Run Data</c> tạo phải đủ và khớp.</summary>
    public class RunDataAssetTests
    {
        private const string StringsPath = "Assets/_Project/Data/Resources/Localization/strings.csv";

        private static T[] LoadAll<T>(string folder) where T : UnityEngine.Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

        private static LocalizationTable Strings => LocalizationTable.Parse(File.ReadAllText(StringsPath));

        private static GameBalance Balance => AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);

        [Test]
        public void Catalog_HasThreeBiomes_InUnlockOrder()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            Assert.IsNotNull(catalog, "chạy Poinpy/Build/Run Data");
            CollectionAssert.AreEqual(new[] { "Garden", "Ice", "Lava" }, catalog.biomes.Select(b => b.biomeId));
        }

        [Test]
        public void EveryBiome_IsFullyConfigured()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            foreach (var biome in catalog.biomes)
            {
                Assert.IsNotNull(biome.tiles.groundTop, $"{biome.biomeId} groundTop");
                Assert.IsNotNull(biome.tiles.groundFill, $"{biome.biomeId} groundFill");
                Assert.IsNotNull(biome.tiles.platformTop, $"{biome.biomeId} platformTop");
                Assert.IsNotNull(biome.tiles.wall, $"{biome.biomeId} wall");
                Assert.IsNotNull(biome.portalIdle, $"{biome.biomeId} portalIdle");
                Assert.IsNotNull(biome.portalActive, $"{biome.biomeId} portalActive");
                Assert.IsNotNull(biome.portalBoss, $"{biome.biomeId} portalBoss");
                Assert.AreEqual(4, biome.parallaxFar.Length);
                Assert.AreEqual(4, biome.parallaxNear.Length);
                Assert.IsNotEmpty(biome.enemyPrefabs, $"{biome.biomeId} cần ít nhất 1 quái");
                Assert.IsNotNull(biome.boss, $"{biome.biomeId} boss");
            }
        }

        private static float Dist(UnityEngine.Color a, UnityEngine.Color b) =>
            UnityEngine.Mathf.Sqrt(UnityEngine.Mathf.Pow(a.r - b.r, 2) + UnityEngine.Mathf.Pow(a.g - b.g, 2) + UnityEngine.Mathf.Pow(a.b - b.b, 2));

        /// <summary>Băng Tuyết / Dung Nham phải đổi màu tile + trời + nền rõ rệt so với Khu Vườn và với nhau.</summary>
        [Test]
        public void Biomes_AreVisuallyDistinct_TilesSkyBackgroundEnemiesBoss()
        {
            var b = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath).biomes;
            for (var i = 0; i < b.Length; i++)
                for (var j = i + 1; j < b.Length; j++)
                {
                    var n = $"{b[i].biomeId} vs {b[j].biomeId}";
                    Assert.IsTrue(Dist(b[i].tiles.tint, b[j].tiles.tint) > 0.3f || b[i].tiles.gradientMap != b[j].tiles.gradientMap, $"màu tile {n}");
                    Assert.Greater(Dist(b[i].skyColor, b[j].skyColor), 0.25f, $"màu trời {n}");
                    Assert.IsTrue(Dist(b[i].parallaxFarTint, b[j].parallaxFarTint) > 0.3f || b[i].tiles.gradientMap != b[j].tiles.gradientMap, $"nền xa {n}");
                    Assert.AreNotEqual(b[i].portalIdle, b[j].portalIdle, $"portal {n}");
                    Assert.AreNotEqual(b[i].boss, b[j].boss, $"boss {n}");
                    CollectionAssert.IsEmpty(b[i].enemyPrefabs.Intersect(b[j].enemyPrefabs), $"quái {n} không được trùng");
                    CollectionAssert.IsEmpty(b[i].staticHazardPrefabs.Intersect(b[j].staticHazardPrefabs), $"bẫy {n} không được trùng");
                }
        }

        private static UnityEngine.Color[] SourcePixels(UnityEngine.Sprite sprite)
        {
            var tex = new UnityEngine.Texture2D(2, 2);
            UnityEngine.ImageConversion.LoadImage(tex, File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)));
            var r = sprite.textureRect;
            return tex.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
        }

        private static UnityEngine.Color AverageOpaque(UnityEngine.Color[] px)
        {
            var sum = UnityEngine.Color.black;
            var n = 0;
            foreach (var c in px)
            {
                if (c.a < 0.5f) continue;
                sum += c;
                n++;
            }
            return n == 0 ? UnityEngine.Color.black : sum / n;
        }

        /// <summary>Băng Tuyết: sau palette swap, màu trung bình của MỌI tile (đất, platform, tường) và nền không còn ưu thế kênh xanh lá, nghiêng về xanh lam.</summary>
        [Test]
        public void IceTiles_AfterRecolor_HaveNoGreenDominance_ButGardenDoes()
        {
            var biomes = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath).biomes;
            var garden = biomes.First(b => b.biomeId == "Garden");
            var ice = biomes.First(b => b.biomeId == "Ice");
            Assert.IsTrue(ice.tiles.gradientMap, "Ice phải bật gradientMap.");

            var gardenTop = AverageOpaque(SourcePixels(((UnityEngine.Tilemaps.Tile)garden.tiles.groundTop).sprite));
            Assert.Greater(gardenTop.g, gardenTop.b + 0.05f, "mặt cỏ Khu Vườn phải thiên xanh lá (đối chứng).");

            var tiles = new[] { ice.tiles.groundTop, ice.tiles.groundFill, ice.tiles.platformTop, ice.tiles.wall };
            var sprites = tiles.Select(t => ((UnityEngine.Tilemaps.Tile)t).sprite)
                .Concat(ice.parallaxFar).Concat(ice.parallaxNear).ToArray();
            foreach (var sprite in sprites)
            {
                var avg = AverageOpaque(TileRecolor.MapPixels(SourcePixels(sprite), ice.tiles));
                Assert.LessOrEqual(avg.g, UnityEngine.Mathf.Max(avg.r, avg.b), $"{sprite.name}: kênh xanh lá không được trội ({avg}).");
                Assert.Greater(avg.b, avg.r, $"{sprite.name}: phải nghiêng xanh lam/băng ({avg}).");
                Assert.Greater((avg.r + avg.g + avg.b) / 3f, 0.4f, $"{sprite.name}: phải đủ sáng ({avg}).");
            }
        }

        [Test]
        public void BossPerBiome_MatchesGdd()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<BiomeCatalog>(BiomeCatalog.AssetPath);
            CollectionAssert.AreEqual(new[] { "King_Slime", "Bat_King", "Lava_Golem" },
                catalog.biomes.Select(b => b.boss.bossId));
        }

        [Test]
        public void EveryBoss_HasTwoSkills_AndBalanceEntry()
        {
            var bosses = LoadAll<BossDefinition>("Assets/_Project/Data/Bosses");
            Assert.AreEqual(3, bosses.Length);
            foreach (var boss in bosses)
            {
                Assert.AreEqual(2, boss.skills.Length, $"{boss.bossId} 2 skill (#46)");
                Assert.DoesNotThrow(() => Balance.GetBoss(boss.bossId), $"GameBalance.bosses thiếu {boss.bossId}");
            }
        }

        [Test]
        public void Skills_MatchGdd()
        {
            BossSkillKind[] Of(string id) => LoadAll<BossDefinition>("Assets/_Project/Data/Bosses").Single(b => b.bossId == id).skills;
            CollectionAssert.AreEquivalent(new[] { BossSkillKind.JumpSlamShockwave, BossSkillKind.SpawnMinions }, Of("King_Slime"));
            CollectionAssert.AreEquivalent(new[] { BossSkillKind.DiveStrike, BossSkillKind.ProjectileRain }, Of("Bat_King"));
            CollectionAssert.AreEquivalent(new[] { BossSkillKind.MeteorRain, BossSkillKind.FireColumn }, Of("Lava_Golem"));
        }

        [Test]
        public void Stages_OnePerType_WithTimerAndBossFlags()
        {
            var stages = LoadAll<StageConfig>("Assets/_Project/Data/Stages");
            CollectionAssert.AreEquivalent(
                new[] { StageType.SpeedRush, StageType.Survival, StageType.Hybrid, StageType.Boss },
                stages.Select(s => s.type));
            foreach (var stage in stages)
            {
                Assert.AreEqual(stage.type == StageType.SpeedRush, stage.hasTimer, stage.type.ToString());
                Assert.AreEqual(stage.type == StageType.Boss, stage.hasBoss, stage.type.ToString());
            }
        }

        [Test]
        public void Buffs_CoverEveryEffect_SoloPoolHasFive()
        {
            var buffs = LoadAll<RoguelikeBuff>("Assets/_Project/Data/Buffs");
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(BuffEffect)).Cast<BuffEffect>(), buffs.Select(b => b.effect));
            Assert.AreEqual(5, buffs.Count(b => b.soloAllowed));
            Assert.IsFalse(buffs.Single(b => b.effect == BuffEffect.RopeRange).soloAllowed, "dây chỉ có ở Co-op");
        }

        [Test]
        public void RealBuffPool_Solo_NeverOffersRopeRange_CoopCan()
        {
            var buffs = LoadAll<RoguelikeBuff>("Assets/_Project/Data/Buffs").ToList();
            var rules = BuffRules.FromBalance(Balance);
            var coopSeen = false;
            for (var seed = 0; seed < 200; seed++)
            {
                var solo = BuffPool.Draw(buffs, new RunBuffs(rules), BuffMode.Solo, 3, new SeededRandom(seed));
                Assert.IsFalse(solo.Any(b => b.effect == BuffEffect.RopeRange), $"seed {seed}");
                coopSeen |= BuffPool.Draw(buffs, new RunBuffs(rules), BuffMode.Coop, 3, new SeededRandom(seed))
                    .Any(b => b.effect == BuffEffect.RopeRange);
            }
            Assert.IsTrue(coopSeen);
        }

        [Test]
        public void AllLocalizationKeys_ExistInViAndEn()
        {
            var table = Strings;
            var keys = new System.Collections.Generic.List<string>();
            keys.AddRange(LoadAll<StageConfig>("Assets/_Project/Data/Stages").Select(s => s.nameKey));
            keys.AddRange(LoadAll<BiomeConfig>("Assets/_Project/Data/Biomes").Select(b => b.nameKey));
            keys.AddRange(LoadAll<BossDefinition>("Assets/_Project/Data/Bosses").Select(b => b.nameKey));
            foreach (var buff in LoadAll<RoguelikeBuff>("Assets/_Project/Data/Buffs"))
            {
                keys.Add(buff.nameKey);
                keys.Add(buff.descriptionKey);
            }
            keys.Add("hud.stage");

            foreach (var key in keys)
            {
                Assert.IsTrue(table.TryGet("vi", key, out _), $"thiếu vi: {key}");
                Assert.IsTrue(table.TryGet("en", key, out _), $"thiếu en: {key}");
            }
        }

        [Test]
        public void GameBalanceAsset_Phase2Values_AreConsistent()
        {
            var balance = Balance;
            Assert.AreEqual(balance.levelWidth, balance.chunkWidthCells + 2);
            Assert.Less(balance.maxPlatformGap, balance.maxLaunchHeight);
            Assert.AreEqual(2.5f, balance.roguelikeFruitMagnetRadius, "#44");
            Assert.AreEqual(1f, balance.roguelikeLaunchHeightBonus, "#42");
            Assert.AreEqual(3, balance.bosses.Length);
            Assert.AreEqual(4, balance.hazardSplits.Length);
            foreach (var stage in balance.stages) Assert.AreEqual(100f, stage.RateSum, 0.001f, stage.type.ToString());
        }
    }
}
