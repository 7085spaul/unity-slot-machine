using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight synthesized audio keeps the project free of binary sound files
/// while still giving the lever, reels, wins, and losses audible feedback.
/// Clips are generated once and cached on the AudioSource.
/// </summary>
public sealed class SlotAudio
{
    private const int SampleRate = 44100;

    private readonly AudioSource source;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private bool muted;
    private float nextTickTime;

    public bool Muted => muted;

    public SlotAudio(AudioSource source)
    {
        this.source = source;
        this.source.playOnAwake = false;
        this.source.spatialBlend = 0f;
    }

    public void ToggleMute()
    {
        muted = !muted;
    }

    public void Lever()
    {
        Play(GetClip("lever", () => CreateSweepClip("lever", 0.18f, 210f, 85f, Waveform.Square, 0.16f)));
    }

    public void Tick()
    {
        if (Time.time < nextTickTime)
        {
            return;
        }

        nextTickTime = Time.time + 0.045f;
        Play(GetClip("tick", () => CreateSweepClip("tick", 0.035f, 660f, 660f, Waveform.Square, 0.055f)));
    }

    public void ReelStop()
    {
        Play(GetClip("reel-stop", () => CreateSweepClip("reel-stop", 0.09f, 150f, 120f, Waveform.Triangle, 0.18f)));
    }

    public void Win(bool jackpot)
    {
        string key = jackpot ? "jackpot" : "win";
        Play(GetClip(key, () => CreateWinClip(key, jackpot)));
    }

    public void Lose()
    {
        Play(GetClip("lose", () => CreateSweepClip("lose", 0.24f, 230f, 135f, Waveform.Triangle, 0.12f)));
    }

    private void Play(AudioClip clip)
    {
        if (!muted && clip != null)
        {
            source.PlayOneShot(clip);
        }
    }

    private AudioClip GetClip(string key, Func<AudioClip> factory)
    {
        if (!clips.TryGetValue(key, out var clip))
        {
            clip = factory();
            clips[key] = clip;
        }
        return clip;
    }

    private static AudioClip CreateSweepClip(
        string name,
        float duration,
        float startFrequency,
        float endFrequency,
        Waveform waveform,
        float gain)
    {
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
        var samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)(sampleCount - 1);
            float frequency = Mathf.Lerp(startFrequency, endFrequency, t);
            phase += frequency / SampleRate;
            samples[i] = WaveformValue(phase, waveform) * Envelope(t) * gain;
        }

        return CreateClip(name, samples);
    }

    private static AudioClip CreateWinClip(string name, bool jackpot)
    {
        float[] notes = jackpot
            ? new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }
            : new[] { 523.25f, 659.25f, 783.99f };

        float noteDuration = jackpot ? 0.16f : 0.18f;
        float duration = notes.Length * noteDuration + 0.12f;
        int sampleCount = Mathf.RoundToInt(duration * SampleRate);
        var samples = new float[sampleCount];

        for (int noteIndex = 0; noteIndex < notes.Length; noteIndex++)
        {
            int start = Mathf.RoundToInt(noteIndex * noteDuration * SampleRate);
            int end = Mathf.Min(sampleCount, Mathf.RoundToInt((noteIndex + 1) * noteDuration * SampleRate));
            float phase = 0f;

            for (int i = start; i < end; i++)
            {
                float local = (i - start) / (float)Mathf.Max(1, end - start - 1);
                phase += notes[noteIndex] / SampleRate;
                samples[i] += WaveformValue(phase, Waveform.Square) * Envelope(local) * 0.08f;
            }
        }

        return CreateClip(name, samples);
    }

    private static AudioClip CreateClip(string name, float[] samples)
    {
        var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static float WaveformValue(float phase, Waveform waveform)
    {
        float trianglePhase = phase - Mathf.Floor(phase);

        switch (waveform)
        {
            case Waveform.Triangle:
                return trianglePhase < 0.5f
                    ? trianglePhase * 4f - 1f
                    : 3f - trianglePhase * 4f;
            case Waveform.Square:
            default:
                return Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 1f : -1f;
        }
    }

    private static float Envelope(float t)
    {
        // Smooth attack and release avoid clicks at clip boundaries.
        return Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
    }

    private enum Waveform
    {
        Square,
        Triangle,
    }
}
