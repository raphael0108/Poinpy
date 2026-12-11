using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Poinpy.Core;
using Poinpy.Editor.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Poinpy.Tests
{
    /// <summary>Bộ tổng hợp placeholder, quy tắc import, và asset do menu Poinpy/Audio/Build All Audio dựng.</summary>
    public class AudioAssetTests
    {
        [Test]
        public void Placeholder_EverySfx_IsShortAudibleAndFinite()
        {
            foreach (var id in SfxCatalog.All)
            {
                var samples = PlaceholderSynth.RenderSfx(id);
                var seconds = (float)samples.Length / PlaceholderSynth.SfxRate;
                Assert.Greater(seconds, 0.02f, id.ToString());
                Assert.Less(seconds, 2f, id + " quá dài");
                var peak = 0f;
                foreach (var s in samples)
                {
                    Assert.IsFalse(float.IsNaN(s) || float.IsInfinity(s), id.ToString());
                    peak = Mathf.Max(peak, Mathf.Abs(s));
                }
                Assert.Greater(peak, 0.3f, id + " gần như im lặng");
                Assert.LessOrEqual(peak, 0.91f, id + " vỡ tiếng");
            }
        }

        [Test]
        public void Placeholder_SfxAreDeterministic()
        {
            Assert.AreEqual(PlaceholderSynth.RenderSfx(SfxId.Land), PlaceholderSynth.RenderSfx(SfxId.Land));
        }

        [Test]
        public void Placeholder_Music_LoopsAreBarAlignedAndJinglesShort()
        {
            foreach (MusicId id in Enum.GetValues(typeof(MusicId)))
            {
                if (id == MusicId.None) continue;
                var seconds = (float)PlaceholderSynth.RenderMusic(id).Length / PlaceholderSynth.MusicRate;
                var loop = AudioLibraryBuilder.MusicDefaults(id).Loop;
                if (loop) Assert.That(seconds, Is.InRange(5f, 16f), id.ToString());
                else Assert.That(seconds, Is.InRange(0.8f, 4f), id.ToString());
            }
        }

        [Test]
        public void Wav_HasValidPcmHeader()
        {
            var bytes = PlaceholderSynth.ToWav16(new float[100], 22050);
            Assert.AreEqual(44 + 200, bytes.Length);
            Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.AreEqual("WAVE", System.Text.Encoding.ASCII.GetString(bytes, 8, 4));
            Assert.AreEqual(22050, BitConverter.ToInt32(bytes, 24));
            Assert.AreEqual(16, BitConverter.ToInt16(bytes, 34));
            Assert.AreEqual(200, BitConverter.ToInt32(bytes, 40));
        }

        [TestCase("Assets/_Project/Audio/Placeholder/MUSIC_Hub.wav", true)]
        [TestCase("Assets/_Project/Audio/Music/theme.ogg", true)]
        [TestCase("Assets/_Project/Audio/Sfx/SFX_UiClick.wav", false)]
        [TestCase("Assets/_Project/Audio/Placeholder/SFX_Land.wav", false)]
        public void ImportRules_MusicVsSfx(string path, bool music)
        {
            var s = AudioImportRules.Resolve(path);
            Assert.AreEqual(music, s.IsMusic);
            Assert.AreEqual(music, s.Streaming, "nhạc = Streaming, SFX = Decompress On Load");
            Assert.AreEqual(!music, s.ForceToMono, "SFX mono");
            if (music) Assert.AreEqual(0.6f, s.Quality, 0.0001f);
        }

        [Test]
        public void ImportRules_OnlyAppliesToAudioUnderAudioRoot()
        {
            Assert.IsTrue(AudioImportRules.AppliesTo("Assets/_Project/Audio/Sfx/a.wav"));
            Assert.IsFalse(AudioImportRules.AppliesTo("Assets/Art/a.wav"));
            Assert.IsFalse(AudioImportRules.AppliesTo("Assets/_Project/Audio/readme.txt"));
        }

        [Test]
        public void ChooseClipPaths_CustomBeatsRealBeatsPlaceholder()
        {
            var ph = AudioPaths.PlaceholderSfx(SfxId.UiClick);
            var real = new List<string> { "Assets/_Project/Audio/Sfx/SFX_UiClick_a.wav" };
            var custom = new List<string> { "Assets/Kenney/click.ogg" };

            Assert.AreEqual(custom, AudioLibraryBuilder.ChooseClipPaths(custom, real, ph), "kéo thả của người dùng giữ nguyên");
            Assert.AreEqual(real, AudioLibraryBuilder.ChooseClipPaths(new List<string> { ph }, real, ph), "file thật thắng placeholder");
            Assert.AreEqual(new List<string> { ph }, AudioLibraryBuilder.ChooseClipPaths(new List<string>(), new List<string>(), ph));
            Assert.AreEqual(new List<string> { ph }, AudioLibraryBuilder.ChooseClipPaths(new List<string> { ph }, new List<string>(), ph));
        }

        [Test]
        public void SfxDefaults_CoinHasShortCooldown_EveryIdHasSaneValues()
        {
            Assert.AreEqual(0.03f, AudioLibraryBuilder.Defaults(SfxId.CoinPickup).Cooldown, 0.0001f);
            foreach (var id in SfxCatalog.All)
            {
                var d = AudioLibraryBuilder.Defaults(id);
                Assert.That(d.Volume, Is.InRange(0.1f, 1f), id.ToString());
                Assert.That(d.Jitter, Is.InRange(0f, 0.1f), id.ToString());
                Assert.GreaterOrEqual(d.MaxVoices, 1, id.ToString());
            }
        }

        // ---------- Asset đã dựng (Poinpy/Audio/Build All Audio) ----------

        [Test]
        public void AudioLibraryAsset_HasEveryIdWithAClip()
        {
            var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibrary.AssetPath);
            Assert.IsNotNull(library, "Chạy menu Poinpy/Audio/Build All Audio");
            foreach (var id in SfxCatalog.All)
            {
                var entry = library.FindSfx(id);
                Assert.IsNotNull(entry, id.ToString());
                Assert.IsTrue(entry.HasClip, $"SFX {id} chưa có clip");
            }
            foreach (MusicId id in Enum.GetValues(typeof(MusicId)))
            {
                if (id == MusicId.None) continue;
                var entry = library.FindMusic(id);
                Assert.IsNotNull(entry, id.ToString());
                Assert.IsNotNull(entry.clip, $"Nhạc {id} chưa có clip");
            }
        }

        [Test]
        public void AudioLibraryAsset_DoesNotRepeatIds()
        {
            var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibrary.AssetPath);
            var seen = new HashSet<SfxId>();
            foreach (var e in library.sfx) Assert.IsTrue(seen.Add(e.id), "trùng " + e.id);
        }

        [Test]
        public void Mixer_HasMusicAndSfxGroups_WithExposedVolumes()
        {
            var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibrary.AssetPath);
            Assert.IsNotNull(library.mixer, "bảng chưa gán mixer");
            Assert.IsTrue(AudioMixerBuilder.IsComplete(library.mixer));
            Assert.IsTrue(library.mixer.GetFloat(AudioManager.MusicParam, out var music));
            Assert.AreEqual(0f, music, 0.01f, "mặc định 0 dB");
        }

        [Test]
        public void FeelConfigAsset_Exists()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<FeelConfig>(FeelConfig.AssetPath), "Chạy Poinpy/Audio/Build All Audio hoặc Poinpy/Build/Feel Config");
        }

        [Test]
        public void PlaceholderFiles_ExistForEveryId()
        {
            foreach (var id in SfxCatalog.All) Assert.IsTrue(File.Exists(AudioPaths.PlaceholderSfx(id)), id.ToString());
            foreach (MusicId id in Enum.GetValues(typeof(MusicId)))
                if (id != MusicId.None) Assert.IsTrue(File.Exists(AudioPaths.PlaceholderMusic(id)), id.ToString());
        }
    }
}
