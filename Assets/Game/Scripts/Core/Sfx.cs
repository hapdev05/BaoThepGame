using System.Collections.Generic;
using UnityEngine;

namespace BaoThep
{
    /// <summary>
    /// Am thanh 8-bit tong hop bang code (chua co file am thanh). Thay bang AudioClip that:
    /// goi Sfx.Override("ten", clip) hoac sua ham Build.
    /// </summary>
    public static class Sfx
    {
        const int Rate = 22050;
        static AudioSource fx, music;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> lastPlay = new Dictionary<string, float>();
        static readonly Dictionary<int, AudioClip> songs = new Dictionary<int, AudioClip>();

        public static float Volume = 0.6f;

        public static void Init(GameObject host)
        {
            fx = host.AddComponent<AudioSource>();
            fx.playOnAwake = false;
            music = host.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0.22f;
            if (clips.Count == 0)
                Build();
        }

        public static void Override(string name, AudioClip clip) => clips[name] = clip;

        public static void Play(string name, float vol = 1f)
        {
            if (!fx || !clips.TryGetValue(name, out var clip))
                return;
            float now = Time.unscaledTime;
            if (lastPlay.TryGetValue(name, out var t) && now - t < 0.04f)
                return;   // tranh chong tieng khi ban lien thanh
            lastPlay[name] = now;
            fx.PlayOneShot(clip, vol * Volume);
        }

        public static void PlayMusic(int stage)
        {
            if (!music)
                return;
            if (!songs.TryGetValue(stage, out var song))
                songs[stage] = song = Song(stage);
            music.clip = song;
            music.Play();
        }

        public static void StopMusic()
        {
            if (music)
                music.Stop();
        }

        // ------------------------------------------------------------------
        static void Build()
        {
            clips["shoot"] = Tone("shoot", 0.07f, 900, 300, Wave.Square, 0.0f, 0.5f);
            clips["laser"] = Tone("laser", 0.16f, 1500, 500, Wave.Saw, 0.0f, 0.4f);
            clips["rocket"] = Tone("rocket", 0.22f, 200, 90, Wave.Square, 0.5f, 0.5f);
            clips["eshoot"] = Tone("eshoot", 0.08f, 520, 260, Wave.Square, 0.1f, 0.35f);
            clips["hit"] = Tone("hit", 0.04f, 300, 200, Wave.Square, 0.6f, 0.35f);
            clips["tink"] = Tone("tink", 0.05f, 2200, 1800, Wave.Square, 0.0f, 0.25f);
            clips["boom"] = Tone("boom", 0.35f, 120, 40, Wave.Noise, 1f, 0.8f);
            clips["bigboom"] = Tone("bigboom", 0.9f, 90, 25, Wave.Noise, 1f, 1f);
            clips["cannon"] = Tone("cannon", 0.4f, 160, 50, Wave.Square, 0.7f, 0.9f);
            clips["die"] = Arp("die", new[] { 660, 520, 440, 330, 260, 196, 130 }, 0.07f, Wave.Square, 0.6f);
            clips["pickup"] = Arp("pickup", new[] { 523, 659, 784, 1046, 1318 }, 0.05f, Wave.Square, 0.5f);
            clips["1up"] = Arp("1up", new[] { 784, 988, 1175, 1568, 1175, 1568 }, 0.07f, Wave.Square, 0.5f);
            clips["alarm"] = Arp("alarm", new[] { 880, 660, 880, 660, 880, 660 }, 0.12f, Wave.Square, 0.45f);
            clips["clear"] = Arp("clear", new[] { 523, 659, 784, 1046, 784, 1046, 1318, 1568 }, 0.11f, Wave.Square, 0.5f);
            clips["gameover"] = Arp("gameover", new[] { 392, 370, 349, 330, 196 }, 0.22f, Wave.Triangle, 0.6f);
            clips["start"] = Arp("start", new[] { 392, 523, 659, 784 }, 0.08f, Wave.Square, 0.5f);
            clips["beam"] = Tone("beam", 0.5f, 220, 180, Wave.Saw, 0.3f, 0.45f);
        }

        enum Wave { Square, Triangle, Saw, Noise }

        static float Osc(Wave w, float phase, ref uint seed)
        {
            phase -= Mathf.Floor(phase);
            switch (w)
            {
                case Wave.Square: return phase < 0.5f ? 1f : -1f;
                case Wave.Triangle: return phase < 0.5f ? phase * 4f - 1f : 3f - phase * 4f;
                case Wave.Saw: return phase * 2f - 1f;
                default:
                    seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
                    return (seed & 0xFFFF) / 32768f - 1f;
            }
        }

        static AudioClip Tone(string name, float dur, float f0, float f1, Wave w, float noise, float vol)
        {
            int n = (int)(dur * Rate);
            var data = new float[n];
            float phase = 0;
            uint seed = 12345;
            float held = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(f0, f1, t);
                phase += f / Rate;
                float s = Osc(w, phase, ref seed);
                if (w == Wave.Noise)
                {
                    // nhieu "giu mau" theo tan so -> tieng no tram
                    if ((int)(phase * 8) != (int)((phase - f / Rate) * 8))
                        held = s;
                    s = held;
                }
                else if (noise > 0)
                    s = Mathf.Lerp(s, Osc(Wave.Noise, 0, ref seed), noise * 0.5f);
                data[i] = s * vol * (1f - t) * (1f - t);
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Arp(string name, int[] notes, float step, Wave w, float vol)
        {
            int per = (int)(step * Rate);
            var data = new float[per * notes.Length];
            uint seed = 1;
            for (int k = 0; k < notes.Length; k++)
            {
                float phase = 0;
                for (int i = 0; i < per; i++)
                {
                    phase += notes[k] / (float)Rate;
                    float env = 1f - i / (float)per * 0.6f;
                    data[k * per + i] = Osc(w, phase, ref seed) * vol * env * 0.6f;
                }
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Nhac nen 8 o nhip lap lai: bass + hop am rai, moi man 1 giong.</summary>
        static AudioClip Song(int stage)
        {
            int[][] progressions =
            {
                new[] { 45, 45, 43, 43, 41, 41, 43, 44 },   // rung: La thu
                new[] { 38, 38, 41, 41, 36, 36, 40, 40 },   // can cu bang: Re thu
                new[] { 40, 43, 45, 47, 40, 43, 48, 47 },   // tram vu tru: Mi thu
            };
            var prog = progressions[Mathf.Abs(stage) % progressions.Length];
            float bpm = 150 + stage * 6;
            float eighth = 60f / bpm / 2f;
            int stepN = (int)(eighth * Rate);
            int steps = prog.Length * 8;
            var data = new float[stepN * steps];
            uint seed = 99;
            int[] arp = { 0, 7, 12, 7, 3, 7, 12, 15 };
            for (int s = 0; s < steps; s++)
            {
                int root = prog[s / 8];
                float fb = Midi(root - 12 + ((s % 2 == 1) ? 12 : 0));
                float fl = Midi(root + 12 + arp[s % 8]);
                bool kick = s % 4 == 0, hat = s % 2 == 1;
                float pb = 0, pl = 0;
                for (int i = 0; i < stepN; i++)
                {
                    float t = i / (float)stepN;
                    pb += fb / Rate; pl += fl / Rate;
                    float v = Osc(Wave.Triangle, pb, ref seed) * 0.55f * (1f - t * 0.3f);
                    v += Osc(Wave.Square, pl, ref seed) * 0.16f * (1f - t);
                    if (kick && t < 0.25f)
                        v += Mathf.Sin(t * 60f * (1f - t * 3f)) * 0.6f * (1f - t * 4f);
                    if (hat && t < 0.08f)
                        v += Osc(Wave.Noise, 0, ref seed) * 0.12f * (1f - t * 12f);
                    data[s * stepN + i] = v * 0.7f;
                }
            }
            var clip = AudioClip.Create("song" + stage, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Midi(int n) => 440f * Mathf.Pow(2f, (n - 69) / 12f);
    }
}
