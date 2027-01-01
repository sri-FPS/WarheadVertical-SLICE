using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalHeavyTurret : MonoBehaviour
{
    public Vector3 turretPosition = new Vector3(0f, 3.2f, -7.35f);
    public float fireRateRPM = 500f;
    public float bulletDamage = 95f;
    public float muzzleVelocity = 920f;

    private GameObject turretRoot;
    private Transform gunSwivel;
    private Transform muzzlePoint;
    private Transform sightEyeAnchor;
    private GameObject muzzleFlash;
    private float flashTimer = 0f;

    private Transform player;
    private TacticalPlayerController playerCtrl;
    private TacticalWeaponHolder weaponHolder;
    private Camera mainCam;

    private bool isManned = false;
    private bool canInteract = false;
    private float yaw = 0f;
    private float pitch = 2f;
    private float nextFire = 0f;
    private float barrelHeat = 0f;
    private bool overheated = false;
    private float recoilKickZ = 0f;
    private TacticalAudioSynth audioSynth;
    private GUIStyle promptStyle;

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
        audioSynth = gameObject.AddComponent(typeof(TacticalAudioSynth)) as TacticalAudioSynth;
        BuildDetailedHMG();
    }

    private GameObject Shape(PrimitiveType pt, Transform parent, string n, Vector3 pos, Vector3 rot, Vector3 scl, Color col)
    {
        GameObject g = GameObject.CreatePrimitive(pt);
        g.name = n; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localEulerAngles = rot; g.transform.localScale = scl;
        Destroy(g.GetComponent(typeof(Collider)));
        (g.GetComponent(typeof(Renderer)) as Renderer).material.color = col;
        return g;
    }

    private void BuildDetailedHMG()
    {
        Color darkSteel = new Color(0.11f, 0.12f, 0.13f);
        Color gunMetal = new Color(0.19f, 0.20f, 0.22f);
        Color armorOlive = new Color(0.22f, 0.26f, 0.18f);
        Color sightGlow = new Color(0.2f, 1.0f, 0.35f);

        turretRoot = new GameObject("Overwatch_M2HB_50Cal");
        turretRoot.transform.position = turretPosition;

        Shape(PrimitiveType.Cube, turretRoot.transform, "PedestalBase", new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(0.45f, 0.10f, 0.45f), darkSteel);
        Shape(PrimitiveType.Cylinder, turretRoot.transform, "CenterPost", new Vector3(0f, 0.52f, 0f), Vector3.zero, new Vector3(0.12f, 0.48f, 0.12f), darkSteel);
        Shape(PrimitiveType.Cube, turretRoot.transform, "LegFront", new Vector3(0f, 0.35f, 0.36f), new Vector3(32f, 0f, 0f), new Vector3(0.06f, 0.85f, 0.06f), darkSteel);
        Shape(PrimitiveType.Cube, turretRoot.transform, "LegLeft", new Vector3(-0.34f, 0.35f, -0.26f), new Vector3(-25f, 0f, -24f), new Vector3(0.06f, 0.85f, 0.06f), darkSteel);
        Shape(PrimitiveType.Cube, turretRoot.transform, "LegRight", new Vector3(0.34f, 0.35f, -0.26f), new Vector3(-25f, 0f, 24f), new Vector3(0.06f, 0.85f, 0.06f), darkSteel);

        GameObject swivelObj = new GameObject("HMG_Swivel");
        swivelObj.transform.SetParent(turretRoot.transform, false);
        swivelObj.transform.localPosition = new Vector3(0f, 1.04f, 0f);
        gunSwivel = swivelObj.transform;

        Shape(PrimitiveType.Cube, gunSwivel, "Receiver", new Vector3(0f, 0f, 0.10f), Vector3.zero, new Vector3(0.13f, 0.15f, 0.62f), gunMetal);
        Shape(PrimitiveType.Cylinder, gunSwivel, "CoolingJacket", new Vector3(0f, 0.02f, 0.58f), new Vector3(90f, 0f, 0f), new Vector3(0.068f, 0.22f, 0.068f), darkSteel);
        Shape(PrimitiveType.Cylinder, gunSwivel, "HeavyBarrel", new Vector3(0f, 0.02f, 1.02f), new Vector3(90f, 0f, 0f), new Vector3(0.036f, 0.34f, 0.036f), gunMetal);
        Shape(PrimitiveType.Cube, gunSwivel, "MuzzleBrake", new Vector3(0f, 0.02f, 1.38f), Vector3.zero, new Vector3(0.058f, 0.048f, 0.09f), darkSteel);
        Shape(PrimitiveType.Cube, gunSwivel, "BeltAmmoBox", new Vector3(-0.16f, -0.02f, 0.16f), Vector3.zero, new Vector3(0.18f, 0.22f, 0.26f), armorOlive);

        Shape(PrimitiveType.Cube, gunSwivel, "ShieldLeftPlate", new Vector3(-0.23f, 0.08f, 0.34f), new Vector3(0f, -8f, 0f), new Vector3(0.24f, 0.34f, 0.025f), armorOlive);
        Shape(PrimitiveType.Cube, gunSwivel, "ShieldRightPlate", new Vector3(0.23f, 0.08f, 0.34f), new Vector3(0f, 8f, 0f), new Vector3(0.24f, 0.34f, 0.025f), armorOlive);
        Shape(PrimitiveType.Cube, gunSwivel, "ShieldBottomApron", new Vector3(0f, -0.04f, 0.34f), Vector3.zero, new Vector3(0.26f, 0.10f, 0.025f), armorOlive);

        Shape(PrimitiveType.Cube, gunSwivel, "SpadeGripL", new Vector3(-0.075f, 0.01f, -0.24f), new Vector3(12f, 0f, 0f), new Vector3(0.024f, 0.14f, 0.024f), darkSteel);
        Shape(PrimitiveType.Cube, gunSwivel, "SpadeGripR", new Vector3(0.075f, 0.01f, -0.24f), new Vector3(12f, 0f, 0f), new Vector3(0.024f, 0.14f, 0.024f), darkSteel);

        Shape(PrimitiveType.Cube, gunSwivel, "RearSightL", new Vector3(-0.018f, 0.115f, -0.06f), Vector3.zero, new Vector3(0.006f, 0.045f, 0.01f), darkSteel);
        Shape(PrimitiveType.Cube, gunSwivel, "RearSightR", new Vector3(0.018f, 0.115f, -0.06f), Vector3.zero, new Vector3(0.006f, 0.045f, 0.01f), darkSteel);
        Shape(PrimitiveType.Cube, gunSwivel, "FrontSightBase", new Vector3(0f, 0.075f, 1.30f), Vector3.zero, new Vector3(0.014f, 0.06f, 0.016f), darkSteel);
        Shape(PrimitiveType.Cube, gunSwivel, "FrontSightTip", new Vector3(0f, 0.122f, 1.30f), Vector3.zero, new Vector3(0.007f, 0.028f, 0.007f), sightGlow);

        GameObject eyeObj = new GameObject("HMG_EyeAnchor");
        eyeObj.transform.SetParent(gunSwivel, false);
        eyeObj.transform.localPosition = new Vector3(0f, 0.128f, -0.36f);
        sightEyeAnchor = eyeObj.transform;

        GameObject mObj = new GameObject("HMG_Muzzle");
        mObj.transform.SetParent(gunSwivel, false);
        mObj.transform.localPosition = new Vector3(0f, 0.02f, 1.44f);
        muzzlePoint = mObj.transform;

        muzzleFlash = Shape(PrimitiveType.Cube, muzzlePoint, "HMG_Flash", Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.05f, 0.14f), new Color(1f, 0.82f, 0.2f));
        muzzleFlash.SetActive(false);
    }
    void Update()
    {
        if (0.01f >= Time.timeScale || player == null || Keyboard.current == null || Mouse.current == null) return;

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (0f >= flashTimer && muzzleFlash != null) muzzleFlash.SetActive(false);
        }

        float dist = Vector3.Distance(player.position, turretPosition);
        canInteract = (2.5f >= dist);

        if (Keyboard.current.eKey.wasPressedThisFrame && (canInteract || isManned))
        {
            SetMannedState(!isManned);
            return;
        }

        if (!isManned)
        {
            barrelHeat = Mathf.Max(0f, barrelHeat - Time.deltaTime * 0.35f);
            if (0.25f >= barrelHeat) overheated = false;
            return;
        }

        bool zoom = Mouse.current.rightButton.isPressed;
        float sens = zoom ? 0.08f : 0.14f;
        Vector2 md = Mouse.current.delta.ReadValue() * sens;
        yaw = Mathf.Clamp(yaw + md.x, -72f, 72f);
        pitch = Mathf.Clamp(pitch - md.y, -42f, 42f);

        recoilKickZ = Mathf.Lerp(recoilKickZ, 0f, Time.deltaTime * 16f);
        gunSwivel.localPosition = new Vector3(0f, 1.04f, -recoilKickZ);
        gunSwivel.localRotation = Quaternion.Euler(pitch, yaw, 0f);

        Vector3 standPos = turretPosition + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.05f, -0.72f);
        player.position = standPos;
        player.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (mainCam != null && sightEyeAnchor != null)
        {
            mainCam.transform.position = sightEyeAnchor.position;
            mainCam.transform.rotation = gunSwivel.rotation;
            mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, zoom ? 44f : 68f, Time.deltaTime * 14f);
        }

        if (overheated)
        {
            barrelHeat = Mathf.Max(0f, barrelHeat - Time.deltaTime * 0.42f);
            if (0.15f >= barrelHeat) overheated = false;
            return;
        }

        if (Mouse.current.leftButton.isPressed && Time.time >= nextFire)
        {
            nextFire = Time.time + (60f / fireRateRPM);
            barrelHeat += 0.035f;
            if (barrelHeat >= 1.0f) { barrelHeat = 1.0f; overheated = true; }

            recoilKickZ = 0.045f;
            pitch = Mathf.Clamp(pitch - 0.45f, -30f, 40f);
            yaw = Mathf.Clamp(yaw + Random.Range(-0.25f, 0.25f), -72f, 72f);

            if (muzzleFlash != null)
            {
                muzzleFlash.SetActive(true);
                muzzleFlash.transform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
                flashTimer = 0.035f;
            }

            Vector3 aimOrigin = mainCam != null ? mainCam.transform.position : sightEyeAnchor.position;
            Vector3 aimDir = mainCam != null ? mainCam.transform.forward : gunSwivel.forward;
            Vector3 targetPoint = aimOrigin + aimDir * 80f;
            if (Physics.Raycast(aimOrigin, aimDir, out RaycastHit hit, 150f, ~0, QueryTriggerInteraction.Ignore))
            {
                targetPoint = hit.point;
            }

            Vector3 fireDir = ((targetPoint - muzzlePoint.position).normalized + Random.insideUnitSphere * 0.006f).normalized;
            GameObject bObj = new GameObject("50BMG_Round");
            bObj.transform.position = muzzlePoint.position;
            TacticalBullet b = bObj.AddComponent(typeof(TacticalBullet)) as TacticalBullet;
            b.Initialize(fireDir, muzzleVelocity, bulletDamage, ~0, true);
            if (audioSynth != null) audioSynth.PlayGunshot();
        }
        else
        {
            barrelHeat = Mathf.Max(0f, barrelHeat - Time.deltaTime * 0.30f);
        }
    }

    private void SetMannedState(bool manning)
    {
        isManned = manning;
        if (weaponHolder != null)
        {
            if (manning && weaponHolder.currentMount != TacticalWeaponHolder.MountSide.None)
            {
                weaponHolder.currentMount = TacticalWeaponHolder.MountSide.None;
                if (playerCtrl != null) playerCtrl.ReleaseMountLock();
            }
            weaponHolder.gameObject.SetActive(!manning);
        }
        if (playerCtrl != null) playerCtrl.enabled = !manning;
        if (!manning && mainCam != null)
        {
            mainCam.transform.localPosition = Vector3.zero;
            mainCam.transform.localRotation = Quaternion.identity;
            mainCam.fieldOfView = 75f;
        }
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale || (!canInteract && !isManned)) return;
        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.box);
            promptStyle.fontSize = 14; promptStyle.fontStyle = FontStyle.Bold;
            promptStyle.alignment = TextAnchor.MiddleCenter; promptStyle.normal.textColor = Color.white;
        }

        if (isManned)
        {
            float cx = Screen.width * 0.5f; float cy = Screen.height * 0.5f;
            GUI.color = overheated ? Color.red : new Color(0.25f, 1f, 0.45f, 0.9f);
            GUI.DrawTexture(new Rect(cx - 22f, cy - 1f, 14f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + 8f, cy - 1f, 14f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1f, cy + 8f, 2f, 14f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 2f, cy - 2f, 4f, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            string hTxt = "[E] EXIT .50 CAL HMG  |  [RMB] ZOOM  |  BARREL HEAT: " + Mathf.RoundToInt(barrelHeat * 100f) + "%" + (overheated ? " [OVERHEATED]" : "");
            GUI.backgroundColor = overheated ? new Color(0.45f, 0.05f, 0.05f, 0.9f) : new Color(0.05f, 0.08f, 0.06f, 0.88f);
            GUI.Box(new Rect((Screen.width - 440f) * 0.5f, Screen.height - 152f, 440f, 34f), hTxt, promptStyle);
        }
        else
        {
            GUI.backgroundColor = new Color(0.06f, 0.08f, 0.06f, 0.88f);
            GUI.Box(new Rect((Screen.width - 240f) * 0.5f, Screen.height * 0.68f, 240f, 34f), "[E] MAN .50 CAL HMG", promptStyle);
        }
    }
}

