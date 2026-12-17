using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays music, ambience and SFX. All sounds are generated procedurally as placeholders.
/// To use your own audio, drop clips named Music, Ambience, Click, Notify, Pickup, Key, Success, Error, Step, Interact
/// into Assets/Resources/Audio/ and they override the placeholders automatically.
/// </summary>
public class AudioManager : MonoBehaviour
{
    const int SR = 22050;
    AudioSource music, ambience, sfx, stepSrc;
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    float master = 1f, musicVol = 0.6f, sfxVol = 0.9f;
    bool voiceDucked;
    public AudioClip voiceConfirmationClip;
    AudioSource voiceConfirmationSource;

    void Awake()
    {
        music = NewSource(true); ambience = NewSource(true); sfx = NewSource(false); stepSrc = NewSource(false);
        voiceConfirmationSource = NewSource(false);
    }

    AudioSource NewSource(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f;
        return s;
    }

    public void ApplySettings(SaveData d)
    {
        master = d.master; musicVol = d.music; sfxVol = d.sfx;
        music.volume = master * musicVol * 0.55f * (voiceDucked ? 0.28f : 1f);
        ambience.volume = master * sfxVol * 0.6f;
    }
    /// <summary>Temporarily lowers background music while spoken guidance is playing.</summary>
    public void SetVoiceDucking(bool duck)
    {
        voiceDucked = duck;
        if (music != null) music.volume = master * musicVol * 0.55f * (voiceDucked ? 0.28f : 1f);
    }

    /// <summary>Plays an optional short confirmation clip, if one is assigned or provided in Resources.</summary>
    public void PlayVoiceConfirmation()
    {
        if (voiceConfirmationSource == null) return;
        if (voiceConfirmationClip == null) voiceConfirmationClip = Resources.Load<AudioClip>("Audio/VoiceConfirmation");
        if (voiceConfirmationClip == null) voiceConfirmationClip = Resources.Load<AudioClip>("Voice/VoiceConfirmation");
        if (voiceConfirmationClip == null || voiceConfirmationSource.isPlaying) return;
        voiceConfirmationSource.volume = master * sfxVol;
        voiceConfirmationSource.PlayOneShot(voiceConfirmationClip);
    }


    public void PlayMusic(string name = "Music")
    {
        var c = Clip(name);
        if (c == null || (music.isPlaying && music.clip == c)) return;
        music.clip = c; music.Play();
    }

    public void PlayAmbience(string name = "Ambience")
    {
        var c = Clip(name);
        if (c == null || (ambience.isPlaying && ambience.clip == c)) return;
        ambience.clip = c; ambience.Play();
    }

    public void Play(string name, float vol = 1f)
    {
        var c = Clip(name);
        if (c != null) sfx.PlayOneShot(c, vol * sfxVol * master);
    }

    public void Click() { Play("Click", 0.8f); }
    public void Step()
    {
        var c = Clip("Step");
        if (c == null) return;
        stepSrc.pitch = Random.Range(0.85f, 1.1f);
        stepSrc.PlayOneShot(c, 0.55f * sfxVol * master);
    }

    public AudioClip Clip(string n)
    {
        AudioClip c;
        if (clips.TryGetValue(n, out c) && c != null) return c;
        c = Resources.Load<AudioClip>("Audio/" + n);
        if (c == null) c = Generate(n);
        clips[n] = c;
        return c;
    }

    // ------------------------------------------------------------------ procedural placeholders
    static AudioClip Make(string n, float[] d)
    {
        float peak = 0.0001f;
        for (int i = 0; i < d.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
        float g = peak > 0.9f ? 0.9f / peak : 1f;
        for (int i = 0; i < d.Length; i++) d[i] *= g;
        var c = AudioClip.Create(n, d.Length, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    static void Add(float[] b, float start, float dur, float f, float amp, float decay, int harm = 1)
    {
        int s0 = (int)(start * SR), n = (int)(dur * SR);
        for (int i = 0; i < n && s0 + i < b.Length; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, t / 0.004f);
            float v = 0f;
            for (int h = 1; h <= harm; h++) v += Mathf.Sin(6.2831853f * f * h * t) / h;
            b[s0 + i] += v * env * amp;
        }
    }

    static void Noise(float[] b, float start, float dur, float amp, float decay, float lowpass)
    {
        int s0 = (int)(start * SR), n = (int)(dur * SR);
        float y = 0f;
        for (int i = 0; i < n && s0 + i < b.Length; i++)
        {
            float t = i / (float)SR;
            float x = Random.value * 2f - 1f;
            y += (x - y) * lowpass;
            b[s0 + i] += y * amp * Mathf.Exp(-decay * t);
        }
    }

    AudioClip Generate(string n)
    {
        float[] b;
        switch (n)
        {
            case "Click": b = new float[(int)(0.08f * SR)]; Add(b, 0, 0.07f, 1500, 0.5f, 55); Add(b, 0, 0.05f, 900, 0.3f, 60); return Make(n, b);
            case "Interact": b = new float[(int)(0.3f * SR)]; Add(b, 0, 0.25f, 220, 0.6f, 14, 2); Noise(b, 0, 0.05f, 0.3f, 60, 0.3f); return Make(n, b);
            case "Notify": b = new float[(int)(0.7f * SR)]; Add(b, 0, 0.5f, 880, 0.4f, 6); Add(b, 0.13f, 0.5f, 1320, 0.35f, 6); return Make(n, b);
            case "Pickup": b = new float[(int)(0.9f * SR)]; Add(b, 0, 0.3f, 660, 0.4f, 8); Add(b, 0.1f, 0.3f, 880, 0.4f, 8); Add(b, 0.2f, 0.6f, 1320, 0.4f, 5, 2); return Make(n, b);
            case "Key": b = new float[(int)(0.07f * SR)]; Noise(b, 0, 0.05f, 0.7f, 80, 0.5f); Add(b, 0, 0.04f, 1900, 0.25f, 90); return Make(n, b);
            case "Success": b = new float[(int)(1.4f * SR)]; Add(b, 0, 0.6f, 523, 0.35f, 4, 2); Add(b, 0.15f, 0.6f, 659, 0.35f, 4, 2); Add(b, 0.3f, 0.6f, 784, 0.35f, 4, 2); Add(b, 0.45f, 0.9f, 1047, 0.4f, 3, 2); return Make(n, b);
            case "Error": b = new float[(int)(0.55f * SR)]; Add(b, 0, 0.25f, 140, 0.6f, 5, 5); Add(b, 0.2f, 0.3f, 110, 0.6f, 5, 5); return Make(n, b);
            case "Step": b = new float[(int)(0.16f * SR)]; Noise(b, 0, 0.15f, 1.2f, 28, 0.12f); Add(b, 0, 0.1f, 70, 0.4f, 30); return Make(n, b);
            case "Ambience": return GenAmbience();
            case "Music": return GenMusic();
        }
        return null;
    }

    AudioClip GenAmbience()
    {
        int len = SR * 10;
        var b = new float[len];
        float y = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)SR;
            y = y * 0.996f + (Random.value * 2f - 1f) * 0.02f;
            float lfo = 0.6f + 0.4f * Mathf.Sin(t * 0.63f);
            b[i] = y * 0.9f * lfo + Mathf.Sin(6.2831853f * 50f * t) * 0.05f + Mathf.Sin(6.2831853f * 100.5f * t) * 0.02f;
            float fade = Mathf.Min(1f, Mathf.Min(i, len - i) / (0.05f * SR));
            b[i] *= fade;
        }
        Add(b, 2.2f, 1.2f, 320, 0.02f, 3); Add(b, 6.8f, 1.5f, 410, 0.015f, 2.5f);
        return Make("Ambience", b);
    }

    AudioClip GenMusic()
    {
        var b = new float[SR * 16];
        float[][] chords =
        {
            new[] { 110f, 130.81f, 164.81f, 220f },
            new[] { 87.31f, 110f, 130.81f, 174.61f },
            new[] { 146.83f, 174.61f, 220f, 293.66f },
            new[] { 82.41f, 103.83f, 123.47f, 164.81f }
        };
        for (int c = 0; c < 4; c++)
        {
            int s0 = c * 4 * SR;
            for (int k = 0; k < 4; k++)
            {
                float f = chords[c][k];
                for (int i = 0; i < 4 * SR; i++)
                {
                    float t = i / (float)SR;
                    float w = Mathf.Sin(Mathf.PI * i / (4f * SR)); w *= w;
                    b[s0 + i] += (Mathf.Sin(6.2831853f * f * t) + 0.4f * Mathf.Sin(6.2831853f * f * 2f * t + 0.5f) + 0.25f * Mathf.Sin(6.2831853f * f * 1.005f * t)) * 0.05f * w;
                }
            }
            for (int k = 0; k < 8; k++) Add(b, c * 4f + k * 0.5f, 0.9f, chords[c][k % 4] * 2f, 0.07f, 5f, 2);
        }
        return Make("Music", b);
    }
}
