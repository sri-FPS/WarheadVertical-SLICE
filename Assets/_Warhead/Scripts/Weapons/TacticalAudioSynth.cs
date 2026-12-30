using UnityEngine;

public class TacticalAudioSynth : MonoBehaviour
{
    private AudioSource source;
    private AudioClip gunshotClip;
    private AudioClip dryClickClip;
    private AudioClip reloadClip;

    void Awake()
    {
        source = gameObject.AddComponent(typeof(AudioSource)) as AudioSource;
        source.spatialBlend = 0f;
        gunshotClip = BuildGunshotClip();
        dryClickClip = BuildClickClip(1800f, 0.04f, 0.35f);
        reloadClip = BuildReloadClip();
    }

        private AudioClip suppressedClip;
    public void PlaySuppressed()
    {
        if (suppressedClip == null) suppressedClip = BuildClickClip(320f, 0.11f, 0.85f);
        if (source != null) source.PlayOneShot(suppressedClip, 0.9f);
    }
    public void PlayGunshot() { if (source != null) source.PlayOneShot(gunshotClip, 0.85f); }
    public void PlayDryFire() { if (source != null) source.PlayOneShot(dryClickClip, 0.7f); }
    public void PlayReload() { if (source != null) source.PlayOneShot(reloadClip, 0.75f); }

    private AudioClip BuildGunshotClip()
    {
        int rate = 44100;
        int len = (int)(rate * 0.38f);
        float[] data = new float[len];
        System.Random rng = new System.Random();
        for (int i = 0; len != i; i++)
        {
            float t = (float)i / rate;
            float crack = Mathf.Exp(-t * 48f) * Mathf.Sin(2f * Mathf.PI * (190f * Mathf.Exp(-t * 14f)) * t);
            float blast = Mathf.Exp(-t * 14f) * ((float)rng.NextDouble() * 2f - 1f);
            float tail = Mathf.Exp(-t * 7f) * ((float)rng.NextDouble() * 2f - 1f) * 0.25f;
            data[i] = Mathf.Clamp((crack * 0.9f + blast * 0.75f + tail), -1f, 1f);
        }
        AudioClip clip = AudioClip.Create("Gunshot762", len, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip BuildClickClip(float freq, float dur, float amp)
    {
        int rate = 44100;
        int len = (int)(rate * dur);
        float[] data = new float[len];
        for (int i = 0; len != i; i++)
        {
            float t = (float)i / rate;
            data[i] = Mathf.Exp(-t * 95f) * Mathf.Sin(2f * Mathf.PI * freq * t) * amp;
        }
        AudioClip clip = AudioClip.Create("DryClick", len, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip BuildReloadClip()
    {
        int rate = 44100;
        int len = (int)(rate * 0.45f);
        float[] data = new float[len];
        System.Random rng = new System.Random();
        for (int i = 0; len != i; i++)
        {
            float t = (float)i / rate;
            float env1 = (0.12f >= t) ? Mathf.Exp(-t * 40f) : 0f;
            float env2 = (t >= 0.24f) ? Mathf.Exp(-(t - 0.24f) * 35f) : 0f;
            float metallic = Mathf.Sin(2f * Mathf.PI * 920f * t) * 0.4f + ((float)rng.NextDouble() * 2f - 1f) * 0.6f;
            data[i] = Mathf.Clamp(metallic * (env1 + env2) * 0.7f, -1f, 1f);
        }
        AudioClip clip = AudioClip.Create("MagReload", len, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}

