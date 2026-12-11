using UnityEngine;

/// <summary>
/// Builds the spell sound effects in code, so the project needs no audio files.
/// A designer can still replace any of them with a real AudioClip on the SpellSO.
/// </summary>
public static class ProceduralAudio
{
    private const int Rate = 44100;

    private static AudioClip Make(string name, float[] samples)
    {
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Rising magical sweep that fades out.
    public static AudioClip Cast()
    {
        int n = (int)(Rate * 0.45f);
        float[] d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float freq = Mathf.Lerp(260f, 950f, t * t);
            phase += 2f * Mathf.PI * freq / Rate;
            float attack = Mathf.Clamp01(i / (0.01f * Rate));
            float env = attack * Mathf.Pow(1f - t, 2f);
            float s = Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.25f;
            d[i] = s * env * 0.6f;
        }
        return Make("Cast", d);
    }

    // Short noise crack with a low thump underneath.
    public static AudioClip Hit()
    {
        int n = (int)(Rate * 0.25f);
        float[] d = new float[n];
        System.Random rnd = new System.Random(1234);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float noise = ((float)rnd.NextDouble() * 2f - 1f) * Mathf.Pow(1f - t, 5f) * 0.5f;
            float thump = Mathf.Sin(2f * Mathf.PI * (110f - 60f * t) * (i / (float)Rate)) * Mathf.Pow(1f - t, 2f) * 0.7f;
            d[i] = Mathf.Clamp(noise + thump, -1f, 1f) * 0.8f;
        }
        return Make("Hit", d);
    }

    // Falling sweep when a target is defeated.
    public static AudioClip Defeat()
    {
        int n = (int)(Rate * 0.5f);
        float[] d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float freq = Mathf.Lerp(520f, 90f, t);
            phase += 2f * Mathf.PI * freq / Rate;
            float env = Mathf.Pow(1f - t, 1.5f);
            float s = Mathf.Sin(phase) * 0.6f + Mathf.Sign(Mathf.Sin(phase * 0.5f)) * 0.15f;
            d[i] = s * env * 0.6f;
        }
        return Make("Defeat", d);
    }

    // Dull click when you try to cast without energy.
    public static AudioClip Fizzle()
    {
        int n = (int)(Rate * 0.12f);
        float[] d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            phase += 2f * Mathf.PI * 140f / Rate;
            d[i] = Mathf.Sin(phase) * Mathf.Pow(1f - t, 3f) * 0.5f;
        }
        return Make("Fizzle", d);
    }
}
