using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalAirDefenseSystem : MonoBehaviour
{
    public Vector3 samPos = new Vector3(9.5f, 0f, -5.5f);
    public float chopperMaxHP = 600f;

    private GameObject samRoot;
    private Transform samTurretHead;
    private Transform samOpticCamAnchor;
    private Transform samMuzzle;

    private GameObject chopper;
    private Transform mainRotor;
    private float chopperHP = 600f;
    private float chopperOrbitAngle = 0f;
    private float chopperDownTimer = 0f;
    private float chopperNextBurst = 2f;

    private Transform player;
    private TacticalPlayerController playerCtrl;
    private TacticalWeaponHolder weaponHolder;
    private Camera mainCam;

    private bool isManned = false; public bool IsSAMManned { get { return isManned; } }
    private float samYaw = 0f;
    private float samPitch = 24f;
    private float lockProgress = 0f;
    private float missileCooldown = 0f;
    private AudioSource samAudio;
    private AudioClip lockToneClip;
    private AudioClip missileLaunchClip;
    private GUIStyle flirStyle;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerCtrl = p.GetComponent(typeof(TacticalPlayerController)) as TacticalPlayerController;
            weaponHolder = p.GetComponentInChildren(typeof(TacticalWeaponHolder), true) as TacticalWeaponHolder;
        }
        mainCam = Camera.main;
        samAudio = gameObject.AddComponent(typeof(AudioSource)) as AudioSource;
        lockToneClip = BuildBeepClip(1650f, 0.08f);
        missileLaunchClip = BuildLaunchRoarClip();

        BuildGroundedAkashSAM();
        BuildHostileAttackChopper();
    }

    private GameObject Part(PrimitiveType pt, Transform p, string n, Vector3 pos, Vector3 rot, Vector3 scl, Color col, bool keepCol)
    {
        GameObject g = GameObject.CreatePrimitive(pt);
        g.name = n; g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localEulerAngles = rot; g.transform.localScale = scl;
        if (!keepCol) Destroy(g.GetComponent(typeof(Collider)));
        (g.GetComponent(typeof(Renderer)) as Renderer).material.color = col;
        return g;
    }

    private void BuildGroundedAkashSAM()
    {
        Color olive = new Color(0.20f, 0.25f, 0.17f);
        Color darkSteel = new Color(0.11f, 0.12f, 0.13f);
        Color missileWhite = new Color(0.78f, 0.80f, 0.78f);
        Color tipRed = new Color(0.85f, 0.18f, 0.14f);

        samRoot = new GameObject("Akash_SAM_GroundedBattery");
        samRoot.transform.position = new Vector3(samPos.x, 0f, samPos.z);

        Part(PrimitiveType.Cube, samRoot.transform, "TrailerBed", new Vector3(0f, 0.45f, 0f), Vector3.zero, new Vector3(2.4f, 0.42f, 3.4f), olive, true);
        Part(PrimitiveType.Cube, samRoot.transform, "OutriggerL", new Vector3(-1.35f, 0.2f, 0f), Vector3.zero, new Vector3(0.4f, 0.4f, 2.8f), darkSteel, false);
        Part(PrimitiveType.Cube, samRoot.transform, "OutriggerR", new Vector3(1.35f, 0.2f, 0f), Vector3.zero, new Vector3(0.4f, 0.4f, 2.8f), darkSteel, false);
        Part(PrimitiveType.Cylinder, samRoot.transform, "TurretRing", new Vector3(0f, 0.82f, 0f), Vector3.zero, new Vector3(1.3f, 0.18f, 1.3f), darkSteel, false);

        GameObject head = new GameObject("SAM_SwivelHead");
        head.transform.SetParent(samRoot.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        samTurretHead = head.transform;

        Part(PrimitiveType.Cube, samTurretHead, "RadarPod", new Vector3(0f, 0f, -0.15f), Vector3.zero, new Vector3(0.85f, 0.55f, 0.9f), olive, false);
        for (int m = -1; 2 != m; m++)
        {
            Part(PrimitiveType.Cylinder, samTurretHead, "AkashMissile_" + m, new Vector3(m * 0.42f, 0.36f, 0.25f), new Vector3(90f, 0f, 0f), new Vector3(0.18f, 1.15f, 0.18f), missileWhite, false);
            Part(PrimitiveType.Sphere, samTurretHead, "NoseCone_" + m, new Vector3(m * 0.42f, 0.36f, 1.40f), Vector3.zero, new Vector3(0.18f, 0.18f, 0.34f), tipRed, false);
        }

        Part(PrimitiveType.Cube, samTurretHead, "FLIR_SensorPod", new Vector3(0f, 0.68f, 0.55f), Vector3.zero, new Vector3(0.28f, 0.24f, 0.36f), darkSteel, false);
        GameObject camAnchor = new GameObject("SAM_FLIR_OpticLens");
        camAnchor.transform.SetParent(samTurretHead, false);
        camAnchor.transform.localPosition = new Vector3(0f, 0.72f, 1.48f);
        samOpticCamAnchor = camAnchor.transform;

        GameObject muz = new GameObject("SAM_LaunchPoint");
        muz.transform.SetParent(samTurretHead, false);
        muz.transform.localPosition = new Vector3(0f, 0.36f, 1.65f);
        samMuzzle = muz.transform;
    }
    private void BuildHostileAttackChopper()
    {
        Color gunshipGray = new Color(0.17f, 0.19f, 0.20f);
        Color canopyTint = new Color(0.85f, 0.35f, 0.12f);

        chopper = new GameObject("Hostile_Attack_Gunship");
        chopper.transform.position = new Vector3(0f, 22f, 22f);
        TacticalVehicleHitbox vhb = chopper.AddComponent(typeof(TacticalVehicleHitbox)) as TacticalVehicleHitbox;
        vhb.airSystem = this; vhb.isChopper = true; vhb.armorDamageScale = 0.45f;

        Part(PrimitiveType.Cube, chopper.transform, "Fuselage", Vector3.zero, Vector3.zero, new Vector3(1.9f, 1.7f, 5.6f), gunshipGray, true);
        Part(PrimitiveType.Cube, chopper.transform, "CockpitGlass", new Vector3(0f, 0.15f, 2.5f), new Vector3(18f, 0f, 0f), new Vector3(1.5f, 1.1f, 1.4f), canopyTint, true);
        Part(PrimitiveType.Cube, chopper.transform, "StubWings", new Vector3(0f, -0.1f, 0.4f), Vector3.zero, new Vector3(4.8f, 0.22f, 1.1f), gunshipGray, true);
        Part(PrimitiveType.Cube, chopper.transform, "TailBoom", new Vector3(0f, 0.3f, -4.6f), Vector3.zero, new Vector3(0.55f, 0.65f, 4.4f), gunshipGray, true);

        GameObject rotorHub = new GameObject("MainRotorHub");
        rotorHub.transform.SetParent(chopper.transform, false);
        rotorHub.transform.localPosition = new Vector3(0f, 1.15f, 0.3f);
        mainRotor = rotorHub.transform;
        Part(PrimitiveType.Cube, mainRotor, "Blade1", Vector3.zero, Vector3.zero, new Vector3(9.5f, 0.06f, 0.32f), Color.black, false);
        Part(PrimitiveType.Cube, mainRotor, "Blade2", Vector3.zero, new Vector3(0f, 90f, 0f), new Vector3(9.5f, 0.06f, 0.32f), Color.black, false);

        AudioSource rotorSrc = chopper.AddComponent(typeof(AudioSource)) as AudioSource;
        rotorSrc.clip = BuildRotorLoopClip();
        rotorSrc.loop = true;
        rotorSrc.spatialBlend = 1.0f;
        rotorSrc.minDistance = 12f;
        rotorSrc.maxDistance = 95f;
        rotorSrc.volume = 0.85f;
        rotorSrc.Play();
    }

    public void DamageChopper(float dmg)
    {
        if (chopperDownTimer > 0f) return;
        chopperHP -= dmg;
        if (0f >= chopperHP)
        {
            chopperDownTimer = 14f;
            GameObject boom = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boom.transform.position = chopper.transform.position; boom.transform.localScale = Vector3.one * 9f;
            Destroy(boom.GetComponent(typeof(Collider)));
            (boom.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(1f, 0.5f, 0.1f);
            Destroy(boom, 0.25f);
            if (samAudio != null && missileLaunchClip != null) samAudio.PlayOneShot(missileLaunchClip, 1.0f);
            chopper.SetActive(false);

            if (player != null)
            {
                TacticalHealth pHp = player.GetComponent(typeof(TacticalHealth)) as TacticalHealth;
                if (pHp != null) pHp.TriggerAttackerFeedback(2, true, true);
            }
        }
    }

    void Update()
    {
        if (0.01f >= Time.timeScale || player == null || Keyboard.current == null || Mouse.current == null) return;
        UpdateChopperFlight();

        if (missileCooldown > 0f) missileCooldown -= Time.deltaTime;
        float dist = Vector3.Distance(player.position, samPos);
        if (Keyboard.current.mKey.wasPressedThisFrame && (isManned || 3.4f >= dist))
        {
            SetSAMManned(!isManned);
            return;
        }
        if (!isManned) return;

        bool zoom = Mouse.current.rightButton.isPressed;
        Vector2 md = Mouse.current.delta.ReadValue() * (zoom ? 0.07f : 0.13f);
        samYaw += md.x;
        samPitch = Mathf.Clamp(samPitch + md.y, -12f, 75f);
        samTurretHead.localRotation = Quaternion.Euler(-samPitch, samYaw, 0f);

        player.position = samPos + new Vector3(0f, 0.1f, -2.1f);
        if (mainCam != null && samOpticCamAnchor != null)
        {
            mainCam.transform.position = samOpticCamAnchor.position;
            mainCam.transform.rotation = Quaternion.LookRotation(samOpticCamAnchor.forward, Vector3.up);
            mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, zoom ? 28f : 56f, Time.deltaTime * 12f);
        }

        if (chopper != null && chopper.activeSelf)
        {
            Vector3 toChop = (chopper.transform.position - samOpticCamAnchor.position).normalized;
            float angle = Vector3.Angle(samOpticCamAnchor.forward, toChop);
            if (14f >= angle)
            {
                float prev = lockProgress;
                lockProgress = Mathf.Min(1f, lockProgress + Time.deltaTime * 0.65f);
                if (Mathf.FloorToInt(lockProgress * 6f) != Mathf.FloorToInt(prev * 6f) && samAudio != null) samAudio.PlayOneShot(lockToneClip, 0.6f);
            }
            else lockProgress = Mathf.Max(0f, lockProgress - Time.deltaTime * 0.9f);
        }
        else lockProgress = 0f;

        if (Mouse.current.leftButton.wasPressedThisFrame && 0f >= missileCooldown)
        {
            missileCooldown = 2.0f;
            if (samAudio != null && missileLaunchClip != null) samAudio.PlayOneShot(missileLaunchClip, 1.0f);
            GameObject mis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mis.name = "Akash_SAM_Active";
            mis.transform.position = samMuzzle.position;
            mis.transform.localScale = new Vector3(0.16f, 0.9f, 0.16f);
            Destroy(mis.GetComponent(typeof(Collider)));
            (mis.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(1f, 0.85f, 0.3f);
            TacticalSAMMissile sm = mis.AddComponent(typeof(TacticalSAMMissile)) as TacticalSAMMissile;
            Transform lockedTarget = (lockProgress >= 0.85f && chopper != null && chopper.activeSelf) ? chopper.transform : null;
            sm.Launch(samOpticCamAnchor.forward, lockedTarget, this);
        }
    }
    private void UpdateChopperFlight()
    {
        if (chopperDownTimer > 0f)
        {
            chopperDownTimer -= Time.deltaTime;
            if (0f >= chopperDownTimer) { chopperHP = chopperMaxHP; chopper.SetActive(true); }
            return;
        }
        if (chopper == null) return;
        chopperOrbitAngle += Time.deltaTime * 22f;
        float rad = chopperOrbitAngle * Mathf.Deg2Rad;
        Vector3 nextPos = new Vector3(Mathf.Cos(rad) * 28f, 20f + Mathf.Sin(Time.time * 1.5f) * 1.5f, 18f + Mathf.Sin(rad) * 22f);
        Vector3 travel = nextPos - chopper.transform.position;
        if (travel.sqrMagnitude >= 0.0001f) chopper.transform.rotation = Quaternion.Slerp(chopper.transform.rotation, Quaternion.LookRotation(travel.normalized) * Quaternion.Euler(10f, 0f, -14f), Time.deltaTime * 4f);
        chopper.transform.position = nextPos;
        if (mainRotor != null) mainRotor.Rotate(Vector3.up * (1250f * Time.deltaTime));

        if (Time.time >= chopperNextBurst && player != null)
        {
            chopperNextBurst = Time.time + 2.8f;
            Vector3 orig = chopper.transform.position + Vector3.down * 1.2f;
            Vector3 dir = ((player.position + Vector3.up * 1.0f) - orig).normalized;
            GameObject bObj = new GameObject("Gunship_20mm");
            bObj.transform.position = orig;
            TacticalBullet b = bObj.AddComponent(typeof(TacticalBullet)) as TacticalBullet;
            b.Initialize((dir + Random.insideUnitSphere * 0.06f).normalized, 480f, 12f, ~0, false);
            b.attackerTransform = chopper.transform; b.attackerLabel = "MI-24 ATTACK GUNSHIP [20mm AUTOCANNON]";
        }
    }

    private void SetSAMManned(bool man)
    {
        isManned = man; lockProgress = 0f;
        if (weaponHolder != null) weaponHolder.gameObject.SetActive(!man);
        if (playerCtrl != null) playerCtrl.enabled = !man;
        if (!man && mainCam != null) { mainCam.transform.localPosition = Vector3.zero; mainCam.transform.localRotation = Quaternion.identity; mainCam.fieldOfView = 75f; }
    }

    private AudioClip BuildRotorLoopClip()
    {
        int r = 44100; int l = r; float[] d = new float[l]; System.Random rng = new System.Random(55);
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float bladePulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 7.5f * t)), 4f);
            float thump = Mathf.Sin(2f * Mathf.PI * 62f * t) * 0.65f + ((float)rng.NextDouble() * 2f - 1f) * 0.35f;
            float turbine = Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.08f;
            d[i] = Mathf.Clamp(thump * bladePulse + turbine, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("ChopperRotor", l, 1, r, false); c.SetData(d, 0); return c;
    }

    private AudioClip BuildBeepClip(float f, float dur)
    {
        int r = 44100; int l = (int)(r * dur); float[] d = new float[l];
        for (int i = 0; l != i; i++) { float t = (float)i / r; d[i] = Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f; }
        AudioClip c = AudioClip.Create("SAMBeep", l, 1, r, false); c.SetData(d, 0); return c;
    }

    private AudioClip BuildLaunchRoarClip()
    {
        int r = 44100; int l = (int)(r * 0.9f); float[] d = new float[l]; System.Random rng = new System.Random();
        for (int i = 0; l != i; i++) { float t = (float)i / r; d[i] = Mathf.Clamp(Mathf.Exp(-t * 3.2f) * (((float)rng.NextDouble() * 2f - 1f) * 0.9f), -1f, 1f); }
        AudioClip c = AudioClip.Create("SAMWhoosh", l, 1, r, false); c.SetData(d, 0); return c;
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale || player == null) return;
        if (flirStyle == null)
        {
            flirStyle = new GUIStyle(GUI.skin.box); flirStyle.fontSize = 13; flirStyle.fontStyle = FontStyle.Bold;
            flirStyle.alignment = TextAnchor.MiddleCenter; flirStyle.normal.textColor = new Color(0.35f, 1f, 0.55f);
        }

        if (isManned)
        {
            GUI.color = new Color(0.02f, 0.18f, 0.06f, 0.22f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

            float cx = Screen.width * 0.5f; float cy = Screen.height * 0.5f;
            Color retCol = (lockProgress >= 0.85f) ? new Color(1f, 0.2f, 0.2f, 0.95f) : new Color(0.3f, 1f, 0.5f, 0.9f);
            GUI.color = retCol;
            GUI.DrawTexture(new Rect(cx - 55f, cy - 1f, 35f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + 20f, cy - 1f, 35f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1f, cy - 55f, 2f, 35f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1f, cy + 20f, 2f, 35f), Texture2D.whiteTexture);

            if (chopper != null && chopper.activeSelf && mainCam != null)
            {
                Vector3 sp = mainCam.WorldToScreenPoint(chopper.transform.position);
                if (sp.z > 0f)
                {
                    float sy = Screen.height - sp.y;
                    GUI.DrawTexture(new Rect(sp.x - 24f, sy - 24f, 48f, 2f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(sp.x - 24f, sy + 22f, 48f, 2f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(sp.x - 24f, sy - 24f, 2f, 48f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(sp.x + 22f, sy - 24f, 2f, 48f), Texture2D.whiteTexture);
                }
            }
            GUI.color = Color.white;

            string lockTxt = (missileCooldown > 0.01f) ? ("LOADING AKASH MISSILE... " + missileCooldown.ToString("F1") + "s") : ((lockProgress >= 0.85f) ? "RADAR LOCKED [LMB: FIRE AKASH]" : ("SEEKING IR LOCK: " + Mathf.RoundToInt(lockProgress * 100f) + "%"));
            if (missileCooldown > 0.01f)
            {
                float pct = Mathf.Clamp01(1f - (missileCooldown / 2.0f));
                GUI.backgroundColor = new Color(0.04f, 0.08f, 0.05f, 0.92f);
                GUI.Box(new Rect(cx - 125f, cy + 68f, 250f, 28f), "LOADING MISSILE... " + missileCooldown.ToString("F1") + "s", flirStyle);
                GUI.color = new Color(1f, 0.78f, 0.2f, 0.95f);
                GUI.DrawTexture(new Rect(cx - 118f, cy + 90f, 236f * pct, 4f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            string cHp = (chopper != null && chopper.activeSelf) ? (" | GUNSHIP HP: " + Mathf.CeilToInt(chopperHP)) : " | AIRSPACE CLEAR";
            GUI.backgroundColor = new Color(0.03f, 0.09f, 0.05f, 0.9f);
            GUI.Box(new Rect(cx - 220f, Screen.height - 148f, 440f, 32f), "[M] EXIT | [RMB] ZOOM | " + lockTxt, flirStyle);
            return;
        }

        if (3.4f >= Vector3.Distance(player.position, samPos))
        {
            GUI.backgroundColor = new Color(0.05f, 0.09f, 0.06f, 0.9f);
            GUI.Box(new Rect((Screen.width - 280f) * 0.5f, Screen.height * 0.68f, 280f, 34f), "[M] MAN AKASH FLIR SAM CONSOLE", flirStyle);
        }
    }
}

public class TacticalSAMMissile : MonoBehaviour
{
    private Vector3 dir; private Transform target; private TacticalAirDefenseSystem sys; private float life = 5f;
    public void Launch(Vector3 d, Transform t, TacticalAirDefenseSystem s) { dir = d.normalized; target = t; sys = s; }
    void Update()
    {
        life -= Time.deltaTime; if (0f >= life) { Destroy(gameObject); return; }
        if (target != null && target.gameObject.activeInHierarchy) dir = Vector3.Slerp(dir, (target.position - transform.position).normalized, Time.deltaTime * 11f);
        Vector3 step = dir * (74f * Time.deltaTime);
        if (target != null && target.gameObject.activeInHierarchy && 4.5f >= Vector3.Distance(transform.position, target.position))
        {
            if (sys != null) sys.DamageChopper(310f);
            Destroy(gameObject); return;
        }
        if (Physics.Raycast(transform.position, dir, out RaycastHit hit, step.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            Collider[] cols = Physics.OverlapSphere(hit.point, 8f);
            for (int i = 0; cols.Length != i; i++) { TacticalHealth hp = cols[i].GetComponentInParent(typeof(TacticalHealth)) as TacticalHealth; if (hp != null && !hp.isPlayer) hp.TakeDamage(200f, false, true); }
            Destroy(gameObject); return;
        }
        transform.position += step; transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90f, 0f, 0f);
    }
}



