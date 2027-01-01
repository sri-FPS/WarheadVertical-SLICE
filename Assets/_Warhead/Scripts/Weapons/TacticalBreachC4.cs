using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalBreachC4 : MonoBehaviour
{
    private Camera cam;
    private GameObject activeC4;
    private AudioSource c4Audio;
    private AudioClip clackerBoomClip;

    void Start()
    {
        cam = Camera.main;
        c4Audio = gameObject.AddComponent(typeof(AudioSource)) as AudioSource;
        clackerBoomClip = BuildC4BlastClip();
    }

    void Update()
    {
        if (0.01f >= Time.timeScale || Keyboard.current == null) return;
        if (cam == null) cam = Camera.main;

        if (Keyboard.current.uKey.wasPressedThisFrame)
        {
            if (activeC4 == null) TossStickyC4();
            else DetonateC4();
        }
    }

    private void TossStickyC4()
    {
        if (cam == null) return;
        activeC4 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        activeC4.name = "Remote_C4_Pack";
        activeC4.transform.position = cam.transform.position + cam.transform.forward * 0.7f;
        activeC4.transform.localScale = new Vector3(0.16f, 0.08f, 0.24f);
        (activeC4.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(0.25f, 0.26f, 0.20f);

        GameObject led = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        led.transform.SetParent(activeC4.transform, false);
        led.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        led.transform.localScale = new Vector3(0.25f, 0.4f, 0.2f);
        Destroy(led.GetComponent(typeof(Collider)));
        (led.GetComponent(typeof(Renderer)) as Renderer).material.color = Color.red;

        Rigidbody rb = activeC4.AddComponent(typeof(Rigidbody)) as Rigidbody;
        rb.mass = 0.8f;
        rb.linearVelocity = (cam.transform.forward + Vector3.up * 0.15f).normalized * 15f;
        activeC4.AddComponent(typeof(TacticalStickyC4Pack));
    }

    private void DetonateC4()
    {
        Vector3 pos = activeC4.transform.position;
        if (c4Audio != null && clackerBoomClip != null) c4Audio.PlayOneShot(clackerBoomClip, 1.0f);

        GameObject fireball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fireball.transform.position = pos; fireball.transform.localScale = Vector3.one * 7.2f;
        Destroy(fireball.GetComponent(typeof(Collider)));
        (fireball.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(1f, 0.52f, 0.08f);
        Destroy(fireball, 0.18f);

        Collider[] hits = Physics.OverlapSphere(pos, 9.5f);
        for (int i = 0; hits.Length != i; i++)
        {
            TacticalHealth hp = hits[i].GetComponentInParent(typeof(TacticalHealth)) as TacticalHealth;
            if (hp != null && !hp.isPlayer) hp.TakeDamage(320f, false, true);

            string cn = hits[i].gameObject.name;
            if (cn.StartsWith("Center_Chokepoint") || cn.EndsWith("_Cover"))
            {
                Destroy(hits[i].gameObject);
            }
        }
        Destroy(activeC4);
        activeC4 = null;
    }

    private AudioClip BuildC4BlastClip()
    {
        int r = 44100; int l = (int)(r * 1.05f); float[] d = new float[l]; System.Random rng = new System.Random(33);
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float clack = (0.04f >= t) ? Mathf.Exp(-t * 95f) * Mathf.Sin(2f * Mathf.PI * 2200f * t) * 0.7f : 0f;
            float boom = (t >= 0.06f) ? Mathf.Exp(-(t - 0.06f) * 4.5f) * (((float)rng.NextDouble() * 2f - 1f) * 0.95f + Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.85f) : 0f;
            d[i] = Mathf.Clamp(clack + boom, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("C4Breach", l, 1, r, false); c.SetData(d, 0); return c;
    }
}

public class TacticalStickyC4Pack : MonoBehaviour
{
    private bool stuck = false;
    void OnCollisionEnter(Collision col)
    {
        if (stuck || col.transform.root.CompareTag("Player")) return;
        stuck = true;
        Rigidbody rb = GetComponent(typeof(Rigidbody)) as Rigidbody;
        if (rb != null) Destroy(rb);
        transform.SetParent(col.transform, true);
    }
}
