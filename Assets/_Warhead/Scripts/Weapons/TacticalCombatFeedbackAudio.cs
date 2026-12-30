using UnityEngine;

public class TacticalCombatFeedbackAudio : MonoBehaviour
{
    private AudioSource src;
    private AudioClip fleshHitClip;
    private AudioClip armorHitClip;
    private AudioClip armorBreakClip;
    private AudioClip headshotClip;
    private AudioClip plateInsertClip;

    void Awake()
    {
        src = gameObject.AddComponent(typeof(AudioSource)) as AudioSource;
        src.spatialBlend = 0f;
        fleshHitClip = MakeThud(160f, 0.065f, 0.75f);
        armorHitClip = MakeMetallicHit(1450f, 0.09f);
        armorBreakClip = MakeArmorShatter();
        headshotClip = MakeHeadshotDing();
        plateInsertClip = MakePlateZip();
    }

    public void PlayFleshHit() { if (src != null) src.PlayOneShot(fleshHitClip, 0.85f); }
    public void PlayArmorHit() { if (src != null) src.PlayOneShot(armorHitClip, 0.9f); }
    public void PlayArmorBreak() { if (src != null) src.PlayOneShot(armorBreakClip, 1.0f); }
    public void PlayHeadshot() { if (src != null) src.PlayOneShot(headshotClip, 1.0f); }
    public void PlayPlateInsert() { if (src != null) src.PlayOneShot(plateInsertClip, 0.85f); }

    private AudioClip MakeThud(float freq, float dur, float amp)
    {
        int r = 44100; int l = (int)(r * dur); float[] d = new float[l]; System.Random rng = new System.Random();
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float punch = Mathf.Exp(-t * 55f) * Mathf.Sin(2f * Mathf.PI * freq * t);
            float snap = Mathf.Exp(-t * 90f) * ((float)rng.NextDouble() * 2f - 1f) * 0.5f;
            d[i] = Mathf.Clamp((punch + snap) * amp, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("FleshHit", l, 1, r, false); c.SetData(d, 0); return c;
    }

    private AudioClip MakeMetallicHit(float freq, float dur)
    {
        int r = 44100; int l = (int)(r * dur); float[] d = new float[l]; System.Random rng = new System.Random();
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float clang = Mathf.Exp(-t * 42f) * (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * (freq * 1.62f) * t) * 0.4f);
            float grit = Mathf.Exp(-t * 70f) * ((float)rng.NextDouble() * 2f - 1f) * 0.45f;
            d[i] = Mathf.Clamp(clang + grit, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("ArmorClank", l, 1, r, false); c.SetData(d, 0); return c;
    }

    private AudioClip MakeArmorShatter()
    {
        int r = 44100; int l = (int)(r * 0.28f); float[] d = new float[l]; System.Random rng = new System.Random();
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float crack1 = Mathf.Exp(-t * 28f) * ((float)rng.NextDouble() * 2f - 1f);
            float ring = Mathf.Exp(-t * 18f) * Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.5f;
            float crunch = (t >= 0.06f) ? Mathf.Exp(-(t - 0.06f) * 24f) * ((float)rng.NextDouble() * 2f - 1f) * 0.8f : 0f;
            d[i] = Mathf.Clamp((crack1 * 0.8f + ring + crunch) * 0.9f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("VestShatter", l, 1, r, false); c.SetData(d, 0); return c;
    }

    private AudioClip MakeHeadshotDing()
    {
        int r = 44100; int l = (int)(r * 0.22f); float[] d = new float[l];
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float bell = Mathf.Exp(-t * 20f) * (Mathf.Sin(2f * Mathf.PI * 2350f * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * 3520f * t) * 0.35f);
            d[i] = Mathf.Clamp(bell * 0.9f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("HeadshotDing", l, 1, r, false); c.SetData(d, 0); return c;
    }

    private AudioClip MakePlateZip()
    {
        int r = 44100; int l = (int)(r * 0.25f); float[] d = new float[l]; System.Random rng = new System.Random();
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float slide = Mathf.Sin((t / 0.25f) * Mathf.PI) * ((float)rng.NextDouble() * 2f - 1f) * 0.45f;
            float thump = (t >= 0.18f) ? Mathf.Exp(-(t - 0.18f) * 60f) * Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.8f : 0f;
            d[i] = Mathf.Clamp(slide + thump, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("PlateZip", l, 1, r, false); c.SetData(d, 0); return c;
    }
}
