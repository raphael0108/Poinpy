using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Art;
using UnityEngine;

namespace Poinpy.Tests
{
    public class StripSlicerTests
    {
        [Test]
        public void BuildRects_SingleRow_LeftToRight()
        {
            var strip = new StripEntry
            {
                AssetPath = "Assets/Art/Poinpy/Animation_Strips/Enemies/Slime/ENM_Slime_Idle_Strip_4f_64px.png",
                Frames = 4, CellWidth = 64, CellHeight = 64, Columns = 4,
            };

            var rects = StripSlicer.BuildRects(strip, SpriteAlignment.BottomCenter);

            Assert.AreEqual(4, rects.Length);
            for (var i = 0; i < 4; i++)
            {
                Assert.AreEqual(new Rect(i * 64, 0, 64, 64), rects[i].rect);
                Assert.AreEqual($"ENM_Slime_Idle_Strip_4f_64px_{i}", rects[i].name);
                Assert.AreEqual(SpriteAlignment.BottomCenter, rects[i].alignment);
                Assert.AreEqual(new Vector2(0.5f, 0f), rects[i].pivot);
            }
        }

        [Test]
        public void BuildRects_MultiRow_StartsTopLeft()
        {
            var strip = new StripEntry { AssetPath = "a/X_Strip_5f_10px.png", Frames = 5, CellWidth = 10, CellHeight = 10, Columns = 3 };
            var rects = StripSlicer.BuildRects(strip, SpriteAlignment.Center);

            Assert.AreEqual(20, strip.TextureHeight);
            Assert.AreEqual(new Rect(0, 10, 10, 10), rects[0].rect);
            Assert.AreEqual(new Rect(20, 10, 10, 10), rects[2].rect);
            Assert.AreEqual(new Rect(0, 0, 10, 10), rects[3].rect);
        }

        [Test]
        public void StableSpriteId_IsDeterministicAndUnique()
        {
            Assert.AreEqual(StripSlicer.StableSpriteId("A_0"), StripSlicer.StableSpriteId("A_0"));
            Assert.AreNotEqual(StripSlicer.StableSpriteId("A_0"), StripSlicer.StableSpriteId("A_1"));
            Assert.IsFalse(StripSlicer.StableSpriteId("A_0").Empty());
        }

        [TestCase("PLR_Classic_Cat_Idle_Strip_4f_144px", "PLR_Classic_Cat_Idle", "Idle")]
        [TestCase("PLR_Classic_Cat_ShootFX_Strip_4f_112px", "PLR_Classic_Cat_ShootFX", "ShootFX")]
        [TestCase("BOSS_King_Slime_Telegraph_Strip_4f_224px", "BOSS_King_Slime_Telegraph", "Telegraph")]
        public void ClipAndActionNames(string file, string clip, string action)
        {
            Assert.AreEqual(clip, AnimationGenerator.ClipName(file));
            Assert.AreEqual(action, AnimationGenerator.ActionName(clip));
        }

        [Test]
        public void StripRelativeDir_ForStripsAndTutorial()
        {
            Assert.AreEqual("Player/Classic_Cat", AnimationGenerator.StripRelativeDir(ArtPaths.StripsRoot + "/Player/Classic_Cat/a.png"));
            Assert.AreEqual("Gacha_Shop", AnimationGenerator.StripRelativeDir(ArtPaths.StripsRoot + "/Gacha_Shop/a.png"));
            Assert.AreEqual("Tutorial/Hand", AnimationGenerator.StripRelativeDir(ArtPaths.TutorialStripsRoot + "/Hand/a.png"));
        }

        [Test]
        public void EveryAnimatorState_HasClipForEveryCharacter()
        {
            var strips = StripManifest.LoadAll();
            foreach (var group in AnimationGenerator.Groups)
            {
                var characters = System.IO.Directory.GetDirectories(ArtPaths.StripsRoot + "/" + group.Folder);
                Assert.IsNotEmpty(characters, group.Folder);
                foreach (var dir in characters)
                {
                    var character = System.IO.Path.GetFileName(dir);
                    foreach (var state in group.States)
                    {
                        var found = strips.Exists(s =>
                            s.HasClip
                            && AnimationGenerator.StripRelativeDir(s.AssetPath) == group.Folder + "/" + character
                            && AnimationGenerator.ActionName(AnimationGenerator.ClipName(s.FileName)) == state.Action);
                        Assert.IsTrue(found, $"{group.Folder}/{character} thiếu clip {state.Action} cho state {state.State}");
                    }
                }
            }
        }

        [Test]
        public void SceneBuildOrder_IsBootHubGameTutorial()
        {
            CollectionAssert.AreEqual(new[] { SceneId.Boot, SceneId.Hub, SceneId.Game, SceneId.Tutorial }, SceneLoader.BuildOrder);
            for (var i = 0; i < SceneLoader.BuildOrder.Length; i++)
                Assert.AreEqual(i, (int)SceneLoader.BuildOrder[i]);
            Assert.AreEqual("Assets/_Project/Scenes/Hub.unity", SceneLoader.GetScenePath(SceneId.Hub));
        }

        [Test]
        public void PixelFont_DrawsInsideBuffer()
        {
            var pixels = new Color32[20 * 10];
            PixelFont.Draw(pixels, 20, 10, "A1_", 0, 9, 1, new Color32(255, 255, 255, 255));
            var lit = 0;
            foreach (var p in pixels) if (p.a > 0) lit++;
            Assert.Greater(lit, 0);
        }
    }
}
