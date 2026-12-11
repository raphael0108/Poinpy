using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Poinpy.Core
{
    [Serializable]
    public class SfxEntry
    {
        public SfxId id;
        [Tooltip("Kéo thả file thật vào đây. Nhiều clip = chọn ngẫu nhiên mỗi lần phát.")]
        public AudioClip[] clips = new AudioClip[0];
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Pitch ngẫu nhiên ±bấy nhiêu (0.05 = ±5%).")]
        [Range(0f, 0.5f)] public float pitchJitter = 0.04f;
        [Tooltip("Khoảng nghỉ tối thiểu giữa hai lần phát (giây, thời gian thật).")]
        public float cooldown;
        [Tooltip("Tối đa số tiếng cùng id phát đồng thời (0 = không giới hạn).")]
        public int maxVoices = 3;

        public bool HasClip
        {
            get
            {
                if (clips == null) return false;
                foreach (var clip in clips) if (clip != null) return true;
                return false;
            }
        }

        /// <summary>Chọn một clip hợp lệ (bỏ ô trống); <paramref name="roll01"/> ∈ [0,1).</summary>
        public AudioClip Pick(float roll01)
        {
            if (clips == null || clips.Length == 0) return null;
            var count = 0;
            foreach (var clip in clips) if (clip != null) count++;
            if (count == 0) return null;
            var target = Mathf.Min(count - 1, (int)(roll01 * count));
            foreach (var clip in clips)
            {
                if (clip == null) continue;
                if (target-- == 0) return clip;
            }
            return null;
        }
    }

    [Serializable]
    public class MusicEntry
    {
        public MusicId id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("Nhạc nền lặp; jingle thắng/thua không lặp.")]
        public bool loop = true;
    }

    /// <summary>
    /// Bảng ánh xạ tên âm → AudioClip + AudioMixer. Thay âm thanh thật: kéo file vào ô <c>clips</c>/<c>clip</c> của dòng tương ứng
    /// (không sửa code), hoặc đặt file <c>SFX_&lt;Id&gt;*.wav</c> vào Audio/Sfx/ rồi chạy menu <c>Poinpy/Audio/Build Audio Library</c>.
    /// Asset: <c>Data/Resources/AudioLibrary.asset</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrary : ScriptableObject
    {
        public const string ResourceName = "AudioLibrary";
        public const string AssetPath = "Assets/_Project/Data/Resources/AudioLibrary.asset";

        [Tooltip("Poinpy.mixer: Master → Music, SFX; tham số expose MusicVol, SfxVol.")]
        public AudioMixer mixer;
        public SfxEntry[] sfx = new SfxEntry[0];
        public MusicEntry[] music = new MusicEntry[0];

        public SfxEntry FindSfx(SfxId id)
        {
            foreach (var entry in sfx) if (entry != null && entry.id == id) return entry;
            return null;
        }

        public MusicEntry FindMusic(MusicId id)
        {
            foreach (var entry in music) if (entry != null && entry.id == id) return entry;
            return null;
        }
    }
}
