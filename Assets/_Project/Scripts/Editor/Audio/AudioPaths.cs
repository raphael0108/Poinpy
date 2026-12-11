using System;
using Poinpy.Core;

namespace Poinpy.Editor.Audio
{
    public static class AudioPaths
    {
        public const string Root = "Assets/_Project/Audio";
        public const string Placeholder = Root + "/Placeholder";
        public const string SfxDir = Root + "/Sfx";
        public const string MusicDir = Root + "/Music";
        public const string MixerPath = Root + "/Poinpy.mixer";

        public static string PlaceholderSfx(SfxId id) => $"{Placeholder}/SFX_{id}.wav";

        public static string PlaceholderMusic(MusicId id) => $"{Placeholder}/MUSIC_{id}.wav";

        public static string SfxPrefix(SfxId id) => $"SFX_{id}";

        public static string MusicPrefix(MusicId id) => $"MUSIC_{id}";

        public static bool IsPlaceholder(string assetPath) =>
            assetPath != null && assetPath.Replace('\\', '/').StartsWith(Placeholder + "/", StringComparison.OrdinalIgnoreCase);

        public static bool IsAudioFile(string assetPath)
        {
            if (assetPath == null) return false;
            return assetPath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)
                   || assetPath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)
                   || assetPath.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase);
        }
    }
}
