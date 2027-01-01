using UnityEngine;

public class TacticalAudioSynth : MonoBehaviour
{
    private AudioSource source;
    private AudioClip gunshotClip;
    private AudioClip suppressedClip;
    private AudioClip dryClickClip;
    private AudioClip reloadClip;

    void Awake()
    {
        source = gameObject.AddComponent(typeof(AudioSource)) as AudioSource;
        source.spatialBlend = 0f;
        gunshotClip = BuildGunshotClip();
        suppressedClip = BuildTacticalSuppressorClip();
        dryClickClip = BuildClickClip(1800f, 0.04f, 0.45f);
        reloadClip = BuildReloadClip();
    }

    public void PlayGunshot() { if (source != null) { source.pitch = Random.Range(0.96f, 1.04f); source.PlayOneShot(gunshotClip, 0.88f); } }
    public void PlaySuppressed() { if (source != null) { source.pitch = Random.Range(0.95f, 1.05f); source.PlayOneShot(suppressedClip, 1.0f); } }
    public void PlayDryFire() { if (source != null) { source.pitch = 1f; source.PlayOneShot(dryClickClip, 0.75f); } }
    public void PlayReload() { if (source != null) { source.pitch = 1f; source.PlayOneShot(reloadClip, 0.8f); } }

    private AudioClip BuildTacticalSuppressorClip()
    {
        int rate = 44100; int len = (int)(rate * 0.19f); float[] data = new float[len];
        System.Random rng = new System.Random(101);
        for (int i = 0; len != i; i++)
        {
            float t = (float)i / rate;
            float subThump = Mathf.Exp(-t * 42f) * Mathf.Sin(2f * Mathf.PI * (135f * Mathf.Exp(-t * 8f)) * t);
            float gasSnap = Mathf.Exp(-t * 55f) * ((float)rng.NextDouble() * 2f - 1f);
            float boltClack = (t >= 0.022f) ? Mathf.Exp(-(t - 0.022f) * 85f) * (Mathf.Sin(2f * Mathf.PI * 1650f * t) * 0.45f + ((float)rng.NextDouble() * 2f - 1f) * 0.55f) : 0f;
            data[i] = Mathf.Clamp((subThump * 0.95f + gasSnap * 0.90f + boltClack * 0.75f) * 1.15f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("Suppressed762", len, 1, rate, false); c.SetData(data, 0); return c;
    }

    private AudioClip BuildGunshotClip()
    {
        int rate = 44100; int len = (int)(rate * 0.38f); float[] data = new float[len];
        System.Random rng = new System.Random();
        for (int i = 0; len != i; i++)
        {
            float t = (float)i / rate;
            float crack = Mathf.Exp(-t * 48f) * Mathf.Sin(2f * Mathf.PI * (190f * Mathf.Exp(-t * 14f)) * t);
            float blast = Mathf.Exp(-t * 14f) * ((float)rng.NextDouble() * 2f - 1f);
            float tail = Mathf.Exp(-t * 7f) * ((float)rng.NextDouble() * 2f - 1f) * 0.25f;
            data[i] = Mathf.Clamp((crack * 0.9f + blast * 0.75f + tail), -1f, 1f);
        }
        AudioClip c = AudioClip.Create("Gunshot762", len, 1, rate, false); c.SetData(data, 0); return c;
    }

    private AudioClip BuildClickClip(float freq, float dur, float amp)
    {
        int rate = 44100; int len = (int)(rate * dur); float[] data = new float[len];
        for (int i = 0; len != i; i++) { float t = (float)i / rate; data[i] = Mathf.Exp(-t * 95f) * Mathf.Sin(2f * Mathf.PI * freq * t) * amp; }
        AudioClip c = AudioClip.Create("DryClick", len, 1, rate, false); c.SetData(data, 0); return c;
    }

    private AudioClip BuildReloadClip()
    {
        int rate = 44100; int len = (int)(rate * 0.45f); float[] data = new float[len]; System.Random rng = new System.Random();
        for (int i = 0; len != i; i++)
        {
            float t = (float)i / rate;
            float env = ((0.12f >= t) ? Mathf.Exp(-t * 40f) : 0f) + ((t >= 0.24f) ? Mathf.Exp(-(t - 0.24f) * 35f) : 0f);
            data[i] = Mathf.Clamp((Mathf.Sin(2f * Mathf.PI * 920f * t) * 0.4f + ((float)rng.NextDouble() * 2f - 1f) * 0.6f) * env * 0.7f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("MagReload", len, 1, rate, false); c.SetData(data, 0); return c;
    }
}
