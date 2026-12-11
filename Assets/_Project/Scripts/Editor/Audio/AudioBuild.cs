using System;
using System.IO;
using Poinpy.Core;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Audio
{
    /// <summary>
    /// Menu <c>Poinpy/Audio/…</c>: sinh âm thanh placeholder, dựng mixer, dựng bảng <see cref="AudioLibrary"/>, tạo <see cref="FeelConfig"/>.
    /// Batchmode: <c>-executeMethod Poinpy.Editor.Audio.AudioBuild.BuildAllBatch</c>.
    /// </summary>
    public static class AudioBuild
    {
        [MenuItem("Poinpy/Audio/Build All Audio", priority = 40)]
        private static void Menu() => BuildAllBatch();

        [MenuItem("Poinpy/Audio/Generate Placeholder Audio", priority = 41)]
        private static void MenuPlaceholders()
        {
            GeneratePlaceholders();
            AssetDatabase.Refresh();
        }

        [MenuItem("Poinpy/Audio/Build Audio Library", priority = 42)]
        private static void MenuLibrary()
        {
            var library = AudioLibraryBuilder.Build(AudioMixerBuilder.EnsureBuilt());
            Selection.activeObject = library;
        }

        [MenuItem("Poinpy/Build/Feel Config", priority = 43)]
        private static void MenuFeel() => Selection.activeObject = EnsureFeelConfig();

        public static void BuildAllBatch()
        {
            EnsureFeelConfig();
            GeneratePlaceholders();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var mixer = AudioMixerBuilder.EnsureBuilt();
            var library = AudioLibraryBuilder.Build(mixer);
            Debug.Log($"[Poinpy] Audio: {library.sfx.Length} SFX + {library.music.Length} nhạc, mixer {(mixer != null ? "OK" : "THIẾU")}.");
        }

        /// <summary>Tạo FeelConfig nếu thiếu (không ghi đè giá trị đã chỉnh).</summary>
        public static FeelConfig EnsureFeelConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<FeelConfig>(FeelConfig.AssetPath);
            if (config != null) return config;
            Directory.CreateDirectory("Assets/_Project/Data/Resources");
            config = ScriptableObject.CreateInstance<FeelConfig>();
            AssetDatabase.CreateAsset(config, FeelConfig.AssetPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        /// <summary>Ghi WAV placeholder cho mọi SfxId / MusicId vào Audio/Placeholder/ (chỉ ghi khi nội dung đổi → không reimport thừa).</summary>
        public static void GeneratePlaceholders()
        {
            Directory.CreateDirectory(AudioPaths.Placeholder);
            Directory.CreateDirectory(AudioPaths.SfxDir);
            Directory.CreateDirectory(AudioPaths.MusicDir);
            foreach (var id in SfxCatalog.All)
                WriteIfChanged(AudioPaths.PlaceholderSfx(id), PlaceholderSynth.ToWav16(PlaceholderSynth.RenderSfx(id), PlaceholderSynth.SfxRate));
            foreach (MusicId id in Enum.GetValues(typeof(MusicId)))
            {
                if (id == MusicId.None) continue;
                WriteIfChanged(AudioPaths.PlaceholderMusic(id), PlaceholderSynth.ToWav16(PlaceholderSynth.RenderMusic(id), PlaceholderSynth.MusicRate));
            }
        }

        private static void WriteIfChanged(string path, byte[] bytes)
        {
            if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes)) return;
            File.WriteAllBytes(path, bytes);
        }
    }
}
