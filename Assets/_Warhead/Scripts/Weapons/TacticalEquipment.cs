using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalEquipment : MonoBehaviour
{
    public Camera playerCamera;
    public Transform weaponSwayTransform;
    public float throwSpeed = 24f;
    public float meleeRange = 2.5f;
    public float meleeDamage = 100f;

    private GameObject knifeModel;
    private float meleeTimer = 0f;
    private float grenadeCooldown = 0f;
    private bool isCookingFrag = false;
    private float cookedTime = 0f;
    private float maxFuseTime = 3.2f;

    private AudioSource equipAudio;
    private AudioClip explosionClip;
    private AudioClip slashClip;
    private AudioClip pinClip;
    private PhysicsMaterial heavyFragMat;

    void Start()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        equipAudio = gameObject.AddComponent(typeof(AudioSource)) as AudioSource;
        explosionClip = BuildExplosionClip();
        slashClip = BuildWhooshClip();
        pinClip = BuildPinPullClip();

        heavyFragMat = new PhysicsMaterial("HeavyFrag");
        heavyFragMat.bounciness = 0.18f;
        heavyFragMat.dynamicFriction = 0.75f;
        heavyFragMat.staticFriction = 0.8f;
        heavyFragMat.bounceCombine = PhysicsMaterialCombine.Minimum;

        BuildCombatKnifeModel();
    }

    private void BuildCombatKnifeModel()
    {
        knifeModel = new GameObject("TacticalCombatKnife");
        knifeModel.layer = gameObject.layer;
        knifeModel.transform.SetParent(playerCamera.transform, false);

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        handle.layer = gameObject.layer; handle.transform.SetParent(knifeModel.transform, false);
        handle.transform.localPosition = Vector3.zero;
        handle.transform.localScale = new Vector3(0.026f, 0.034f, 0.13f);
        Destroy(handle.GetComponent(typeof(Collider)));
        (handle.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(0.08f, 0.08f, 0.08f);

        GameObject guard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        guard.layer = gameObject.layer; guard.transform.SetParent(knifeModel.transform, false);
        guard.transform.localPosition = new Vector3(0f, 0f, 0.07f);
        guard.transform.localScale = new Vector3(0.032f, 0.068f, 0.012f);
        Destroy(guard.GetComponent(typeof(Collider)));
        (guard.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(0.18f, 0.18f, 0.18f);

        GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blade.layer = gameObject.layer; blade.transform.SetParent(knifeModel.transform, false);
        blade.transform.localPosition = new Vector3(0f, 0.004f, 0.18f);
        blade.transform.localScale = new Vector3(0.008f, 0.036f, 0.21f);
        Destroy(blade.GetComponent(typeof(Collider)));
        (blade.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(0.72f, 0.75f, 0.78f);

        knifeModel.SetActive(false);
    }
    void Update()
    {
        if (0.01f >= Time.timeScale || Keyboard.current == null || playerCamera == null) return;
        if (grenadeCooldown > 0f) grenadeCooldown = Mathf.Max(0f, grenadeCooldown - Time.deltaTime);

        if (Keyboard.current.gKey.wasPressedThisFrame && 0f >= grenadeCooldown && !isCookingFrag)
        {
            isCookingFrag = true;
            cookedTime = 0f;
            if (equipAudio != null && pinClip != null) equipAudio.PlayOneShot(pinClip, 0.8f);
        }

        if (isCookingFrag)
        {
            cookedTime += Time.deltaTime;
            if (Keyboard.current.gKey.wasReleasedThisFrame || cookedTime >= (maxFuseTime - 0.15f))
            {
                float remainingFuse = Mathf.Max(0.15f, maxFuseTime - cookedTime);
                ThrowFragGrenade(remainingFuse);
                BroadcastCallout("OPERATOR (YOU): \"FRAG OUT!!\"");
                isCookingFrag = false;
                grenadeCooldown = 0.75f;
            }
        }

        if (Keyboard.current.xKey.wasPressedThisFrame && 0f >= grenadeCooldown)
        {
            grenadeCooldown = 0.85f;
            ThrowFlashbang();
            BroadcastCallout("OPERATOR (YOU): \"FLASHBANG OUT!!\"");
        }

        if (Keyboard.current.vKey.wasPressedThisFrame && 0f >= meleeTimer)
        {
            meleeTimer = 0.32f;
            if (knifeModel != null) { knifeModel.layer = gameObject.layer; knifeModel.SetActive(true); }
            if (equipAudio != null && slashClip != null) equipAudio.PlayOneShot(slashClip, 0.85f);
            ExecuteMeleeStrike();
        }

        if (meleeTimer > 0f)
        {
            meleeTimer = Mathf.Max(0f, meleeTimer - Time.deltaTime);
            float p = 1f - (meleeTimer / 0.32f);
            if (weaponSwayTransform != null) weaponSwayTransform.localPosition += new Vector3(0f, -Mathf.Sin(p * Mathf.PI) * 0.18f, 0f);
            if (knifeModel != null)
            {
                float slashX = Mathf.Lerp(0.28f, -0.26f, p);
                float slashZ = 0.34f + Mathf.Sin(p * Mathf.PI) * 0.16f;
                knifeModel.transform.localPosition = new Vector3(slashX, -0.10f, slashZ);
                knifeModel.transform.localEulerAngles = new Vector3(12f, Mathf.Lerp(-38f, 45f, p), -65f);
                if (0f >= meleeTimer) knifeModel.SetActive(false);
            }
        }
    }

    private void BroadcastCallout(string line)
    {
        TacticalFireSupport fs = FindAnyObjectByType(typeof(TacticalFireSupport)) as TacticalFireSupport;
        if (fs != null) fs.BroadcastFragOut(line, true);
    }

    private void ExecuteMeleeStrike()
    {
        if (Physics.SphereCast(playerCamera.transform.position, 0.32f, playerCamera.transform.forward, out RaycastHit hit, meleeRange, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.root.GetComponent(typeof(TacticalPlayerController)) == null)
            {
                TacticalHealth hp = hit.collider.GetComponentInParent(typeof(TacticalHealth)) as TacticalHealth;
                if (hp != null) hp.TakeDamage(meleeDamage, true, true);
                Rigidbody rb = hit.collider.attachedRigidbody;
                if (rb != null) rb.AddForce(playerCamera.transform.forward * 10f, ForceMode.Impulse);
            }
        }
    }
    private void ThrowFragGrenade(float fuseLeft)
    {
        GameObject frag = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        frag.name = "Shivalik_Frag";
        frag.transform.position = playerCamera.transform.position + playerCamera.transform.forward * 0.65f + playerCamera.transform.right * 0.15f;
        frag.transform.localScale = new Vector3(0.09f, 0.08f, 0.09f);
        Collider col = frag.GetComponent(typeof(Collider)) as Collider;
        if (col != null) col.material = heavyFragMat;
        (frag.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(0.16f, 0.23f, 0.14f);

        Rigidbody rb = frag.AddComponent(typeof(Rigidbody)) as Rigidbody;
        rb.mass = 1.2f; rb.linearDamping = 0.25f; rb.angularDamping = 1.8f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.linearVelocity = (playerCamera.transform.forward + Vector3.up * 0.14f).normalized * throwSpeed;
        rb.angularVelocity = new Vector3(8f, 3f, 5f);

        TacticalFragFuse fuse = frag.AddComponent(typeof(TacticalFragFuse)) as TacticalFragFuse;
        fuse.InitFuse(fuseLeft, 8.5f, 180f, equipAudio, explosionClip);
    }

    private void ThrowFlashbang()
    {
        GameObject fb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        fb.name = "Tactical_Flashbang";
        fb.transform.position = playerCamera.transform.position + playerCamera.transform.forward * 0.65f;
        fb.transform.localScale = new Vector3(0.07f, 0.075f, 0.07f);
        (fb.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(0.75f, 0.78f, 0.8f);
        Rigidbody rb = fb.AddComponent(typeof(Rigidbody)) as Rigidbody;
        rb.mass = 0.6f; rb.linearVelocity = (playerCamera.transform.forward + Vector3.up * 0.12f).normalized * (throwSpeed * 1.05f);
        TacticalFlashFuse ff = fb.AddComponent(typeof(TacticalFlashFuse)) as TacticalFlashFuse;
        ff.InitFlash(1.6f, 12f, equipAudio, pinClip);
    }

    private AudioClip BuildWhooshClip()
    {
        int r = 44100; int l = (int)(r * 0.16f); float[] d = new float[l]; System.Random rng = new System.Random();
        for (int i = 0; l != i; i++) { float t = (float)i / r; d[i] = Mathf.Sin(t / 0.16f * Mathf.PI) * ((float)rng.NextDouble() * 2f - 1f) * 0.55f; }
        AudioClip c = AudioClip.Create("KnifeSlash", l, 1, r, false); c.SetData(d, 0); return c;
    }

    private AudioClip BuildPinPullClip()
    {
        int r = 44100; int l = (int)(r * 0.09f); float[] d = new float[l];
        for (int i = 0; l != i; i++) { float t = (float)i / r; d[i] = Mathf.Exp(-t * 65f) * Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.6f; }
        AudioClip c = AudioClip.Create("PinRing", l, 1, r, false); c.SetData(d, 0); return c;
    }

    private AudioClip BuildExplosionClip()
    {
        int r = 44100; int l = (int)(r * 1.0f); float[] d = new float[l]; System.Random rng = new System.Random();
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float boom = Mathf.Exp(-t * 9f) * Mathf.Sin(2f * Mathf.PI * (68f * Mathf.Exp(-t * 3f)) * t);
            float rumble = Mathf.Exp(-t * 3.8f) * ((float)rng.NextDouble() * 2f - 1f);
            d[i] = Mathf.Clamp(boom * 0.95f + rumble * 0.85f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("FragBoom", l, 1, r, false); c.SetData(d, 0); return c;
    }
}

public class TacticalFlashFuse : MonoBehaviour
{
    private float fuse; private float rad; private AudioSource src; private AudioClip bang;
    public void InitFlash(float t, float r, AudioSource s, AudioClip c) { fuse = t; rad = r; src = s; bang = c; }
    void Update() { fuse -= Time.deltaTime; if (0f >= fuse) PopFlash(); }
    private void PopFlash()
    {
        if (src != null && bang != null) src.PlayOneShot(bang, 1.2f);
        GameObject burst = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        burst.transform.position = transform.position; burst.transform.localScale = Vector3.one * 5.5f;
        Destroy(burst.GetComponent(typeof(Collider)));
        (burst.GetComponent(typeof(Renderer)) as Renderer).material.color = Color.white;
        Destroy(burst, 0.12f);
        Collider[] cols = Physics.OverlapSphere(transform.position, rad);
        for (int i = 0; cols.Length != i; i++)
        {
            TacticalEnemyAI ai = cols[i].GetComponentInParent(typeof(TacticalEnemyAI)) as TacticalEnemyAI;
            if (ai != null) ai.ApplyStun(4.5f);
        }
        Destroy(gameObject);
    }
}

public class TacticalFragFuse : MonoBehaviour
{
    private float fuse; private float radius; private float maxDmg;
    private AudioSource audioSrc; private AudioClip clip; private Rigidbody rb; public bool byPlayerOwner = true;
    public void InitFuse(float t, float r, float d, AudioSource src, AudioClip c)
    {
        fuse = t; radius = r; maxDmg = d; audioSrc = src; clip = c;
        rb = GetComponent(typeof(Rigidbody)) as Rigidbody;
    }
    void FixedUpdate() { if (rb != null) rb.AddForce(Vector3.down * 14f, ForceMode.Acceleration); }
    void Update() { fuse -= Time.deltaTime; if (0f >= fuse) Detonate(); }
    private void Detonate()
    {
        if (audioSrc != null && clip != null) audioSrc.PlayOneShot(clip, 1f);
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.transform.position = transform.position; flash.transform.localScale = Vector3.one * 4.5f;
        Destroy(flash.GetComponent(typeof(Collider)));
        (flash.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(1f, 0.45f, 0.05f);
        Destroy(flash, 0.14f);
        Collider[] hits = Physics.OverlapSphere(transform.position, radius);
        for (int i = 0; hits.Length != i; i++)
        {
            TacticalHealth hp = hits[i].GetComponentInParent(typeof(TacticalHealth)) as TacticalHealth;
            if (hp != null && !hp.isPlayer) hp.TakeDamage(maxDmg * Mathf.Clamp01(1f - (Vector3.Distance(transform.position, hp.transform.position) / radius)), false, byPlayerOwner);
            Rigidbody hRb = hits[i].attachedRigidbody;
            if (hRb != null) hRb.AddExplosionForce(520f, transform.position, radius);
        }
        Destroy(gameObject);
    }
}

