using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// All sound is synthesised in code at start-up (no audio files): interface clicks, building sounds,
// machine hums that fade with distance, wind, and a slow ambient music pad.
public static class Sfx
{
    const int SR = 22050;

    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static AudioSource[] pool;
    static int next;
    static AudioSource music, ambient;

    public static bool Ready;
    public static bool SoundOn = true, MusicOn = true;

    public static void Init(GameObject host)
    {
        SoundOn = PlayerPrefs.GetInt("sfx", 1) == 1;
        MusicOn = PlayerPrefs.GetInt("music", 1) == 1;
        pool = new AudioSource[10];
        for (int i = 0; i < pool.Length; i++)
        {
            var s = host.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f;
            pool[i] = s;
        }
        music = host.AddComponent<AudioSource>();
        music.playOnAwake = false; music.loop = true; music.spatialBlend = 0f; music.volume = 0.32f;
        ambient = host.AddComponent<AudioSource>();
        ambient.playOnAwake = false; ambient.loop = true; ambient.spatialBlend = 0f; ambient.volume = 0.22f;
        ApplyMute();
    }

    public static void SetSound(bool on) { SoundOn = on; PlayerPrefs.SetInt("sfx", on ? 1 : 0); ApplyMute(); }
    public static void SetMusic(bool on) { MusicOn = on; PlayerPrefs.SetInt("music", on ? 1 : 0); ApplyMute(); }

    static void ApplyMute()
    {
        if (music != null) music.mute = !MusicOn;
        if (ambient != null) ambient.mute = !SoundOn;
    }

    public static void Play(string name, float vol = 1f, float pitch = 1f)
    {
        if (!Ready || !SoundOn) return;
        AudioClip c;
        if (!clips.TryGetValue(name, out c)) return;
        var s = pool[next]; next = (next + 1) % pool.Length;
        s.clip = c; s.volume = vol; s.pitch = pitch;
        s.Play();
    }

    // a looping 3D sound on a building; the Factory switches it on only for machines that are running and close
    public static AudioSource Attach(GameObject go, string clipName)
    {
        AudioClip c;
        if (!Ready || !clips.TryGetValue(clipName, out c)) return null;
        var s = go.AddComponent<AudioSource>();
        s.clip = c; s.loop = true; s.playOnAwake = false;
        s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 2.5f; s.maxDistance = 26f; s.dopplerLevel = 0f;
        s.volume = 0.5f; s.mute = !SoundOn;
        return s;
    }

    public static void Tune(AudioSource s, bool on)
    {
        if (s == null) return;
        s.mute = !SoundOn;
        if (on && !s.isPlaying) { s.time = Random.value * s.clip.length * 0.98f; s.Play(); }
        else if (!on && s.isPlaying) s.Stop();
    }

    // ------------------------------------------------------------------ synthesis (runs in slices so start-up never hitches)
    static System.Random rng = new System.Random(7);
    static float Noise() { return (float)(rng.NextDouble() * 2.0 - 1.0); }
    static float Tau { get { return Mathf.PI * 2f; } }

    static void Add(string name, float[] d)
    {
        var c = AudioClip.Create(name, d.Length, 1, SR, false);
        c.SetData(d, 0);
        clips[name] = c;
    }

    static float[] Buf(float sec) { return new float[Mathf.RoundToInt(sec * SR)]; }

    public static IEnumerator Build()
    {
        float[] d;

        d = Buf(0.06f);
        for (int i = 0; i < d.Length; i++) { float t = i / (float)SR; d[i] = (Mathf.Sin(Tau * 1100f * t) * 0.55f + Noise() * 0.15f) * Mathf.Exp(-t * 70f); }
        Add("click", d); yield return null;

        d = Buf(0.22f);
        float ph = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            ph += Tau * (60f + 130f * Mathf.Exp(-t * 9f)) / SR;
            d[i] = Mathf.Sin(ph) * Mathf.Exp(-t * 14f) * 0.9f + Noise() * Mathf.Exp(-t * 60f) * 0.3f;
        }
        Add("place", d); yield return null;

        d = Buf(0.24f);
        float lp = 0f; ph = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            lp += (Noise() - lp) * 0.25f;
            ph += Tau * (120f + 200f * Mathf.Exp(-t * 10f)) / SR;
            d[i] = (lp * 0.8f + Mathf.Sin(ph) * 0.4f) * Mathf.Exp(-t * 12f);
        }
        Add("remove", d); yield return null;

        d = Buf(0.32f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float a = Mathf.Sin(Tau * 620f * t) * Mathf.Exp(-t * 9f);
            float t2 = Mathf.Max(0f, t - 0.09f);
            float b = t > 0.09f ? Mathf.Sin(Tau * 930f * t2) * Mathf.Exp(-t2 * 9f) : 0f;
            d[i] = (a + b) * 0.45f;
        }
        Add("craft", d); yield return null;

        d = Buf(0.14f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            d[i] = Noise() * 0.5f * Mathf.Exp(-t * 55f) + Mathf.Sin(Tau * 160f * t) * Mathf.Exp(-t * 30f) * 0.8f;
        }
        Add("mine", d); yield return null;

        d = Buf(0.22f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float sq = (Mathf.Sin(Tau * 170f * t) > 0f ? 1f : -1f) + (Mathf.Sin(Tau * 188f * t) > 0f ? 1f : -1f);
            d[i] = sq * 0.16f * (1f - t / 0.22f);
        }
        Add("error", d); yield return null;

        d = Buf(0.9f);
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR, v = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float t0 = t - k * 0.12f;
                if (t0 > 0f) v += Mathf.Sin(Tau * notes[k] * t0) * Mathf.Exp(-t0 * 5f) * 0.25f;
            }
            d[i] = v;
        }
        Add("unlock", d); yield return null;

        d = Buf(0.12f);
        lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            lp += (Noise() - lp) * 0.2f;
            d[i] = lp * 0.9f * Mathf.Exp(-t * 30f);
        }
        Add("step", d); yield return null;

        // seamless loops: every tone completes a whole number of cycles inside the clip
        d = Buf(2f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float v = 0.5f * Mathf.Sin(Tau * 55f * t) + 0.25f * Mathf.Sin(Tau * 110f * t) + 0.12f * Mathf.Sin(Tau * 165f * t + 1f);
            d[i] = v * (0.85f + 0.15f * Mathf.Sin(Tau * 4f * t)) * 0.6f;
        }
        Add("hum_machine", d); yield return null;

        d = Buf(1f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float p = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Tau * 7f * t)), 3f);
            d[i] = (Mathf.Sin(Tau * 80f * t) * (0.3f + 0.7f * p) * 0.5f + Mathf.Sin(Tau * 160f * t) * 0.15f * p) * 0.9f;
        }
        Add("hum_miner", d); yield return null;

        d = Buf(2f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR, v = 0f;
            for (int k = 1; k <= 4; k++) v += Mathf.Sin(Tau * 50f * k * t) / k;
            d[i] = (v * 0.35f + Mathf.Sin(Tau * 25f * t) * 0.25f) * 0.8f;
        }
        Add("hum_gen", d); yield return null;

        // wind: low-passed noise, cross-faded so it loops without a click
        int N = SR * 8, X = SR / 2;
        var src = new float[N + X];
        float l1 = 0f, l2 = 0f;
        for (int i = 0; i < src.Length; i++)
        {
            l1 += (Noise() - l1) * 0.04f;
            l2 += (l1 - l2) * 0.06f;
            float t = i / (float)SR;
            src[i] = l2 * 5f * (0.6f + 0.4f * Mathf.Sin(Tau * t / 8f));
        }
        d = new float[N];
        for (int i = 0; i < N; i++) d[i] = i < X ? Mathf.Lerp(src[N + i], src[i], i / (float)X) : src[i];
        Add("wind", d); yield return null;

        // ambient pad: four slow chords, each fading in and out so the 16 s loop is seamless
        float[][] chords =
        {
            new[] { 110f, 164.81f, 220f, 261.63f, 329.63f },
            new[] { 87.31f, 130.81f, 174.61f, 220f, 261.63f },
            new[] { 65.41f, 130.81f, 196f, 261.63f, 329.63f },
            new[] { 98f, 146.83f, 196f, 246.94f, 392f }
        };
        int CL = SR * 4;
        d = new float[CL * chords.Length];
        for (int c = 0; c < chords.Length; c++)
        {
            for (int i = 0; i < CL; i++)
            {
                float t = i / (float)CL;
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * t), 1.6f);
                float v = 0f;
                float tt = (c * CL + i) / (float)SR;
                for (int k = 0; k < chords[c].Length; k++)
                {
                    float f = chords[c][k];
                    v += Mathf.Sin(Tau * f * tt) + Mathf.Sin(Tau * (f + 0.4f) * tt) * 0.6f + Mathf.Sin(Tau * f * 2f * tt) * 0.12f;
                }
                d[c * CL + i] = v * env * 0.045f;
            }
            yield return null;
        }
        Add("pad", d); yield return null;

        Ready = true;
        music.clip = clips["pad"]; music.Play();
        ambient.clip = clips["wind"]; ambient.Play();
    }
}
