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
    public GameObject muzzleFlashMesh;

    public int magazineSize = 30;
    public int reserveAmmo = 120;
    public bool infiniteReserveAmmo = true;
    public bool isFullAuto = true;
    public bool isSuppressed = false;
    public bool cwSprintShootSkillUnlocked = false;
    public float sprintToFireDelay = 0.17f;
    public float attachmentRecoilMult = 1.0f;
    public float hipSpreadDegrees = 2.8f;

    public float fireRateRPM = 600f;
    public float muzzleVelocity = 715f;
    public float bulletDamage = 38f;
    public float tacticalReloadTime = 1.8f;
    public float dryReloadTime = 2.3f;
    public float swapCockDelay = 0.65f;

    public float verticalRecoil = 1.65f;
    public float horizontalRecoil = 0.65f;
    public float kickbackDistance = 0.045f;
    public float recoilRecoverySpeed = 12f;
    public float mountedRecoilMultiplier = 0.35f;
    public float adsRecoilMultiplier = 0.72f;

    private int currentMagAmmo;
    private bool chamberedRound = false;
    private bool isReloading = false;
    private float nextFireTime = 0f;
    private float reloadEndTime = 0f;
    private float currentReloadDuration = 1.8f;
    private float swapReadyTime = 0f;
    private string lastWeaponChecked = "";
    private Vector3 currentKickOffset = Vector3.zero;
    private float muzzleFlashTimer = 0f;
    private Light muzzleLight;
    private TacticalAudioSynth audioSynth;
    private TacticalDynamicCrosshair dynCrosshair;
    private GUIStyle hudStyle;
    private GUIStyle reloadBarStyle;

    void Start()
    {
        if (weaponHolder == null) weaponHolder = GetComponentInParent(typeof(TacticalWeaponHolder)) as TacticalWeaponHolder;
        if (playerController == null) playerController = GetComponentInParent(typeof(TacticalPlayerController)) as TacticalPlayerController;
        currentMagAmmo = magazineSize;
        lastWeaponChecked = weaponName;
        SetupMuzzleLight();
        audioSynth = gameObject.AddComponent(typeof(TacticalAudioSynth)) as TacticalAudioSynth;
        dynCrosshair = gameObject.AddComponent(typeof(TacticalDynamicCrosshair)) as TacticalDynamicCrosshair;
    }

    public void TriggerBoltCock(float customDelay = 0.65f) { isReloading = false; swapReadyTime = Time.time + customDelay;
        if (audioSynth != null) audioSynth.PlayDryFire();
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
        if (0.01f >= Time.timeScale || Mouse.current == null || Keyboard.current == null) return;

        if (weaponName != lastWeaponChecked)
        {
            lastWeaponChecked = weaponName;
            isReloading = false;
            currentMagAmmo = magazineSize;
            chamberedRound = false;
            swapReadyTime = Time.time + swapCockDelay;
            if (audioSynth != null) audioSynth.PlayDryFire();
        }

        if (muzzleLight != null && muzzleLight.enabled)
        {
            muzzleFlashTimer -= Time.deltaTime;
            if (0f >= muzzleFlashTimer)
            {
                muzzleLight.enabled = false;
                if (muzzleFlashMesh != null) muzzleFlashMesh.SetActive(false);
            }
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

        if (swapReadyTime > Time.time) return;

        if (Keyboard.current.bKey.wasPressedThisFrame) isFullAuto = !isFullAuto;

        int totalInGun = currentMagAmmo + (chamberedRound ? 1 : 0);
        if (Keyboard.current.rKey.wasPressedThisFrame && (magazineSize + 1) > totalInGun && (infiniteReserveAmmo || reserveAmmo >= 1))
        {
            StartReload();
            return;
        }

                bool triggerWanted = isFullAuto ? Mouse.current.leftButton.isPressed : Mouse.current.leftButton.wasPressedThisFrame;
        if (playerController != null && (playerController.IsSprinting || playerController.IsTacSprinting) && !cwSprintShootSkillUnlocked)
        {
            if (triggerWanted)
            {
                playerController.CancelSprintForCombat();
                swapReadyTime = Mathf.Max(swapReadyTime, Time.time + sprintToFireDelay);
            }
            return;
        }

        bool triggerHeld = isFullAuto ? Mouse.current.leftButton.isPressed : Mouse.current.leftButton.wasPressedThisFrame;
        if (triggerHeld && Time.time >= nextFireTime)
        {
            if (totalInGun >= 1) FireShot();
            else if (infiniteReserveAmmo || reserveAmmo >= 1) StartReload();
            else if (Mouse.current.leftButton.wasPressedThisFrame && audioSynth != null) audioSynth.PlayDryFire();
        }
    }

    private void FireShot()
    {
        nextFireTime = Time.time + (60f / fireRateRPM);

        if (currentMagAmmo >= 1) { currentMagAmmo--; chamberedRound = true; }
        else if (chamberedRound) { chamberedRound = false; }

        bool mounted = weaponHolder != null && weaponHolder.currentMount != TacticalWeaponHolder.MountSide.None;
        bool ads = Mouse.current.rightButton.isPressed || mounted;
        Vector3 baseDir = playerCamera != null ? playerCamera.transform.forward : transform.forward;
        float spreadAmt = ads ? (hipSpreadDegrees * 0.06f) : hipSpreadDegrees;
        Vector3 aimDir = Quaternion.Euler(Random.Range(-spreadAmt, spreadAmt), Random.Range(-spreadAmt, spreadAmt), 0f) * baseDir;

        Vector3 spawnPos = muzzlePoint != null ? muzzlePoint.position : (playerCamera.transform.position + baseDir * 0.5f);
        GameObject bulletObj = new GameObject("Tac_Round");
        bulletObj.transform.position = spawnPos;
        TacticalBullet bullet = bulletObj.AddComponent(typeof(TacticalBullet)) as TacticalBullet;
        LayerMask mask = weaponHolder != null ? weaponHolder.environmentMask : ~0;
        bullet.Initialize(aimDir, muzzleVelocity * (isSuppressed ? 1.05f : 1.0f), bulletDamage, mask, true);

        if (!isSuppressed && muzzleLight != null) { muzzleLight.enabled = true; muzzleFlashTimer = 0.035f; }
        if (!isSuppressed && muzzleFlashMesh != null)
        {
            muzzleFlashMesh.SetActive(true);
            muzzleFlashMesh.transform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        }
        if (audioSynth != null) { if (isSuppressed) audioSynth.PlaySuppressed(); else audioSynth.PlayGunshot(); }

        float mult = (mounted ? mountedRecoilMultiplier : (ads ? adsRecoilMultiplier : 1f)) * attachmentRecoilMult;
        currentKickOffset += new Vector3(0f, 0.004f * mult, -kickbackDistance * mult);

        if (playerController != null)
        {
            float yawKick = Random.Range(-horizontalRecoil, horizontalRecoil) * mult;
            playerController.AddRecoilKick(verticalRecoil * mult, yawKick);
        }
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
        (shell.GetComponent(typeof(Renderer)) as Renderer).material.color = new Color(0.88f, 0.72f, 0.22f);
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
        TacticalFireSupport fs = FindAnyObjectByType(typeof(TacticalFireSupport)) as TacticalFireSupport;
        if (fs != null) fs.BroadcastFragOut("OPERATOR: RELOADING! COVER ME!", true);

        bool hasChamber = (currentMagAmmo + (chamberedRound ? 1 : 0)) >= 1;
        if (hasChamber) { chamberedRound = true; currentMagAmmo = 0; currentReloadDuration = tacticalReloadTime; }
        else { chamberedRound = false; currentReloadDuration = dryReloadTime; }
        reloadEndTime = Time.time + currentReloadDuration;
    }

    private void FinishReload()
    {
        int needed = magazineSize - currentMagAmmo;
        int loaded = infiniteReserveAmmo ? needed : Mathf.Min(needed, reserveAmmo);
        currentMagAmmo += loaded;
        if (!infiniteReserveAmmo) reserveAmmo -= loaded;
        isReloading = false;
        swapReadyTime = Time.time + 0.25f;
        if (audioSynth != null) audioSynth.PlayDryFire();
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale) return;
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.box);
            hudStyle.fontSize = 14; hudStyle.fontStyle = FontStyle.Bold;
            hudStyle.alignment = TextAnchor.MiddleRight; hudStyle.normal.textColor = Color.white;
            reloadBarStyle = new GUIStyle(GUI.skin.box);
            reloadBarStyle.fontSize = 13; reloadBarStyle.fontStyle = FontStyle.Bold;
            reloadBarStyle.alignment = TextAnchor.MiddleCenter; reloadBarStyle.normal.textColor = new Color(1f, 0.85f, 0.25f);
        }

        string modeText = isFullAuto ? "[AUTO]" : "[SEMI]";
        string resText = infiniteReserveAmmo ? "INF" : reserveAmmo.ToString();
        string ammoText = isReloading ? "RELOADING..." : (currentMagAmmo + (chamberedRound ? "+1" : "") + " / " + resText);
        GUI.backgroundColor = new Color(0.06f, 0.06f, 0.06f, 0.88f);
        GUI.Box(new Rect(Screen.width - 415f, Screen.height - 78f, 398f, 58f), weaponName + "\n" + modeText + "  " + ammoText + "  (B: Mode | R: Reload)", hudStyle);

        if (isReloading)
        {
            float left = Mathf.Max(0f, reloadEndTime - Time.time);
            float pct = Mathf.Clamp01(1f - (left / Mathf.Max(0.1f, currentReloadDuration)));
            float bx = (Screen.width - 220f) * 0.5f; float by = Screen.height * 0.58f;
            GUI.backgroundColor = new Color(0.06f, 0.06f, 0.06f, 0.90f);
            GUI.Box(new Rect(bx, by, 220f, 34f), "RELOADING... " + left.ToString("F1") + "s", reloadBarStyle);
            GUI.color = new Color(1f, 0.78f, 0.2f, 0.95f);
            GUI.DrawTexture(new Rect(bx + 6f, by + 27f, 208f * pct, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        else if (swapReadyTime > Time.time)
        {
            float cLeft = swapReadyTime - Time.time;
            GUI.backgroundColor = new Color(0.06f, 0.06f, 0.06f, 0.88f);
            GUI.Box(new Rect((Screen.width - 190f) * 0.5f, Screen.height * 0.58f, 190f, 28f), "COCKING BOLT... " + cLeft.ToString("F1") + "s", reloadBarStyle);
        }
    }
}



