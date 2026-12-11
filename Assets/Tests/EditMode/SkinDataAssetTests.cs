using System.Linq;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Meta;
using Poinpy.UI;
using UnityEditor;

namespace Poinpy.Tests
{
    /// <summary>8 SkinDefinition + SkinCatalog + RarityTheme do menu Poinpy/Build/Skin Data tạo.</summary>
    public class SkinDataAssetTests
    {
        private static GameBalance Balance => AssetDatabase.LoadAssetAtPath<GameBalance>(GameBalance.AssetPath);
        private static SkinCatalog Catalog => AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalog.AssetPath);

        [Test]
        public void Catalog_HasAllEightSkins_SortedByOrder_NoDuplicates()
        {
            Assert.IsNotNull(Catalog, "chạy menu Poinpy/Build/Skin Data");
            Assert.AreEqual(Balance.skinRarities.Length, Catalog.Count);
            Assert.AreEqual(8, Catalog.Count);
            var ids = Catalog.Skins.Select(s => s.skinId).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count(), "id trùng");
            var orders = Catalog.Skins.Select(s => s.order).ToList();
            CollectionAssert.AreEqual(orders.OrderBy(o => o).ToList(), orders);
            foreach (var entry in Balance.skinRarities)
                Assert.IsTrue(Catalog.Contains(entry.skinId), $"catalog thiếu {entry.skinId}");
            Assert.IsNotNull(Catalog.Default(Balance));
        }

        [Test]
        public void EverySkin_RarityMatchesBalance_AndRefsAssigned()
        {
            foreach (var skin in Catalog.Skins)
            {
                Assert.IsTrue(Balance.TryGetSkinRarity(skin.skinId, out var expected), skin.skinId);
                Assert.AreEqual(expected, skin.rarity, $"{skin.skinId}: độ hiếm lệch GameBalance.skinRarities");
                Assert.AreEqual($"skin.{skin.skinId}.name", skin.nameKey);
                Assert.IsNotNull(skin.overrideController, $"{skin.skinId}: overrideController");
                Assert.IsNotNull(skin.poseSprite, $"{skin.skinId}: poseSprite");
                Assert.IsNotNull(skin.cardSprite, $"{skin.skinId}: cardSprite");
                Assert.Greater(skin.idleFrames.Length, 0, $"{skin.skinId}: idleFrames");
                Assert.IsTrue(skin.idleFrames.All(f => f != null), $"{skin.skinId}: idleFrames có null");
                Assert.AreEqual(10, skin.revealFrames.Length, $"{skin.skinId}: revealFrames");
                Assert.IsTrue(skin.revealFrames.All(f => f != null), $"{skin.skinId}: revealFrames có null");
                Assert.Greater(skin.idleFps, 0f);
                Assert.Greater(skin.revealFps, 0f);
            }
        }

        [Test]
        public void Rarities_OrderedCommonToLegendary()
        {
            var rarities = Catalog.Skins.Select(s => (int)s.rarity).ToList();
            CollectionAssert.AreEqual(rarities.OrderBy(r => r).ToList(), rarities);
        }

        [Test]
        public void RarityTheme_CoversFourRarities()
        {
            var theme = AssetDatabase.LoadAssetAtPath<RarityTheme>(RarityTheme.AssetPath);
            Assert.IsNotNull(theme, "chạy menu Poinpy/Build/Skin Data");
            foreach (Rarity r in System.Enum.GetValues(typeof(Rarity)))
            {
                var style = theme.Get(r);
                Assert.IsNotNull(style, r.ToString());
                Assert.IsNotEmpty(style.nameKey);
            }
            Assert.Less(theme.Get(Rarity.Common).glowAlpha, theme.Get(Rarity.Legendary).glowAlpha);
        }

        [Test]
        public void StringsCsv_HasSkinAndRarityKeysInBothLanguages()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>("Assets/_Project/Data/Resources/Localization/strings.csv");
            var table = LocalizationTable.Parse(asset.text);
            var keys = Catalog.Skins.Select(s => s.nameKey)
                .Concat(new[]
                {
                    "rarity.common", "rarity.rare", "rarity.epic", "rarity.legendary", "buff.skin.coin", "buff.skin.height",
                    "buff.skin.launch", "buff.skin.shield", "buff.skin.none", "wardrobe.equip_now", "gacha.rates_guarantee",
                });
            foreach (var key in keys)
                foreach (var lang in new[] { "vi", "en" })
                    Assert.IsTrue(table.TryGet(lang, key, out _), $"thiếu {key} ({lang})");
            table.TryGet("vi", "skin.Golden_King.name", out var vi);
            table.TryGet("en", "skin.Golden_King.name", out var en);
            Assert.AreEqual("Vua Vàng", vi);
            Assert.AreEqual("Golden King", en);
        }

        [Test]
        public void SeededRandom_ImplementsIRandom()
        {
            IRandom r = new SeededRandom(1);
            Assert.That(r.Value, Is.InRange(0f, 1f));
            Assert.That(r.Range(0, 4), Is.InRange(0, 3));
        }
    }
}
