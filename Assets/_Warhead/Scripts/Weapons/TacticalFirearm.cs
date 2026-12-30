using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalFirearm : MonoBehaviour
{
    public string weaponName = "KA-203 TRISHUL (7.62mm)";
    public Camera playerCamera;
    public Transform muzzlePoint;
    public Transform recoilPivot;
    public TacticalWeaponHolder weaponHolder;
    public TacticalPlayerController playerController;

    public int magazineSize = 30;
    public int reserveAmmo = 120;
    public bool infiniteReserveAmmo = true;
    public float fireRateRPM = 600f;
    public float muzzleVelocity = 715f;
    public float bulletDamage = 38f;
    public float tacticalReloadTime = 1.8f;
    public float dryReloadTime = 2.3f;

    public float verticalRecoil = 1.65f;
    public float horizontalRecoil = 0.65f;
    public float kickbackDistance = 0.045f;
    public float recoilRecoverySpeed = 12f;
    public float mountedRecoilMultiplier = 0.35f;
    public float adsRecoilMultiplier = 0.72f;

    private int currentMagAmmo;
    private bool chamberedRound = false;
    public bool isFullAuto = true;
    public bool isSuppressed = false;
    private bool isReloading = false;
    private float nextFireTime = 0f;
    private float reloadEndTime = 0f;
    private Vector3 currentKickOffset = Vector3.zero;
    private float muzzleFlashTimer = 0f;
    public GameObject muzzleFlashMesh;
    private Light muzzleLight;
    private TacticalAudioSynth audioSynth;
    private TacticalDynamicCrosshair dynCrosshair;
    private GUIStyle hudStyle;

    void Start()
    {
        if (weaponHolder == null) weaponHolder = GetComponentInParent(typeof(TacticalWeaponHolder)) as TacticalWeaponHolder;
        if (playerController == null) playerController = GetComponentInParent(typeof(TacticalPlayerController)) as TacticalPlayerController;
        currentMagAmmo = magazineSize;
        SetupMuzzleLight();
        dynCrosshair = gameObject.AddComponent(typeof(TacticalDynamicCrosshair)) as TacticalDynamicCrosshair;
        audioSynth = gameObject.AddComponent(typeof(TacticalAudioSynth)) as TacticalAudioSynth;
    }

    private void SetupMuzzleLight()
    {
        if (muzzlePoint == null) return;
        GameObject lightObj = new GameObject("MuzzleFlashLight");
        lightObj.transform.SetParent(muzzlePoint, false);
        muzzleLight = lightObj.AddComponent(typeof(Light)) as Light;
        muzzleLight.type = LightType.Point;
        muzzleLight.color = new Color(1f, 0.75f, 0.3f);
        muzzleLight.intensity = 4f;
        muzzleLight.range = 6f;
        muzzleLight.enabled = false;
    }
    void Update()
    {
        if (Mouse.current == null || Keyboard.current == null) return;

        if (muzzleLight != null && muzzleLight.enabled)
        {
            muzzleFlashTimer -= Time.deltaTime;
            if (0f >= muzzleFlashTimer) { muzzleLight.enabled = false; if (muzzleFlashMesh != null) muzzleFlashMesh.SetActive(false); }
        }

        if (recoilPivot != null)
        {
            currentKickOffset = Vector3.Lerp(currentKickOffset, Vector3.zero, Time.deltaTime * recoilRecoverySpeed);
            recoilPivot.localPosition = currentKickOffset;
        }

        if (isReloading)
        {
            if (Time.time >= reloadEndTime) FinishReload();
            return;
        }

        if (Keyboard.current.bKey.wasPressedThisFrame) isFullAuto = !isFullAuto;

        int totalInGun = currentMagAmmo + (chamberedRound ? 1 : 0);
        if (Keyboard.current.rKey.wasPressedThisFrame && (magazineSize + 1) > totalInGun && reserveAmmo >= 1)
        {
            StartReload();
            return;
        }

        bool isTacSprinting = playerController != null && playerController.IsTacSprinting;
        if (isTacSprinting) return;

        bool triggerHeld = isFullAuto ? Mouse.current.leftButton.isPressed : Mouse.current.leftButton.wasPressedThisFrame;
        if (triggerHeld && Time.time >= nextFireTime)
        {
            if (totalInGun >= 1) FireShot();
            else if (reserveAmmo >= 1) StartReload();
            else if (Mouse.current.leftButton.wasPressedThisFrame && audioSynth != null) audioSynth.PlayDryFire();
        }
    }

    private void FireShot()
    {
        nextFireTime = Time.time + (60f / fireRateRPM);

        if (currentMagAmmo >= 1)
        {
            currentMagAmmo--;
            chamberedRound = true;
        }
        else if (chamberedRound)
        {
            chamberedRound = false;
        }

        Vector3 spawnPos = muzzlePoint != null ? muzzlePoint.position : playerCamera.transform.position + playerCamera.transform.forward * 0.5f;
        Vector3 aimDir = playerCamera != null ? playerCamera.transform.forward : transform.forward;

        GameObject bulletObj = new GameObject("762_Round");
        bulletObj.transform.position = spawnPos;
        TacticalBullet bullet = bulletObj.AddComponent(typeof(TacticalBullet)) as TacticalBullet;
        LayerMask mask = weaponHolder != null ? weaponHolder.environmentMask : ~0;
        bullet.Initialize(aimDir, muzzleVelocity, bulletDamage, mask, true);

        if (!isSuppressed && muzzleLight != null) { muzzleLight.enabled = true; muzzleFlashTimer = 0.035f; } if (!isSuppressed && muzzleFlashMesh != null) { muzzleFlashMesh.SetActive(true); muzzleFlashMesh.transform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f)); }
        if (audioSynth != null) { if (isSuppressed) audioSynth.PlaySuppressed(); else audioSynth.PlayGunshot(); }

        bool mounted = weaponHolder != null && weaponHolder.currentMount != TacticalWeaponHolder.MountSide.None;
        bool ads = Mouse.current.rightButton.isPressed || mounted;
        float mult = mounted ? mountedRecoilMultiplier : (ads ? adsRecoilMultiplier : 1f);

        currentKickOffset += new Vector3(0f, 0.004f * mult, -kickbackDistance * mult);

        if (playerController != null) { float yawKick = Random.Range(-horizontalRecoil, horizontalRecoil) * mult; playerController.AddRecoilKick(verticalRecoil * mult, yawKick); }
        if (dynCrosshair != null) dynCrosshair.AddShotBloom(4.5f);
        if (6 >= currentMagAmmo && audioSynth != null) audioSynth.PlayDryFire();
        EjectBrassShell();
    }

    private void EjectBrassShell()
    {
        GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shell.name = "Brass762";
        shell.transform.position = transform.position + transform.right * 0.08f + transform.up * 0.04f + transform.forward * 0.12f;
        shell.transform.localScale = new Vector3(0.010f, 0.022f, 0.010f);
        Destroy(shell.GetComponent(typeof(Collider)));
        Renderer r = shell.GetComponent(typeof(Renderer)) as Renderer;
        if (r != null) r.material.color = new Color(0.88f, 0.72f, 0.22f);
        Rigidbody rb = shell.AddComponent(typeof(Rigidbody)) as Rigidbody;
        rb.mass = 0.02f;
        rb.linearVelocity = (transform.right * Random.Range(1.8f, 2.8f)) + (transform.up * Random.Range(1.4f, 2.2f));
        rb.angularVelocity = Random.insideUnitSphere * 25f;
        Destroy(shell, 1.8f);
    }

    private void StartReload()
    {
        isReloading = true;
        if (audioSynth != null) audioSynth.PlayReload();
        bool hasChamber = (currentMagAmmo + (chamberedRound ? 1 : 0)) >= 1;
        if (hasChamber) { chamberedRound = true; currentMagAmmo = 0; reloadEndTime = Time.time + tacticalReloadTime; }
        else { chamberedRound = false; reloadEndTime = Time.time + dryReloadTime; }
    }

    private void FinishReload()
    {
        int needed = magazineSize - currentMagAmmo;
        int loaded = Mathf.Min(needed, reserveAmmo);
        currentMagAmmo += loaded;
        if (!infiniteReserveAmmo) reserveAmmo -= loaded;
        isReloading = false;
    }

    void OnGUI()
    {
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.box);
            hudStyle.fontSize = 15;
            hudStyle.fontStyle = FontStyle.Bold;
            hudStyle.alignment = TextAnchor.MiddleRight;
            hudStyle.normal.textColor = Color.white;
        }

        string modeText = isFullAuto ? "[AUTO]" : "[SEMI]";
        string ammoText = isReloading ? "RELOADING..." : (currentMagAmmo + (chamberedRound ? "+1" : "") + " / " + (infiniteReserveAmmo ? "INF" : reserveAmmo.ToString()));
        string fullHud = weaponName + "\n" + modeText + "  " + ammoText + "  (B: Mode | R: Reload)";

        GUI.backgroundColor = new Color(0.06f, 0.06f, 0.06f, 0.85f);
        GUI.Box(new Rect(Screen.width - 455f, Screen.height - 78f, 435f, 58f), fullHud, hudStyle);

        bool ads = Mouse.current != null && Mouse.current.rightButton.isPressed;
        bool mounted = weaponHolder != null && weaponHolder.currentMount != TacticalWeaponHolder.MountSide.None;
        if (!ads && !mounted)
        {
            
        }
    }
}






