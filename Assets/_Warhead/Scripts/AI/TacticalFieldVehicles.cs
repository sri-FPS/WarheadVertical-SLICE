using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalFieldVehicles : MonoBehaviour
{
    public Vector3 jeepSpawnPos = new Vector3(-8.5f, 0.05f, -6f);
    public Vector3 cratePos = new Vector3(4.5f, 0f, -6.5f);

    private GameObject jeep;
    private Rigidbody jeepRb;
    private Transform chassisMesh;
    private Transform roofTurretSwivel;
    private Transform roofTurretMuzzle;
    private Transform[] wheelTransforms = new Transform[4];

    private Transform player;
    private CharacterController playerCC;
    private TacticalPlayerController playerCtrl;
    private TacticalHealth playerHp;
    private TacticalWeaponHolder weaponHolder;
    private Camera mainCam;

    private bool inVehicle = false;
    private bool inGunnerSeat = false;
    private float turretYaw = 0f;
    private float turretPitch = 0f;
    private float nextTurretFire = 0f;
    private float currentSpeed = 0f;
    private float steerAngle = 0f;
    private AudioSource engineAudio;
    private AudioSource skidAudio;
    private TacticalAudioSynth turretSynth;
    private GUIStyle promptStyle;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerCC = p.GetComponent(typeof(CharacterController)) as CharacterController;
            playerCtrl = p.GetComponent(typeof(TacticalPlayerController)) as TacticalPlayerController;
            playerHp = p.GetComponent(typeof(TacticalHealth)) as TacticalHealth;
            weaponHolder = p.GetComponentInChildren(typeof(TacticalWeaponHolder), true) as TacticalWeaponHolder;
        }
        mainCam = Camera.main;
        turretSynth = gameObject.AddComponent(typeof(TacticalAudioSynth)) as TacticalAudioSynth;

        GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.name = "BedrockColliderSlab";
        slab.transform.position = new Vector3(0f, -0.5f, 15f);
        slab.transform.localScale = new Vector3(110f, 1.0f, 90f);
        Destroy(slab.GetComponent(typeof(Renderer)));

        BuildSupplyCrate();
        BuildPhysicsArmoredJeep();
    }

    private GameObject Box(Transform p, string n, Vector3 pos, Vector3 scl, Color col, bool keepCol)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n; g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localScale = scl;
        if (!keepCol) Destroy(g.GetComponent(typeof(Collider)));
        (g.GetComponent(typeof(Renderer)) as Renderer).material.color = col;
        return g;
    }

    private void BuildSupplyCrate()
    {
        GameObject crate = new GameObject("Base_Armory_SupplyCrate");
        crate.transform.position = cratePos;
        Box(crate.transform, "CrateBody", new Vector3(0f, 0.45f, 0f), new Vector3(1.5f, 0.9f, 0.95f), new Color(0.18f, 0.25f, 0.16f), true);
        Box(crate.transform, "CrateBeacon", new Vector3(0f, 0.93f, 0f), new Vector3(1.3f, 0.08f, 0.25f), new Color(0.15f, 0.9f, 0.45f), false);
    }

    private void BuildPhysicsArmoredJeep()
    {
        Color armorOlive = new Color(0.21f, 0.25f, 0.18f);
        Color darkSteel = new Color(0.10f, 0.11f, 0.12f);
        Color glassTint = new Color(0.12f, 0.20f, 0.24f);

        jeep = new GameObject("Tactical_LSV_Jeep");
        jeep.transform.position = jeepSpawnPos;

        BoxCollider bodyCol = jeep.AddComponent(typeof(BoxCollider)) as BoxCollider;
        bodyCol.center = new Vector3(0f, 0.88f, 0f);
        bodyCol.size = new Vector3(2.15f, 1.25f, 4.35f);

        jeepRb = jeep.AddComponent(typeof(Rigidbody)) as Rigidbody;
        jeepRb.mass = 1850f; jeepRb.linearDamping = 1.2f; jeepRb.angularDamping = 4.5f;
        jeepRb.interpolation = RigidbodyInterpolation.Interpolate;
        jeepRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        jeepRb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezePositionY;
        jeep.AddComponent(typeof(TacticalVehicleHitbox));

        GameObject bodyPivot = new GameObject("SuspensionBody");
        bodyPivot.transform.SetParent(jeep.transform, false);
        chassisMesh = bodyPivot.transform;

        Box(chassisMesh, "Chassis", new Vector3(0f, 0.65f, 0f), new Vector3(2.1f, 0.75f, 4.3f), armorOlive, false);
        Box(chassisMesh, "Hood", new Vector3(0f, 0.98f, 1.35f), new Vector3(1.95f, 0.22f, 1.5f), armorOlive, false);
        Box(chassisMesh, "CabinRoof", new Vector3(0f, 1.52f, -0.35f), new Vector3(1.95f, 0.12f, 2.2f), armorOlive, false);
        Box(chassisMesh, "Windshield", new Vector3(0f, 1.24f, 0.72f), new Vector3(1.85f, 0.48f, 0.08f), glassTint, false);

        GameObject tBase = new GameObject("RoofTurretSwivel");
        tBase.transform.SetParent(chassisMesh, false);
        tBase.transform.localPosition = new Vector3(0f, 1.78f, -0.25f);
        roofTurretSwivel = tBase.transform;
        Box(roofTurretSwivel, "RoofGunBody", new Vector3(0f, 0f, 0.15f), new Vector3(0.14f, 0.14f, 0.65f), darkSteel, false);
        Box(roofTurretSwivel, "RoofGunBarrel", new Vector3(0f, 0.02f, 0.75f), new Vector3(0.045f, 0.045f, 0.65f), darkSteel, false);
        GameObject rm = new GameObject("RoofMuzzle"); rm.transform.SetParent(roofTurretSwivel, false); rm.transform.localPosition = new Vector3(0f, 0.02f, 1.12f);
        roofTurretMuzzle = rm.transform;

        Vector3[] wOff = new Vector3[] { new Vector3(-1.08f, 0.42f, 1.38f), new Vector3(1.08f, 0.42f, 1.38f), new Vector3(-1.08f, 0.42f, -1.38f), new Vector3(1.08f, 0.42f, -1.38f) };
        for (int i = 0; 4 != i; i++)
        {
            GameObject pivot = new GameObject("WheelPivot_" + i);
            pivot.transform.SetParent(jeep.transform, false); pivot.transform.localPosition = wOff[i];
            wheelTransforms[i] = pivot.transform;
            GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.transform.SetParent(pivot.transform, false); cyl.transform.localEulerAngles = new Vector3(0f, 0f, 90f); cyl.transform.localScale = new Vector3(0.84f, 0.18f, 0.84f);
            Destroy(cyl.GetComponent(typeof(Collider))); (cyl.GetComponent(typeof(Renderer)) as Renderer).material.color = darkSteel;
        }

        engineAudio = jeep.AddComponent(typeof(AudioSource)) as AudioSource;
        engineAudio.clip = BuildTurboDieselClip(); engineAudio.loop = true; engineAudio.spatialBlend = 0.5f; engineAudio.volume = 0f; engineAudio.Play();
        skidAudio = jeep.AddComponent(typeof(AudioSource)) as AudioSource;
        skidAudio.clip = BuildGravelSkidClip(); skidAudio.loop = true; skidAudio.spatialBlend = 0.5f; skidAudio.volume = 0f; skidAudio.Play();
    }
    void Update()
    {
        if (0.01f >= Time.timeScale || player == null || Keyboard.current == null || jeep == null) return;
        var kb = Keyboard.current;

        if (!inVehicle && 2.6f >= Vector3.Distance(player.position, cratePos) && kb.oKey.wasPressedThisFrame && playerHp != null)
        {
            playerHp.currentHealth = playerHp.maxHealth; playerHp.AddArmorSupply(150f);
        }

        float jeepDist = Vector3.Distance(player.position, jeep.transform.position);
        if (kb.nKey.wasPressedThisFrame && (inVehicle || 3.8f >= jeepDist)) { SetVehicleState(!inVehicle); return; }

        if (!inVehicle)
        {
            if (engineAudio != null) engineAudio.volume = Mathf.Lerp(engineAudio.volume, 0f, Time.deltaTime * 6f);
            if (skidAudio != null) skidAudio.volume = 0f;
            return;
        }

        if (kb.fKey.wasPressedThisFrame) { inGunnerSeat = !inGunnerSeat; turretYaw = jeep.transform.eulerAngles.y; turretPitch = 0f; }

        float throttle = inGunnerSeat ? 0f : ((kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 0.65f : 0f));
        float steerInput = inGunnerSeat ? 0f : ((kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f));
        bool braking = kb.spaceKey.isPressed || inGunnerSeat;

        steerAngle = Mathf.Lerp(steerAngle, steerInput * 32f, Time.deltaTime * 9f);
        currentSpeed = Mathf.Lerp(currentSpeed, braking ? 0f : (throttle * 20f), Time.deltaTime * (braking ? 6.5f : 2.8f));

        for (int i = 0; 2 != i; i++) if (wheelTransforms[i] != null) wheelTransforms[i].localRotation = Quaternion.Euler(0f, steerAngle, 0f);
        if (chassisMesh != null)
        {
            float roll = -steerInput * Mathf.Clamp01(Mathf.Abs(currentSpeed) / 14f) * 4.5f;
            chassisMesh.localRotation = Quaternion.Slerp(chassisMesh.localRotation, Quaternion.Euler(braking ? 2.5f : (-throttle * 2.2f), 0f, roll), Time.deltaTime * 8f);
        }

        float absSpd = Mathf.Abs(currentSpeed);
        float gearSaw = (absSpd % 5.5f) / 5.5f;
        if (engineAudio != null) { engineAudio.volume = 0.72f; engineAudio.pitch = 0.85f + gearSaw * 0.75f + (absSpd * 0.025f); }
        bool skidding = (!inGunnerSeat && braking && absSpd >= 4.5f) || (Mathf.Abs(steerInput) >= 0.5f && absSpd >= 11f);
        if (skidAudio != null) skidAudio.volume = Mathf.Lerp(skidAudio.volume, skidding ? 0.6f : 0f, Time.deltaTime * 10f);

        player.position = jeep.transform.position + Vector3.up * 1.1f;

        if (inGunnerSeat && Mouse.current != null && mainCam != null)
        {
            Vector2 md = Mouse.current.delta.ReadValue() * 0.14f;
            turretYaw += md.x; turretPitch = Mathf.Clamp(turretPitch - md.y, -28f, 45f);
            roofTurretSwivel.rotation = Quaternion.Euler(turretPitch, turretYaw, 0f);
            mainCam.transform.position = roofTurretSwivel.position - roofTurretSwivel.forward * 0.45f + Vector3.up * 0.24f;
            mainCam.transform.rotation = roofTurretSwivel.rotation;
            mainCam.fieldOfView = Mouse.current.rightButton.isPressed ? 46f : 70f;

            if (Mouse.current.leftButton.isPressed && Time.time >= nextTurretFire)
            {
                nextTurretFire = Time.time + 0.12f;
                GameObject bObj = new GameObject("LSV_50BMG");
                bObj.transform.position = roofTurretMuzzle.position;
                TacticalBullet b = bObj.AddComponent(typeof(TacticalBullet)) as TacticalBullet;
                b.Initialize((roofTurretSwivel.forward + Random.insideUnitSphere * 0.008f).normalized, 900f, 90f, ~0, true);
                if (turretSynth != null) turretSynth.PlayGunshot();
            }
        }
        else if (mainCam != null)
        {
            Vector3 chase = jeep.transform.position - jeep.transform.forward * 6.2f + Vector3.up * 2.6f;
            mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, chase, Time.deltaTime * 14f);
            mainCam.transform.LookAt(jeep.transform.position + jeep.transform.forward * 4f + Vector3.up * 1.1f);
            mainCam.fieldOfView = Mathf.Lerp(74f, 82f, absSpd / 20f);
        }
    }

    void FixedUpdate()
    {
        if (!inVehicle || jeepRb == null) return;
        jeep.transform.position = new Vector3(Mathf.Clamp(jeep.transform.position.x, -45f, 45f), 0.05f, Mathf.Clamp(jeep.transform.position.z, -15f, 45f));
        if (Mathf.Abs(currentSpeed) >= 0.5f)
        {
            float turnRate = (steerAngle / 32f) * 72f * Mathf.Sign(currentSpeed) * Mathf.Clamp01(Mathf.Abs(currentSpeed) / 6f);
            jeepRb.MoveRotation(jeepRb.rotation * Quaternion.Euler(0f, turnRate * Time.fixedDeltaTime, 0f));
        }
        Vector3 v = jeep.transform.forward * currentSpeed;
        jeepRb.linearVelocity = new Vector3(v.x, 0f, v.z);

        if (Mathf.Abs(currentSpeed) >= 5.5f)
        {
            Collider[] hits = Physics.OverlapSphere(jeep.transform.position + jeep.transform.forward * 2.2f + Vector3.up * 0.8f, 1.45f);
            for (int i = 0; hits.Length != i; i++) { TacticalHealth hp = hits[i].GetComponentInParent(typeof(TacticalHealth)) as TacticalHealth; if (hp != null && !hp.isPlayer) hp.TakeDamage(250f, false, true); }
        }
    }

    private void SetVehicleState(bool enter)
    {
        inVehicle = enter; inGunnerSeat = false; currentSpeed = 0f;
        if (jeepRb != null) jeepRb.linearVelocity = Vector3.zero;
        if (weaponHolder != null) weaponHolder.gameObject.SetActive(!enter);
        if (playerCtrl != null) playerCtrl.enabled = !enter;
        if (playerCC != null) playerCC.enabled = !enter;
        if (!enter)
        {
            player.position = jeep.transform.position - jeep.transform.right * 2.5f + Vector3.up * 0.25f;
            if (playerCC != null) playerCC.enabled = true;
            if (mainCam != null) { mainCam.transform.localPosition = Vector3.zero; mainCam.transform.localRotation = Quaternion.identity; mainCam.fieldOfView = 75f; }
        }
    }

    private AudioClip BuildTurboDieselClip()
    {
        int r = 44100; int l = r; float[] d = new float[l]; System.Random rng = new System.Random(12);
        for (int i = 0; l != i; i++)
        {
            float t = (float)i / r;
            float piston = Mathf.Sin(2f * Mathf.PI * 44f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 88f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 132f * t) * 0.2f;
            float turboWhistle = Mathf.Sin(2f * Mathf.PI * 1150f * t) * 0.05f;
            float knock = (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 22f * t)) * (((float)rng.NextDouble() * 2f - 1f) * 0.28f);
            d[i] = Mathf.Clamp(piston + turboWhistle + knock, -1f, 1f);
        }
        AudioClip c = AudioClip.Create("TurboDiesel", l, 1, r, false); c.SetData(d, 0); return c;
    }

    private AudioClip BuildGravelSkidClip()
    {
        int r = 44100; int l = r / 2; float[] d = new float[l]; System.Random rng = new System.Random(88);
        for (int i = 0; l != i; i++) { float t = (float)i / r; d[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * 980f * t) * 0.22f + (((float)rng.NextDouble() * 2f - 1f) * 0.65f), -1f, 1f); }
        AudioClip c = AudioClip.Create("GravelTire", l, 1, r, false); c.SetData(d, 0); return c;
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale || player == null || jeep == null) return;
        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.box); promptStyle.fontSize = 13; promptStyle.fontStyle = FontStyle.Bold;
            promptStyle.alignment = TextAnchor.MiddleCenter; promptStyle.normal.textColor = Color.white;
        }
        GUI.backgroundColor = new Color(0.05f, 0.08f, 0.07f, 0.90f);
        if (inVehicle)
        {
            if (inGunnerSeat)
            {
                float cx = Screen.width * 0.5f; float cy = Screen.height * 0.5f;
                GUI.color = Color.green; GUI.DrawTexture(new Rect(cx - 12f, cy - 1f, 24f, 2f), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(cx - 1f, cy - 12f, 2f, 24f), Texture2D.whiteTexture); GUI.color = Color.white;
            }
            string seatTxt = inGunnerSeat ? "[F] DRIVER SEAT | [LMB] FIRE ROOF .50 CAL | [N] EXIT" : ("[N] EXIT | [F] ROOF .50 CAL | [SPACE] DRIFT | " + Mathf.RoundToInt(Mathf.Abs(currentSpeed) * 3.6f) + " KM/H");
            GUI.Box(new Rect((Screen.width - 440f) * 0.5f, Screen.height - 148f, 440f, 32f), seatTxt, promptStyle);
            return;
        }
        if (3.8f >= Vector3.Distance(player.position, jeep.transform.position))
            GUI.Box(new Rect((Screen.width - 260f) * 0.5f, Screen.height * 0.63f, 260f, 34f), "[N] DRIVE ARMORED LSV JEEP", promptStyle);
        else if (2.6f >= Vector3.Distance(player.position, cratePos))
            GUI.Box(new Rect((Screen.width - 310f) * 0.5f, Screen.height * 0.63f, 310f, 34f), "[O] RESUPPLY FULL HP & 3 ARMOR PLATES", promptStyle);
    }
}
