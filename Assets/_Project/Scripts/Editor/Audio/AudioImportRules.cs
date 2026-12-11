using System;
using System.IO;

namespace Poinpy.Editor.Audio
{
    /// <summary>Thông số import cho file âm thanh dưới Assets/_Project/Audio.</summary>
    public readonly struct AudioImportSettings
    {
        public readonly bool IsMusic;
        public readonly bool ForceToMono;
        public readonly bool Streaming;
        public readonly float Quality;

        public AudioImportSettings(bool isMusic, bool forceToMono, bool streaming, float quality)
        {
            IsMusic = isMusic;
            ForceToMono = forceToMono;
            Streaming = streaming;
            Quality = quality;
        }
    }

    /// <summary>
    /// Quy tắc import: SFX = mono, Decompress On Load, Vorbis; Music = Streaming, Vorbis q≈0.6.
    /// Nhạc nhận diện theo thư mục <c>Audio/Music/</c> hoặc tên file <c>MUSIC_*</c>.
    /// </summary>
    public static class AudioImportRules
    {
        public const float MusicQuality = 0.6f;
        public const float SfxQuality = 0.7f;

        public static bool IsMusic(string assetPath)
        {
            var normalized = assetPath.Replace('\\', '/');
            if (normalized.IndexOf("/Audio/Music/", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return Path.GetFileName(normalized).StartsWith("MUSIC_", StringComparison.OrdinalIgnoreCase);
        }

        public static bool AppliesTo(string assetPath) =>
            AudioPaths.IsAudioFile(assetPath)
            && assetPath.Replace('\\', '/').StartsWith(AudioPaths.Root + "/", StringComparison.OrdinalIgnoreCase);

        public static AudioImportSettings Resolve(string assetPath) =>
            IsMusic(assetPath)
                ? new AudioImportSettings(true, false, true, MusicQuality)
                : new AudioImportSettings(false, true, false, SfxQuality);
    }
}
