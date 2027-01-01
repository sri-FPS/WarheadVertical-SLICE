using UnityEngine;

public class TacticalFootstepFoley : MonoBehaviour
{
    private TacticalPlayerController player;
    private CharacterController cc;
    private AudioSource stepSource;
    private AudioClip bootClip;
    private float stepTimer = 0f;

    void Start()
    {
        player = GetComponent(typeof(TacticalPlayerController)) as TacticalPlayerController;
        cc = GetComponent(typeof(CharacterController)) as CharacterController;
        stepSource = gameObject.AddComponent(typeof(AudioSource)) as AudioSource;
        stepSource.spatialBlend = 0f;
        bootClip = BuildBootStepClip();
    }

    void Update()
    {
        if (player == null || cc == null || player.IsMounted || player.IsSliding) return;
        Vector3 horizVel = new Vector3(cc.velocity.x, 0f, cc.velocity.z);
        float speed = horizVel.magnitude;
        if (1.2f >= speed || !cc.isGrounded) { stepTimer = 0.15f; return; }

        float interval = player.IsTacSprinting ? 0.27f : (player.IsSprinting ? 0.34f : 0.48f);
        stepTimer -= Time.deltaTime;
        if (0f >= stepTimer)
        {
            stepTimer = interval;
            if (stepSource != null && bootClip != null)
            {
                stepSource.pitch = Random.Range(0.92f, 1.08f);
                stepSource.PlayOneShot(bootClip, player.IsSprinting ? 0.45f : 0.28f);
            }
        }
    }

    private AudioClip BuildBootStepClip()
    {
        int r = 44100; int l = (int)(r * 0.08f); float[] d = new float[l]; System.Random rng = new System.Random();
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float thud = Mathf.Exp(-t * 50f) * Mathf.Sin(2f * Mathf.PI * 95f * t);
            float crunch = Mathf.Exp(-t * 65f) * ((float)rng.NextDouble() * 2f - 1f) * 0.65f;
            d[i] = Mathf.Clamp((thud * 0.7f + crunch) * 0.8f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("BootCrunch", l, 1, r, false); c.SetData(d, 0); return c;
    }
}
