using System;
using System.Collections.Generic;
using System.IO;
using Poinpy.Core;

namespace Poinpy.Editor.Audio
{
    public enum Wave
    {
        Square,
        Saw,
        Sine,
        Triangle,
        Noise,
    }

    /// <summary>Một nốt/đoạn âm: sóng, tần số đầu→cuối (Hz), độ dài + độ trễ (giây), âm lượng.</summary>
    public readonly struct Segment
    {
        public readonly Wave Wave;
        public readonly float StartHz;
        public readonly float EndHz;
        public readonly float Duration;
        public readonly float Delay;
        public readonly float Volume;

        public Segment(Wave wave, float startHz, float endHz, float duration, float delay = 0f, float volume = 0.5f)
        {
            Wave = wave;
            StartHz = startHz;
            EndHz = endHz;
            Duration = duration;
            Delay = delay;
            Volume = volume;
        }

        public float End => Delay + Duration;
    }

    /// <summary>
    /// Bộ tổng hợp kiểu sfxr/chiptune cho âm thanh placeholder: sóng vuông/răng cưa/sin/tam giác/nhiễu + envelope, có seed
    /// (cùng id → cùng kết quả). Thay bằng file thật (Kenney CC0…) bằng cách kéo vào <see cref="AudioLibrary"/>.
    /// </summary>
    public static class PlaceholderSynth
    {
        public const int SfxRate = 22050;
        public const int MusicRate = 16000;

        // ---------- SFX ----------

        public static IReadOnlyList<Segment> SfxRecipe(SfxId id)
        {
            switch (id)
            {
                case SfxId.UiClick: return new[] { new Segment(Wave.Square, 900, 700, 0.04f, 0, 0.45f) };
                case SfxId.PopupOpen: return new[] { new Segment(Wave.Sine, 400, 800, 0.12f, 0, 0.5f), new Segment(Wave.Triangle, 800, 1000, 0.06f, 0.08f, 0.3f) };
                case SfxId.PopupClose: return new[] { new Segment(Wave.Sine, 800, 400, 0.10f, 0, 0.5f) };
                case SfxId.AimStart: return new[] { new Segment(Wave.Triangle, 300, 520, 0.09f, 0, 0.4f) };
                case SfxId.Launch: return new[] { new Segment(Wave.Square, 200, 700, 0.18f, 0, 0.4f), new Segment(Wave.Noise, 0, 0, 0.07f, 0, 0.25f) };
                case SfxId.LaunchAir: return new[] { new Segment(Wave.Square, 500, 950, 0.14f, 0, 0.38f) };
                case SfxId.Land: return new[] { new Segment(Wave.Noise, 0, 0, 0.08f, 0, 0.4f), new Segment(Wave.Sine, 130, 60, 0.12f, 0, 0.6f) };
                case SfxId.DiveStart: return new[] { new Segment(Wave.Saw, 700, 150, 0.22f, 0, 0.4f) };
                case SfxId.WallBounce: return new[] { new Segment(Wave.Square, 350, 560, 0.07f, 0, 0.4f) };
                case SfxId.Stomp: return new[] { new Segment(Wave.Sine, 320, 80, 0.13f, 0, 0.65f), new Segment(Wave.Noise, 0, 0, 0.05f, 0, 0.3f) };
                case SfxId.FruitCollect: return new[] { new Segment(Wave.Square, 880, 880, 0.06f, 0, 0.4f), new Segment(Wave.Square, 1320, 1320, 0.09f, 0.06f, 0.4f) };
                case SfxId.CoinPickup: return new[] { new Segment(Wave.Square, 1200, 1200, 0.05f, 0, 0.35f), new Segment(Wave.Square, 1800, 1800, 0.10f, 0.05f, 0.35f) };
                case SfxId.ComboUp: return Arpeggio(Wave.Square, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.07f, 0.4f);
                case SfxId.ShieldBreak: return new[] { new Segment(Wave.Noise, 0, 0, 0.2f, 0, 0.4f), new Segment(Wave.Saw, 600, 100, 0.2f, 0, 0.35f) };
                case SfxId.Checkpoint: return Arpeggio(Wave.Sine, new[] { 600f, 800f, 1000f }, 0.09f, 0.5f);
                case SfxId.PlayerHit: return new[] { new Segment(Wave.Saw, 400, 80, 0.3f, 0, 0.45f), new Segment(Wave.Noise, 0, 0, 0.12f, 0, 0.35f) };
                case SfxId.PlayerFall: return new[] { new Segment(Wave.Sine, 700, 100, 0.5f, 0, 0.55f) };
                case SfxId.TimeUp: return new[] { new Segment(Wave.Square, 440, 440, 0.15f, 0, 0.4f), new Segment(Wave.Square, 440, 440, 0.15f, 0.2f, 0.4f), new Segment(Wave.Square, 220, 220, 0.3f, 0.4f, 0.45f) };
                case SfxId.Revive: return new[] { new Segment(Wave.Sine, 300, 900, 0.35f, 0, 0.5f), new Segment(Wave.Triangle, 1200, 1800, 0.2f, 0.25f, 0.3f) };
                case SfxId.BuffPick: return Arpeggio(Wave.Square, new[] { 523.25f, 659.25f, 783.99f }, 0.08f, 0.4f);
                case SfxId.Portal: return new[] { new Segment(Wave.Sine, 200, 1200, 0.4f, 0, 0.5f), new Segment(Wave.Triangle, 400, 1600, 0.4f, 0, 0.25f) };
                case SfxId.GachaShake: return new[]
                {
                    new Segment(Wave.Noise, 0, 0, 0.06f, 0f, 0.3f), new Segment(Wave.Noise, 0, 0, 0.06f, 0.09f, 0.3f),
                    new Segment(Wave.Noise, 0, 0, 0.06f, 0.18f, 0.3f), new Segment(Wave.Noise, 0, 0, 0.06f, 0.27f, 0.3f),
                    new Segment(Wave.Square, 120, 100, 0.35f, 0, 0.25f),
                };
                case SfxId.GachaSpin: return new[] { new Segment(Wave.Saw, 200, 420, 0.7f, 0, 0.3f), new Segment(Wave.Noise, 0, 0, 0.7f, 0, 0.12f) };
                case SfxId.GachaFlipCommon: return new[] { new Segment(Wave.Square, 600, 600, 0.08f, 0, 0.4f) };
                case SfxId.GachaFlipRare: return Arpeggio(Wave.Square, new[] { 600f, 900f }, 0.09f, 0.4f);
                case SfxId.GachaFlipEpic: return Arpeggio(Wave.Square, new[] { 600f, 800f, 1000f, 1200f }, 0.09f, 0.42f);
                case SfxId.GachaFlipLegendary:
                {
                    var list = new List<Segment>(Arpeggio(Wave.Square, new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1568f, 2093f }, 0.08f, 0.4f));
                    list.Add(new Segment(Wave.Sine, 1046.5f, 1046.5f, 0.8f, 0.2f, 0.35f));
                    list.Add(new Segment(Wave.Triangle, 2093f, 2093f, 0.6f, 0.4f, 0.2f));
                    return list;
                }
                case SfxId.PurchaseSuccess: return new[] { new Segment(Wave.Square, 800, 800, 0.07f, 0, 0.4f), new Segment(Wave.Square, 1200, 1200, 0.12f, 0.07f, 0.4f), new Segment(Wave.Sine, 2400, 2400, 0.15f, 0.12f, 0.2f) };
                case SfxId.NotEnoughCoins: return new[] { new Segment(Wave.Square, 200, 180, 0.12f, 0, 0.4f), new Segment(Wave.Square, 160, 140, 0.16f, 0.14f, 0.4f) };
                case SfxId.TimerTick: return new[] { new Segment(Wave.Square, 1500, 1400, 0.025f, 0, 0.45f) };
                case SfxId.TimerTickUrgent: return new[] { new Segment(Wave.Square, 2100, 1900, 0.04f, 0, 0.5f), new Segment(Wave.Square, 1050, 950, 0.04f, 0, 0.35f) };
                case SfxId.SliderSample: return new[] { new Segment(Wave.Square, 700, 700, 0.06f, 0, 0.4f) };
                default: return new[] { new Segment(Wave.Square, 600, 600, 0.08f, 0, 0.4f) };
            }
        }

        private static Segment[] Arpeggio(Wave wave, float[] notes, float step, float volume)
        {
            var segments = new Segment[notes.Length];
            for (var i = 0; i < notes.Length; i++)
                segments[i] = new Segment(wave, notes[i], notes[i], step * 1.3f, i * step, volume);
            return segments;
        }

        public static float[] RenderSfx(SfxId id) => Render(SfxRecipe(id), SfxRate, (int)id + 1, 0.05f);

        /// <summary>Trộn các đoạn vào một buffer mono, chuẩn hoá đỉnh ≤ 0.9.</summary>
        public static float[] Render(IReadOnlyList<Segment> segments, int rate, int seed, float tail)
        {
            var end = 0f;
            foreach (var s in segments) end = Math.Max(end, s.End);
            var buffer = new float[Math.Max(1, (int)((end + tail) * rate))];
            var rng = new Random(seed);
            foreach (var s in segments) MixSegment(buffer, s, rate, rng);
            Normalize(buffer, 0.9f);
            return buffer;
        }

        private static void MixSegment(float[] buffer, Segment s, int rate, Random rng)
        {
            var start = (int)(s.Delay * rate);
            var length = Math.Max(1, (int)(s.Duration * rate));
            var phase = 0.0;
            var noise = 0f;
            for (var i = 0; i < length && start + i < buffer.Length; i++)
            {
                var t = (float)i / length;
                var hz = s.StartHz + (s.EndHz - s.StartHz) * t;
                phase += hz / rate;
                phase -= Math.Floor(phase);
                float sample;
                switch (s.Wave)
                {
                    case Wave.Square: sample = phase < 0.5 ? 1f : -1f; break;
                    case Wave.Saw: sample = (float)(phase * 2.0 - 1.0); break;
                    case Wave.Sine: sample = (float)Math.Sin(phase * Math.PI * 2.0); break;
                    case Wave.Triangle: sample = (float)(Math.Abs(phase * 4.0 - 2.0) - 1.0); break;
                    default:
                        if (i % 4 == 0) noise = (float)(rng.NextDouble() * 2.0 - 1.0); // nhiễu hạ tần: bớt chói
                        sample = noise;
                        break;
                }
                buffer[start + i] += sample * s.Volume * Envelope(i, length, rate);
            }
        }

        /// <summary>Attack ngắn (không click) + giảm dần về 0 ở cuối.</summary>
        private static float Envelope(int i, int length, int rate)
        {
            var attack = Math.Min(length / 4, (int)(0.004f * rate));
            var a = attack > 0 ? Math.Min(1f, (float)i / attack) : 1f;
            var r = 1f - (float)i / length;
            return a * r * r;
        }

        private static void Normalize(float[] buffer, float peak)
        {
            var max = 0f;
            foreach (var v in buffer) max = Math.Max(max, Math.Abs(v));
            if (max <= 0.0001f) return;
            var gain = peak / max;
            for (var i = 0; i < buffer.Length; i++) buffer[i] *= gain;
        }

        // ---------- Nhạc ----------

        /// <summary>Nhạc placeholder: vòng ngắn đủ số ô nhịp nguyên (lặp liền mạch) hoặc jingle.</summary>
        public static float[] RenderMusic(MusicId id)
        {
            switch (id)
            {
                case MusicId.Hub: return Loop(96, 4, 261.63f, new[] { 0, 4, 7, 9, 7, 4 }, new[] { 0, -5 }, Wave.Triangle, Wave.Sine, 11);
                case MusicId.Gameplay: return Loop(132, 4, 220f, new[] { 0, 3, 7, 12, 7, 3, 0, 10 }, new[] { 0, 0, -4, -2 }, Wave.Square, Wave.Triangle, 12);
                case MusicId.Boss: return Loop(156, 4, 146.83f, new[] { 0, 0, 3, 0, 5, 0, 3, 1 }, new[] { 0, 0, -2, 1 }, Wave.Saw, Wave.Square, 13);
                case MusicId.WinJingle: return Jingle(new[] { 0, 4, 7, 12, 7, 12, 16 }, 261.63f, 0.16f, Wave.Square);
                case MusicId.LoseJingle: return Jingle(new[] { 7, 3, 0, -5 }, 261.63f, 0.28f, Wave.Triangle);
                default: return new float[MusicRate / 10];
            }
        }

        private static float Semitone(float root, int semis) => root * (float)Math.Pow(2.0, semis / 12.0);

        private static float[] Loop(int bpm, int bars, float root, int[] arp, int[] bassRoots, Wave lead, Wave bass, int seed)
        {
            var beat = 60f / bpm;
            var eighth = beat / 2f;
            var stepsPerBar = 8;
            var segments = new List<Segment>();
            for (var bar = 0; bar < bars; bar++)
            {
                var barStart = bar * stepsPerBar * eighth;
                var bassNote = bassRoots[bar % bassRoots.Length];
                // Bass: nốt dài ở nhịp 1 và 3.
                segments.Add(new Segment(bass, Semitone(root / 2f, bassNote), Semitone(root / 2f, bassNote), beat * 1.8f, barStart, 0.55f));
                segments.Add(new Segment(bass, Semitone(root / 2f, bassNote), Semitone(root / 2f, bassNote), beat * 1.8f, barStart + beat * 2f, 0.5f));
                // Arpeggio: mỗi móc đơn một nốt.
                for (var step = 0; step < stepsPerBar; step++)
                {
                    var semis = arp[(bar * stepsPerBar + step) % arp.Length] + bassNote;
                    var f = Semitone(root * 2f, semis);
                    segments.Add(new Segment(lead, f, f, eighth * 0.9f, barStart + step * eighth, 0.22f));
                }
            }
            return Render(segments, MusicRate, seed, 0f);
        }

        private static float[] Jingle(int[] notes, float root, float step, Wave wave)
        {
            var segments = new List<Segment>();
            for (var i = 0; i < notes.Length; i++)
            {
                var f = Semitone(root * 2f, notes[i]);
                var last = i == notes.Length - 1;
                segments.Add(new Segment(wave, f, f, last ? step * 4f : step * 1.2f, i * step, 0.4f));
                segments.Add(new Segment(Wave.Sine, f / 2f, f / 2f, last ? step * 4f : step * 1.2f, i * step, 0.3f));
            }
            return Render(segments, MusicRate, 21, 0.1f);
        }

        // ---------- WAV ----------

        /// <summary>WAV PCM 16-bit mono.</summary>
        public static byte[] ToWav16(float[] samples, int rate)
        {
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                var dataBytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(rate);
                w.Write(rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataBytes);
                foreach (var s in samples)
                {
                    var v = Math.Max(-1f, Math.Min(1f, s));
                    w.Write((short)Math.Round(v * 32767f));
                }
                return stream.ToArray();
            }
        }
    }
}
