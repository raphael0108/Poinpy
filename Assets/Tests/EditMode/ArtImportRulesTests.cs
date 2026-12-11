using NUnit.Framework;
using Poinpy.Editor.Art;
using UnityEngine;

namespace Poinpy.Tests
{
    /// <summary>Kiểm tra quy tắc import theo thư mục (ArtImportRules.csv thật + manifest thật) khớp quy ước.</summary>
    public class ArtImportRulesTests
    {
        private ArtImportRules rules;

        [OneTimeSetUp]
        public void Load() => rules = ArtImportRules.Load();

        [TestCase("Player_Animations/Skins/Classic_Cat/Frames/PLR_Classic_Cat_Idle_F00.png", 76f, SpriteAlignment.BottomCenter)]
        [TestCase("Player_Animations/Coop_Rope/COOP_Rope_Poinpy.png", 92f, SpriteAlignment.Center)]
        [TestCase("Player_Animations/Cards/Card_01_Classic_Cat.png", 100f, SpriteAlignment.Center)]
        [TestCase("Enemies/Slime/Frames/x.png", 38f, SpriteAlignment.BottomCenter)]
        [TestCase("Bosses/King_Slime/Frames/x.png", 38f, SpriteAlignment.BottomCenter)]
        [TestCase("Portals/PORTAL_01.png", 38f, SpriteAlignment.BottomCenter)]
        [TestCase("Tiles_Environment/Props/x.png", 38f, SpriteAlignment.BottomCenter)]
        [TestCase("Items_Fruits/ITM_R1_C1.png", 38f, SpriteAlignment.Center)]
        [TestCase("VFX/InGame_Effects/VFX_InGame_01.png", 38f, SpriteAlignment.Center)]
        [TestCase("Tiles_Environment/Tiles_Original/x.png", 38f, SpriteAlignment.Center)]
        [TestCase("Tiles_Environment/Tiles_32x32/ENV_x.png", 32f, SpriteAlignment.Center)]
        [TestCase("HUD/Kit/HUD_Element_01.png", 100f, SpriteAlignment.Center)]
        [TestCase("Gacha_Shop/Kit/x.png", 100f, SpriteAlignment.Center)]
        [TestCase("Tutorial/UI/Hub/Tutorial_Hub_Panel.png", 100f, SpriteAlignment.Center)]
        [TestCase("Extra_v1/Effects/x.png", 38f, SpriteAlignment.Center)]
        [TestCase("Extra_v1/Rarity_Cards/Card_Epic_Galaxy_Cat.png", 100f, SpriteAlignment.Center)]
        [TestCase("Extra_v1/Rope_Coop/Rope_Coop.png", 92f, SpriteAlignment.Center)]
        [TestCase("Extra_v1/UI_Icons/01_head_classic.png", 100f, SpriteAlignment.Center)]
        public void SingleSprites_FollowFolderRule(string relative, float ppu, SpriteAlignment alignment)
        {
            var s = rules.Resolve(ArtPaths.ArtRoot + "/" + relative);
            Assert.IsFalse(s.Multiple);
            Assert.AreEqual(ppu, s.PixelsPerUnit);
            Assert.AreEqual(alignment, s.Alignment);
        }

        [TestCase("UI_Buttons/Kit/UI_Button_02.png", FilterMode.Bilinear)]
        [TestCase("HUD/Kit/HUD_Element_07.png", FilterMode.Bilinear)]
        [TestCase("Extra_v1/UI_Icons/01_head_classic.png", FilterMode.Bilinear)]
        [TestCase("Items_Fruits/ITM_R1_C7.png", FilterMode.Bilinear)] // role UI_Icon_Ranking (vương miện)
        [TestCase("Gacha_Shop/Machine/GACHA_Machine_Idle.png", FilterMode.Point)] // pixel-art lớn: máy, thẻ → không mờ
        [TestCase("Gacha_Shop/Skin_Cards/GACHA_SkinCard_01_Classic_Cat.png", FilterMode.Point)]
        [TestCase("Gacha_Shop/Card_Back/GACHA_Card_Back_F00.png", FilterMode.Point)]
        [TestCase("Gacha_Shop/Reveal/Classic_Cat/x.png", FilterMode.Point)]
        [TestCase("Gacha_Shop/Shop_UI/GACHA_Shop_UI_01.png", FilterMode.Point)]
        [TestCase("Items_Fruits/ITM_R1_C1.png", FilterMode.Point)] // quả trong thế giới = pixel-art
        [TestCase("Enemies/Slime/Frames/x.png", FilterMode.Point)]
        [TestCase("Player_Animations/Skins/Classic_Cat/Frames/PLR_Classic_Cat_Idle_F00.png", FilterMode.Point)]
        [TestCase("Tiles_Environment/Tiles_32x32/ENV_x.png", FilterMode.Point)]
        public void FilterMode_BilinearForUiIcons_PointForWorldPixelArt(string relative, FilterMode expected)
        {
            Assert.AreEqual(expected, rules.Resolve(ArtPaths.ArtRoot + "/" + relative).Filter);
        }

        [Test]
        public void PlayerStrip_UsesManifestPpuAndPivot()
        {
            var s = rules.Resolve(ArtPaths.StripsRoot + "/Player/Classic_Cat/PLR_Classic_Cat_Idle_Strip_4f_144px.png");
            Assert.IsTrue(s.Multiple);
            Assert.AreEqual(76f, s.PixelsPerUnit);
            Assert.AreEqual(SpriteAlignment.BottomCenter, s.Alignment);
            Assert.IsNotNull(s.Strip);
            Assert.AreEqual(6f, s.Strip.Fps);
        }

        [Test]
        public void ShootFxStrip_UsesManifestCenterPivot()
        {
            var s = rules.Resolve(ArtPaths.StripsRoot + "/Player/Classic_Cat/PLR_Classic_Cat_ShootFX_Strip_4f_112px.png");
            Assert.AreEqual(38f, s.PixelsPerUnit);
            Assert.AreEqual(SpriteAlignment.Center, s.Alignment);
        }

        [Test]
        public void HudStrip_UsesManifestUiPpu()
        {
            var s = rules.Resolve(ArtPaths.StripsRoot + "/HUD/Coin/HUD_Coin_Spin_Strip_5f_48px.png");
            Assert.IsTrue(s.Multiple);
            Assert.AreEqual(100f, s.PixelsPerUnit);
        }

        [Test]
        public void TutorialStrip_UsesRulePpuAndManifestPivot()
        {
            var s = rules.Resolve(ArtPaths.TutorialStripsRoot + "/Hand/TUT_Drag_Strip_8f_96px.png");
            Assert.IsTrue(s.Multiple);
            Assert.AreEqual(100f, s.PixelsPerUnit);
            Assert.AreEqual(SpriteAlignment.Center, s.Alignment);
            Assert.AreEqual(8, s.Strip.Frames);
            Assert.AreEqual(10f, s.Strip.Fps);
        }

        [Test]
        public void LongestFolderPrefixWins()
        {
            Assert.AreEqual("Extra_v1/Portraits", rules.FindRule(ArtPaths.ArtRoot + "/Extra_v1/Portraits/a.png").Folder);
            Assert.AreEqual("Tutorial/Animations", rules.FindRule(ArtPaths.TutorialStripsRoot + "/Hand/a.png").Folder);
            Assert.AreEqual("Tutorial", rules.FindRule(ArtPaths.ArtRoot + "/Tutorial/UI/a.png").Folder);
        }

        [Test]
        public void EveryArtPng_HasRule()
        {
            foreach (var file in System.IO.Directory.GetFiles(ArtPaths.ArtRoot, "*.png", System.IO.SearchOption.AllDirectories))
                Assert.IsNotNull(rules.FindRule(file), $"Thiếu rule cho {file}");
        }

        [Test]
        public void EveryStripPng_IsInManifest()
        {
            foreach (var root in new[] { ArtPaths.StripsRoot, ArtPaths.TutorialStripsRoot })
            foreach (var file in System.IO.Directory.GetFiles(root, "*.png", System.IO.SearchOption.AllDirectories))
                Assert.IsTrue(rules.TryGetStrip(file, out _), $"Dải không có trong manifest: {file}");
        }
    }
}
