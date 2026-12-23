using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Makes the game's sounds and its music loop from sine waves and noise, and saves them as WAV files.</summary>
public static class SoundBuilder
{
    private const string Folder = "Assets/Audio/";
    private const int Rate = 22050;

    [MenuItem("Full Court/Rebuild Sounds")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        Save("Made Shot", MadeShot());
        Save("Missed Shot", MissedShot());
        Save("Music", Music());
        AssetDatabase.Refresh();
    }

    /// <summary>The swish of the net, then two rising notes.</summary>
    private static float[] MadeShot()
    {
        var sound = new float[(int)(Rate * 0.9f)];
        var random = new System.Random(1);
        for (int i = 0; i < Rate / 4; i++)
        {
            float t = i / (float)Rate;
            sound[i] += Noise(random) * 0.35f * Mathf.Sin(Mathf.PI * t * 4f);
        }
        AddNote(sound, 0.12f, 659f, 0.35f, 9f);
        AddNote(sound, 0.24f, 988f, 0.4f, 6f);
        return sound;
    }

    /// <summary>A dull clang with a falling tone.</summary>
    private static float[] MissedShot()
    {
        var sound = new float[Rate / 2];
        var random = new System.Random(2);
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate;
            sound[i] = 0.4f * Mathf.Sin(2f * Mathf.PI * (210f - 120f * t) * t) * Mathf.Exp(-7f * t)
                + 0.2f * Mathf.Sin(2f * Mathf.PI * 437f * t) * Mathf.Exp(-16f * t)
                + 0.2f * Noise(random) * Mathf.Exp(-60f * t);
        }
        return sound;
    }

    /// <summary>Eight bars of drums, bass and a short tune. Notes that ring past the end wrap around, so it loops without a click.</summary>
    private static float[] Music()
    {
        const float beat = 60f / 96f;
        const int bars = 8;
        var sound = new float[(int)(Rate * beat * 4 * bars)];
        var random = new System.Random(4);
        float[] roots = { 55f, 55f, 65.4f, 49f }; // A, A, C, G
        int[] tune = { 0, -1, 3, 5, -1, 7, 5, 3, 0, -1, 0, 3, -1, 5, -1, -1 }; // Steps above A; -1 is silence.

        for (int bar = 0; bar < bars; bar++)
        {
            float start = bar * 4 * beat;
            foreach (float at in new[] { 0f, 1.5f, 2f })
                AddKick(sound, start + at * beat);
            foreach (float at in new[] { 1f, 3f })
                AddHiss(sound, random, start + at * beat, 0.32f, 22f);
            for (int half = 0; half < 8; half++)
                AddHiss(sound, random, start + half * beat / 2f, 0.09f, 70f);

            float root = roots[bar / 2 % 4];
            foreach (float at in new[] { 0f, 1.5f, 2.5f })
                AddNote(sound, start + at * beat, root * 2f, 0.3f, 4f);

            if (bar % 4 == 3)
                continue; // Leave room to breathe.
            for (int i = 0; i < tune.Length; i++)
                if (tune[i] >= 0)
                    AddNote(sound, start + i * beat / 4f, 440f * Mathf.Pow(2f, tune[i] / 12f), 0.11f, 9f);
        }
        return sound;
    }

    private static float Noise(System.Random random) => (float)random.NextDouble() * 2f - 1f;

    private static void AddNote(float[] sound, float start, float pitch, float loudness, float fade)
    {
        Add(sound, start, 5f / fade, t =>
            loudness * Mathf.Min(1f, t * 200f) * Mathf.Exp(-fade * t)
            * (Mathf.Sin(2f * Mathf.PI * pitch * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * pitch * t)));
    }

    private static void AddKick(float[] sound, float start) =>
        Add(sound, start, 0.35f, t => 0.6f * Mathf.Sin(2f * Mathf.PI * (45f * t + 4f * (1f - Mathf.Exp(-30f * t)))) * Mathf.Exp(-11f * t));

    private static void AddHiss(float[] sound, System.Random random, float start, float loudness, float fade) =>
        Add(sound, start, 5f / fade, t => loudness * Noise(random) * Mathf.Exp(-fade * t));

    private static void Add(float[] sound, float start, float seconds, Func<float, float> wave)
    {
        int first = (int)(start * Rate);
        for (int i = 0; i < (int)(seconds * Rate); i++)
            sound[(first + i) % sound.Length] += wave(i / (float)Rate);
    }

    private static void Save(string name, float[] sound)
    {
        using var writer = new BinaryWriter(File.Create(Folder + name + ".wav"));
        int bytes = sound.Length * 2;
        writer.Write("RIFF".ToCharArray());
        writer.Write(36 + bytes);
        writer.Write("WAVEfmt ".ToCharArray());
        writer.Write(16);
        writer.Write((short)1); // Plain samples, one channel, 16 bits.
        writer.Write((short)1);
        writer.Write(Rate);
        writer.Write(Rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data".ToCharArray());
        writer.Write(bytes);
        foreach (float sample in sound)
            writer.Write((short)(Mathf.Clamp(sample, -1f, 1f) * 32000f));
    }
}
