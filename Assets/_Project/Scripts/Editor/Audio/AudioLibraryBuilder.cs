using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Poinpy.Core;
using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Audio
{
    /// <summary>
    /// Dựng / cập nhật <c>Data/Resources/AudioLibrary.asset</c>: mỗi <see cref="SfxId"/> / <see cref="MusicId"/> một dòng.
    /// Ưu tiên clip: (1) clip người dùng đã kéo vào bảng (không phải placeholder) giữ nguyên; (2) file thật
    /// <c>Audio/Sfx/SFX_&lt;Id&gt;*.wav|ogg|mp3</c> (<c>Audio/Music/MUSIC_&lt;Id&gt;*</c>); (3) placeholder tự sinh.
    /// Dòng đã có giữ nguyên âm lượng/pitch/cooldown người dùng chỉnh; chỉ dòng mới lấy mặc định ở <see cref="Defaults"/>.
    /// </summary>
    public static class AudioLibraryBuilder
    {
        private static readonly string[] Extensions = { ".wav", ".ogg", ".mp3" };

        public static AudioLibrary Build(UnityEngine.Audio.AudioMixer mixer)
        {
            Directory.CreateDirectory("Assets/_Project/Data/Resources");
            var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibrary.AssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(library, AudioLibrary.AssetPath);
            }

            library.mixer = mixer;
            library.sfx = SfxId_All().Select(id => BuildSfx(library, id)).ToArray();
            library.music = Enum.GetValues(typeof(MusicId)).Cast<MusicId>().Where(id => id != MusicId.None)
                .Select(id => BuildMusic(library, id)).ToArray();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            return library;
        }

        private static IEnumerable<SfxId> SfxId_All() => SfxCatalog.All;

        private static SfxEntry BuildSfx(AudioLibrary library, SfxId id)
        {
            var entry = library.FindSfx(id);
            if (entry == null)
            {
                var d = Defaults(id);
                entry = new SfxEntry { id = id, volume = d.Volume, pitchJitter = d.Jitter, cooldown = d.Cooldown, maxVoices = d.MaxVoices };
            }
            var existing = (entry.clips ?? new AudioClip[0]).Where(c => c != null).Select(AssetDatabase.GetAssetPath).ToList();
            var real = FindFiles(AudioPaths.SfxDir, AudioPaths.SfxPrefix(id));
            var chosen = ChooseClipPaths(existing, real, AudioPaths.PlaceholderSfx(id));
            entry.clips = chosen.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c != null).ToArray();
            return entry;
        }

        private static MusicEntry BuildMusic(AudioLibrary library, MusicId id)
        {
            var entry = library.FindMusic(id);
            if (entry == null)
            {
                var d = MusicDefaults(id);
                entry = new MusicEntry { id = id, volume = d.Volume, loop = d.Loop };
            }
            var existing = entry.clip != null ? new List<string> { AssetDatabase.GetAssetPath(entry.clip) } : new List<string>();
            var real = FindFiles(AudioPaths.MusicDir, AudioPaths.MusicPrefix(id));
            var chosen = ChooseClipPaths(existing, real, AudioPaths.PlaceholderMusic(id));
            entry.clip = chosen.Count > 0 ? AssetDatabase.LoadAssetAtPath<AudioClip>(chosen[0]) : null;
            return entry;
        }

        /// <summary>Thuần: clip người dùng tự gán (không phải placeholder) &gt; file thật theo tên &gt; placeholder.</summary>
        public static List<string> ChooseClipPaths(IReadOnlyList<string> existing, IReadOnlyList<string> real, string placeholder)
        {
            var custom = existing.Where(p => !string.IsNullOrEmpty(p) && !AudioPaths.IsPlaceholder(p)).ToList();
            if (custom.Count > 0) return custom;
            if (real.Count > 0) return real.ToList();
            return new List<string> { placeholder };
        }

        private static List<string> FindFiles(string dir, string prefix)
        {
            if (!Directory.Exists(dir)) return new List<string>();
            return Directory.GetFiles(dir)
                .Where(f => Extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .Where(f => Path.GetFileName(f).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .Select(f => f.Replace('\\', '/'))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public readonly struct SfxDefaults
        {
            public readonly float Volume;
            public readonly float Jitter;
            public readonly float Cooldown;
            public readonly int MaxVoices;

            public SfxDefaults(float volume, float jitter, float cooldown, int maxVoices)
            {
                Volume = volume;
                Jitter = jitter;
                Cooldown = cooldown;
                MaxVoices = maxVoices;
            }
        }

        /// <summary>Mặc định cho dòng mới: âm lượng cân theo loại tiếng, cooldown chống dồn (coin 0.03s…), giới hạn tiếng đồng thời.</summary>
        public static SfxDefaults Defaults(SfxId id)
        {
            switch (id)
            {
                case SfxId.UiClick: return new SfxDefaults(0.8f, 0.03f, 0.03f, 2);
                case SfxId.PopupOpen:
                case SfxId.PopupClose: return new SfxDefaults(0.7f, 0.03f, 0.05f, 2);
                case SfxId.AimStart: return new SfxDefaults(0.6f, 0.02f, 0.10f, 1);
                case SfxId.Launch:
                case SfxId.LaunchAir: return new SfxDefaults(0.8f, 0.05f, 0.05f, 2);
                case SfxId.Land: return new SfxDefaults(0.8f, 0.05f, 0.08f, 2);
                case SfxId.DiveStart: return new SfxDefaults(0.8f, 0.04f, 0.10f, 1);
                case SfxId.WallBounce: return new SfxDefaults(0.7f, 0.06f, 0.05f, 2);
                case SfxId.Stomp: return new SfxDefaults(0.9f, 0.05f, 0.05f, 2);
                case SfxId.FruitCollect: return new SfxDefaults(0.7f, 0f, 0.03f, 3); // pitch do combo, không jitter thêm
                case SfxId.CoinPickup: return new SfxDefaults(0.6f, 0.05f, 0.03f, 4);
                case SfxId.ComboUp: return new SfxDefaults(0.8f, 0f, 0.20f, 1);
                case SfxId.ShieldBreak: return new SfxDefaults(0.9f, 0.03f, 0.10f, 1);
                case SfxId.Checkpoint: return new SfxDefaults(0.8f, 0f, 0.30f, 1);
                case SfxId.PlayerHit: return new SfxDefaults(1f, 0.02f, 0.20f, 1);
                case SfxId.PlayerFall: return new SfxDefaults(0.9f, 0.02f, 0.20f, 1);
                case SfxId.TimeUp: return new SfxDefaults(1f, 0f, 0.50f, 1);
                case SfxId.Revive: return new SfxDefaults(0.9f, 0f, 0.30f, 1);
                case SfxId.BuffPick: return new SfxDefaults(0.9f, 0f, 0.10f, 1);
                case SfxId.Portal: return new SfxDefaults(0.9f, 0f, 0.30f, 1);
                case SfxId.TimerTick: return new SfxDefaults(0.7f, 0f, 0.50f, 1);
                case SfxId.TimerTickUrgent: return new SfxDefaults(0.9f, 0f, 0.30f, 1);
                case SfxId.SliderSample: return new SfxDefaults(0.7f, 0f, 0.10f, 1);
                case SfxId.PurchaseSuccess:
                case SfxId.NotEnoughCoins: return new SfxDefaults(0.8f, 0f, 0.15f, 1);
                default: return new SfxDefaults(0.9f, 0f, 0.05f, 1); // Gacha*
            }
        }

        public static (float Volume, bool Loop) MusicDefaults(MusicId id)
        {
            switch (id)
            {
                case MusicId.WinJingle:
                case MusicId.LoseJingle: return (0.8f, false);
                case MusicId.Gameplay: return (0.55f, true);
                default: return (0.6f, true);
            }
        }
    }
}
