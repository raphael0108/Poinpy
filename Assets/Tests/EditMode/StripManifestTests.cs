using System.IO;
using System.Linq;
using NUnit.Framework;
using Poinpy.Editor.Art;
using UnityEngine;

namespace Poinpy.Tests
{
    public class StripManifestTests
    {
        private const string Sample =
            "﻿file,frames,cell_w,cell_h,strip_w,strip_h,pivot,fps,loop,ppu\r\n" +
            "Player/Classic_Cat/PLR_Classic_Cat_Idle_Strip_4f_144px.png,4,144,144,576,144,Bottom Center,6,loop,76\r\n" +
            "UI_Buttons/States/BTN_01_States_Strip_4f_112px.png,4,112,112,448,112,Center,-,once,100\r\n";

        [Test]
        public void ParseStrips_ReadsAllColumns()
        {
            var list = StripManifest.ParseStrips(Sample, ArtPaths.StripsRoot);
            Assert.AreEqual(2, list.Count);

            var idle = list[0];
            Assert.AreEqual("Assets/Art/Poinpy/Animation_Strips/Player/Classic_Cat/PLR_Classic_Cat_Idle_Strip_4f_144px.png", idle.AssetPath);
            Assert.AreEqual(4, idle.Frames);
            Assert.AreEqual(144, idle.CellWidth);
            Assert.AreEqual(144, idle.CellHeight);
            Assert.AreEqual(4, idle.Columns);
            Assert.AreEqual(SpriteAlignment.BottomCenter, idle.Alignment);
            Assert.AreEqual(6f, idle.Fps);
            Assert.IsTrue(idle.Loop);
            Assert.AreEqual(76f, idle.PixelsPerUnit);
            Assert.IsTrue(idle.HasClip);
        }

        [Test]
        public void ParseStrips_DashFps_HasNoClip()
        {
            var button = StripManifest.ParseStrips(Sample, ArtPaths.StripsRoot)[1];
            Assert.IsNull(button.Fps);
            Assert.IsFalse(button.HasClip);
            Assert.IsFalse(button.Loop);
        }

        [Test]
        public void ParseTutorial_MatchesFileByPrefix()
        {
            const string csv = "asset,frames,cell_px,fps,loop,pivot\nTUT_Tap,6,96,8,true,Center\nTUT_Missing,4,64,6,true,Center\n";
            var files = new[] { "Assets/Art/Poinpy/Tutorial/Animations/Hand/TUT_Tap_Strip_6f_96px.png" };

            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("TUT_Missing"));
            var list = StripManifest.ParseTutorial(csv, files);

            Assert.AreEqual(1, list.Count);
            Assert.AreEqual(files[0], list[0].AssetPath);
            Assert.AreEqual(6, list[0].Columns);
            Assert.AreEqual(96, list[0].CellHeight);
            Assert.AreEqual(8f, list[0].Fps);
            Assert.IsTrue(list[0].Loop);
            Assert.IsNull(list[0].PixelsPerUnit);
        }

        [Test]
        public void RealManifest_IsConsistentWithFiles()
        {
            var csv = ArtPaths.ReadIfExists(ArtPaths.StripsManifest) ?? ArtPaths.ReadIfExists(ArtPaths.StripsManifestFallback);
            Assert.IsNotNull(csv, "Thiếu Strips_Manifest.csv");

            var list = StripManifest.ParseStrips(csv, ArtPaths.StripsRoot);
            Assert.AreEqual(204, list.Count);
            foreach (var s in list)
            {
                Assert.IsTrue(File.Exists(s.AssetPath), $"Manifest trỏ tới file không tồn tại: {s.AssetPath}");
                Assert.Greater(s.Frames, 0, s.AssetPath);
                Assert.GreaterOrEqual(s.Columns * s.Rows, s.Frames, s.AssetPath);
            }

            // 8 skin × 16 dải player, 8 quái × 5, 3 boss × 6.
            Assert.AreEqual(128, list.Count(s => s.AssetPath.Contains("/Animation_Strips/Player/")));
            Assert.AreEqual(40, list.Count(s => s.AssetPath.Contains("/Animation_Strips/Enemies/")));
            Assert.AreEqual(18, list.Count(s => s.AssetPath.Contains("/Animation_Strips/Bosses/")));
        }

        [Test]
        public void RealManifest_LoadAll_IncludesTutorialStrips()
        {
            var all = StripManifest.LoadAll();
            Assert.AreEqual(5, all.Count(s => s.AssetPath.StartsWith(ArtPaths.TutorialStripsRoot)));
        }

        [Test]
        public void Csv_HandlesQuotedCells()
        {
            var rows = CsvReader.Parse("a,\"b,c\",\"d \"\"e\"\"\"\n\n1,2,3");
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("b,c", rows[0][1]);
            Assert.AreEqual("d \"e\"", rows[0][2]);
            Assert.AreEqual("\"x,y\"", CsvReader.Escape("x,y"));
        }
    }
}
