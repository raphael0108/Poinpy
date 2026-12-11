using UnityEngine;
using UnityEngine.Audio;

namespace Poinpy.Core
{
    /// <summary>
    /// Dịch vụ âm thanh toàn cục (singleton hợp lệ; sống trên GameObject Bootstrap, DontDestroyOnLoad).
    /// Nhạc: 2 nguồn crossfade. SFX: pool AudioSource, chống dồn (cooldown + giới hạn tiếng cùng id), pitch ngẫu nhiên nhẹ.
    /// Âm lượng: slider tuyến tính → dB qua <see cref="VolumeMath"/> → AudioMixer (MusicVol, SfxVol); 0 = −80 dB (tắt hẳn).
    /// Tạm dừng: nhạc hạ xuống <see cref="FeelConfig.pausedMusicFactor"/>, SFX gameplay dừng (UI + Stinger vẫn phát).
    /// Khởi tạo trong <c>Awake</c>: API gọi được ngay sau đó. Thiếu bảng/mixer thì im lặng, không lỗi.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public const string MusicParam = "MusicVol";
        public const string SfxParam = "SfxVol";
        public const string MusicGroupPath = "Master/Music";
        public const string SfxGroupPath = "Master/SFX";

        private struct Voice
        {
            public AudioSource Source;
            public SfxId Id;
            public SfxKind Kind;
            public float StartedAt;
        }

        private struct MusicChannel
        {
            public AudioSource Source;
            public float Fade;       // 0..1 hiện tại
            public float FadeTarget; // 0..1
            public float FadeSeconds;
            public float EntryVolume;
        }

        public static AudioManager Instance { get; private set; }

        private AudioLibrary library;
        private FeelConfig feel;
        private Voice[] voices;
        private MusicChannel[] channels;
        private int activeChannel;
        private readonly SfxThrottle throttle = new SfxThrottle();
        private AudioMixerGroup musicGroup;
        private AudioMixerGroup sfxGroup;
        private float duck = 1f;
        private float duckTarget = 1f;
        private bool paused;

        public float MusicVolume { get; private set; } = 1f;
        public float SfxVolume { get; private set; } = 1f;
        public MusicId CurrentMusic { get; private set; } = MusicId.None;
        public bool IsPaused => paused;
        public AudioMixer Mixer => library != null ? library.mixer : null;
        public int PoolSize => voices != null ? voices.Length : 0;

        /// <summary>Gắn lên <paramref name="host"/> (đã DontDestroyOnLoad): AudioManager + cầu nối sự kiện, áp âm lượng từ save.</summary>
        public static AudioManager Create(GameObject host, SaveSettings settings)
        {
            if (Instance != null) return Instance;
            var manager = host.AddComponent<AudioManager>(); // Awake chạy ngay
            host.AddComponent<AudioEventBridge>();
            if (settings != null) manager.SetVolumes(settings.musicVolume, settings.sfxVolume);
            return manager;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            feel = FeelConfig.Current;
            library = Resources.Load<AudioLibrary>(AudioLibrary.ResourceName);
            if (library == null)
                Debug.LogWarning("[AudioManager] Chưa có Resources/AudioLibrary – chạy menu Poinpy/Audio/Build All Audio. Game chạy không tiếng.");
            ResolveGroups();
            BuildPool();
            BuildMusicChannels();
            TimeScaleService.PausedChanged += OnPausedChanged;
            SetPaused(TimeScaleService.Paused);
        }

        private void Start() => ApplyMixer(); // SetFloat trong Awake có thể bị snapshot khởi tạo ghi đè → áp lại ở Start

        private void OnDestroy()
        {
            if (Instance != this) return;
            TimeScaleService.PausedChanged -= OnPausedChanged;
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void ResolveGroups()
        {
            var mixer = Mixer;
            if (mixer == null) return;
            var m = mixer.FindMatchingGroups(MusicGroupPath);
            var s = mixer.FindMatchingGroups(SfxGroupPath);
            if (m != null && m.Length > 0) musicGroup = m[0];
            if (s != null && s.Length > 0) sfxGroup = s[0];
        }

        private void BuildPool()
        {
            var size = Mathf.Max(1, feel.sfxPoolSize);
            voices = new Voice[size];
            for (var i = 0; i < size; i++)
            {
                var source = NewSource($"Sfx{i}", sfxGroup);
                voices[i] = new Voice { Source = source };
            }
        }

        private void BuildMusicChannels()
        {
            channels = new MusicChannel[2];
            for (var i = 0; i < channels.Length; i++)
                channels[i] = new MusicChannel { Source = NewSource($"Music{i}", musicGroup) };
        }

        private AudioSource NewSource(string childName, AudioMixerGroup group)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = group;
            return source;
        }

        // ---------- Âm lượng ----------

        /// <summary>Đặt âm lượng nhạc / SFX (tuyến tính 0..1) và áp vào mixer NGAY (nghe được khi đang kéo slider).</summary>
        public void SetVolumes(float music, float sfx)
        {
            MusicVolume = Mathf.Clamp01(music);
            SfxVolume = Mathf.Clamp01(sfx);
            ApplyMixer();
        }

        private void ApplyMixer()
        {
            var mixer = Mixer;
            if (mixer == null) return;
            mixer.SetFloat(MusicParam, VolumeMath.ToDecibels(MusicVolume));
            mixer.SetFloat(SfxParam, VolumeMath.ToDecibels(SfxVolume));
        }

        /// <summary>Không có mixer: nhân âm lượng tuyến tính trực tiếp lên nguồn.</summary>
        private float FallbackMusic => Mixer == null ? MusicVolume : 1f;

        private float FallbackSfx => Mixer == null ? SfxVolume : 1f;

        // ---------- Tạm dừng ----------

        private void OnPausedChanged(bool value) => SetPaused(value);

        public void SetPaused(bool value)
        {
            paused = value;
            duckTarget = value ? feel.pausedMusicFactor : 1f;
            if (!value) return;
            for (var i = 0; i < voices.Length; i++)
            {
                if (voices[i].Kind == SfxKind.Gameplay && voices[i].Source.isPlaying) voices[i].Source.Stop();
            }
        }

        // ---------- SFX ----------

        /// <summary>Phát SFX nếu có thể; null-safe khi chưa có AudioManager (test/Play thẳng scene).</summary>
        public static void Play(SfxId id, float pitchMultiplier = 1f)
        {
            if (Instance != null) Instance.PlaySfx(id, pitchMultiplier);
        }

        public bool PlaySfx(SfxId id, float pitchMultiplier = 1f)
        {
            if (library == null) return false;
            var kind = SfxCatalog.KindOf(id);
            if (paused && kind == SfxKind.Gameplay) return false;
            var entry = library.FindSfx(id);
            if (entry == null || !entry.HasClip) return false;

            var now = Time.unscaledTime;
            if (!throttle.TryPlay((int)id, now, entry.cooldown, entry.maxVoices, ActiveVoices(id))) return false;

            var clip = entry.Pick(Random.value);
            var slot = AcquireVoice(now);
            var source = voices[slot].Source;
            source.Stop();
            source.clip = clip;
            source.volume = entry.volume * FallbackSfx;
            source.pitch = Mathf.Max(0.1f, pitchMultiplier * (1f + Random.Range(-entry.pitchJitter, entry.pitchJitter)));
            source.loop = false;
            source.Play();
            voices[slot].Id = id;
            voices[slot].Kind = kind;
            voices[slot].StartedAt = now;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            sfxPlays[id] = (sfxPlays.TryGetValue(id, out var n) ? n : 0) + 1;
#endif
            return true;
        }

        public int ActiveVoices(SfxId id)
        {
            var count = 0;
            for (var i = 0; i < voices.Length; i++)
                if (voices[i].Source.isPlaying && voices[i].Id == id) count++;
            return count;
        }

        /// <summary>Nguồn rảnh; hết thì cướp nguồn phát lâu nhất.</summary>
        private int AcquireVoice(float now)
        {
            var oldest = 0;
            var oldestStart = float.MaxValue;
            for (var i = 0; i < voices.Length; i++)
            {
                if (!voices[i].Source.isPlaying) return i;
                if (voices[i].StartedAt < oldestStart)
                {
                    oldestStart = voices[i].StartedAt;
                    oldest = i;
                }
            }
            return oldest;
        }

        // ---------- Nhạc ----------

        /// <summary>Chuyển nhạc có crossfade. Cùng bản đang phát → bỏ qua (không đứt). <see cref="MusicId.None"/> = tắt dần.</summary>
        public void PlayMusic(MusicId id)
        {
            if (library == null) return;
            if (id == CurrentMusic && (id == MusicId.None || channels[activeChannel].FadeTarget > 0f)) return;

            var entry = id == MusicId.None ? null : library.FindMusic(id);
            var fadeSeconds = Mathf.Max(0.01f, feel.musicCrossfadeSeconds);

            // Kênh đang phát: tắt dần.
            channels[activeChannel].FadeTarget = 0f;
            channels[activeChannel].FadeSeconds = fadeSeconds;
            CurrentMusic = id;
            if (entry == null || entry.clip == null) return;

            // Kênh còn lại: vào bài mới.
            activeChannel = 1 - activeChannel;
            var channel = channels[activeChannel];
            channel.Source.Stop();
            channel.Source.clip = entry.clip;
            channel.Source.loop = entry.loop;
            channel.Fade = 0f;
            channel.FadeTarget = 1f;
            channel.FadeSeconds = entry.loop ? fadeSeconds : 0.05f; // jingle vào ngay
            channel.EntryVolume = entry.volume;
            channel.Source.volume = 0f;
            channel.Source.Play();
            channels[activeChannel] = channel;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            musicStarts[id] = (musicStarts.TryGetValue(id, out var n) ? n : 0) + 1;
#endif
        }

        public void StopMusic() => PlayMusic(MusicId.None);

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            duck = Mathf.MoveTowards(duck, duckTarget, dt / Mathf.Max(0.01f, feel.pauseDuckSeconds));
            for (var i = 0; i < channels.Length; i++)
            {
                var c = channels[i];
                if (c.Source == null) continue;
                if (!c.Source.isPlaying && c.FadeTarget <= 0f) continue;
                c.Fade = Mathf.MoveTowards(c.Fade, c.FadeTarget, dt / Mathf.Max(0.01f, c.FadeSeconds));
                c.Source.volume = c.Fade * c.EntryVolume * duck * FallbackMusic;
                if (c.FadeTarget <= 0f && c.Fade <= 0f) c.Source.Stop();
                channels[i] = c;
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Chỉ cho test: dB hiện tại của tham số mixer (null nếu thiếu mixer/tham số).</summary>
        public float? DebugGetMixerDb(string param) =>
            Mixer != null && Mixer.GetFloat(param, out var db) ? db : (float?)null;

        public float DebugMusicDuck => duck;

        private readonly System.Collections.Generic.Dictionary<SfxId, int> sfxPlays = new System.Collections.Generic.Dictionary<SfxId, int>();
        private readonly System.Collections.Generic.Dictionary<MusicId, int> musicStarts = new System.Collections.Generic.Dictionary<MusicId, int>();

        /// <summary>Chỉ cho test: số lần SFX <paramref name="id"/> đã thật sự phát (sau cooldown/giới hạn).</summary>
        public int DebugSfxPlays(SfxId id) => sfxPlays.TryGetValue(id, out var n) ? n : 0;

        /// <summary>Chỉ cho test: số lần bản nhạc <paramref name="id"/> được BẮT ĐẦU phát (đổi ải cùng bản = không tăng).</summary>
        public int DebugMusicStarts(MusicId id) => musicStarts.TryGetValue(id, out var n) ? n : 0;
#endif
    }
}
