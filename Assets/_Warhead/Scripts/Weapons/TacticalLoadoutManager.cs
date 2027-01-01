using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalLoadoutManager : MonoBehaviour
{
    public TacticalFirearm firearm;
    public TacticalWeaponHolder holder;
    public bool IsSniperScoped { get; private set; }

    private int activeSlot = -1;
    private GameObject[] weaponVisuals = new GameObject[3];
    private GameObject muzzleCone;

    void Start()
    {
        if (firearm == null) firearm = GetComponent(typeof(TacticalFirearm)) as TacticalFirearm;
        if (holder == null) holder = GetComponentInParent(typeof(TacticalWeaponHolder)) as TacticalWeaponHolder;

        TacticalEquipment eq = gameObject.GetComponent(typeof(TacticalEquipment)) as TacticalEquipment;
        if (eq == null)
        {
            eq = gameObject.AddComponent(typeof(TacticalEquipment)) as TacticalEquipment;
            eq.playerCamera = firearm != null ? firearm.playerCamera : Camera.main;
            eq.weaponSwayTransform = transform;
        }

        Transform rb = transform.Find("RifleBody"); if (rb != null) rb.gameObject.SetActive(false);
        Transform fs = transform.Find("FrontSight"); if (fs != null) fs.gameObject.SetActive(false);
        BuildProceduralArsenal();
        EquipSlot(0);
    }

    private GameObject MakePart(Transform parent, string n, Vector3 pos, Vector3 rot, Vector3 scl, Color col)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n; g.layer = gameObject.layer;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localEulerAngles = rot; g.transform.localScale = scl;
        Collider c = g.GetComponent(typeof(Collider)) as Collider; if (c != null) Destroy(c);
        Renderer r = g.GetComponent(typeof(Renderer)) as Renderer; if (r != null) r.material.color = col;
        return g;
    }

    private void BuildProceduralArsenal()
    {
        Color gunMetal = new Color(0.14f, 0.15f, 0.16f);
        Color darkPoly = new Color(0.08f, 0.08f, 0.09f);
        Color oliveTac = new Color(0.20f, 0.23f, 0.17f);

        GameObject ar = new GameObject("Model_KA203"); ar.layer = gameObject.layer; ar.transform.SetParent(transform, false);
        MakePart(ar.transform, "Receiver", new Vector3(0f, 0f, 0.10f), Vector3.zero, new Vector3(0.052f, 0.085f, 0.34f), gunMetal);
        MakePart(ar.transform, "Handguard", new Vector3(0f, 0.005f, 0.34f), Vector3.zero, new Vector3(0.046f, 0.068f, 0.20f), darkPoly);
        MakePart(ar.transform, "Barrel", new Vector3(0f, 0.012f, 0.52f), Vector3.zero, new Vector3(0.018f, 0.018f, 0.22f), gunMetal);
        MakePart(ar.transform, "Stock", new Vector3(0f, -0.015f, -0.14f), Vector3.zero, new Vector3(0.042f, 0.09f, 0.20f), darkPoly);
        MakePart(ar.transform, "CurvedMag", new Vector3(0f, -0.12f, 0.18f), new Vector3(-16f, 0f, 0f), new Vector3(0.036f, 0.18f, 0.065f), darkPoly);
        MakePart(ar.transform, "RearSightL", new Vector3(-0.014f, 0.062f, 0.02f), Vector3.zero, new Vector3(0.008f, 0.03f, 0.02f), gunMetal);
        MakePart(ar.transform, "RearSightR", new Vector3(0.014f, 0.062f, 0.02f), Vector3.zero, new Vector3(0.008f, 0.03f, 0.02f), gunMetal);
        MakePart(ar.transform, "FrontPost", new Vector3(0f, 0.065f, 0.58f), Vector3.zero, new Vector3(0.007f, 0.042f, 0.012f), gunMetal);
        weaponVisuals[0] = ar;

        GameObject sn = new GameObject("Model_Saber338"); sn.layer = gameObject.layer; sn.transform.SetParent(transform, false);
        MakePart(sn.transform, "Chassis", new Vector3(0f, -0.01f, 0.16f), Vector3.zero, new Vector3(0.056f, 0.08f, 0.52f), oliveTac);
        MakePart(sn.transform, "HeavyBarrel", new Vector3(0f, 0.012f, 0.62f), Vector3.zero, new Vector3(0.022f, 0.022f, 0.46f), gunMetal);
        MakePart(sn.transform, "MuzzleBrake", new Vector3(0f, 0.012f, 0.86f), Vector3.zero, new Vector3(0.034f, 0.028f, 0.06f), darkPoly);
        MakePart(sn.transform, "ScopeTube", new Vector3(0f, 0.068f, 0.14f), Vector3.zero, new Vector3(0.036f, 0.036f, 0.28f), darkPoly);
        MakePart(sn.transform, "BoxMag", new Vector3(0f, -0.10f, 0.16f), Vector3.zero, new Vector3(0.042f, 0.12f, 0.09f), darkPoly);
        weaponVisuals[1] = sn;

        GameObject pi = new GameObject("Model_1A9mm"); pi.layer = gameObject.layer; pi.transform.SetParent(transform, false);
        MakePart(pi.transform, "Slide", new Vector3(0f, 0.02f, 0.14f), Vector3.zero, new Vector3(0.036f, 0.045f, 0.21f), gunMetal);
        MakePart(pi.transform, "Grip", new Vector3(0f, -0.055f, 0.07f), new Vector3(14f, 0f, 0f), new Vector3(0.034f, 0.12f, 0.048f), darkPoly);
        MakePart(pi.transform, "PistolPost", new Vector3(0f, 0.05f, 0.23f), Vector3.zero, new Vector3(0.006f, 0.018f, 0.01f), Color.green);
        weaponVisuals[2] = pi;

        muzzleCone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        muzzleCone.name = "MuzzleFlashCross"; muzzleCone.layer = gameObject.layer;
        muzzleCone.transform.SetParent(firearm != null && firearm.muzzlePoint != null ? firearm.muzzlePoint : transform, false);
        muzzleCone.transform.localScale = new Vector3(0.14f, 0.025f, 0.08f);
        Collider mc = muzzleCone.GetComponent(typeof(Collider)) as Collider; if (mc != null) Destroy(mc);
        Renderer mr = muzzleCone.GetComponent(typeof(Renderer)) as Renderer; if (mr != null) mr.material.color = new Color(1f, 0.85f, 0.25f);
        muzzleCone.SetActive(false);
        if (firearm != null) firearm.muzzleFlashMesh = muzzleCone;
    }
    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) EquipSlot(0);
            else if (kb.digit2Key.wasPressedThisFrame) EquipSlot(1);
            else if (kb.digit3Key.wasPressedThisFrame) EquipSlot(2);
        }

        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (scroll >= 0.1f) EquipSlot((activeSlot + 2) % 3);
            else if (-0.1f >= scroll) EquipSlot((activeSlot + 1) % 3);
        }

        Camera cam = firearm != null ? firearm.playerCamera : null;
        bool aiming = (Mouse.current != null && Mouse.current.rightButton.isPressed) || (holder != null && holder.currentMount != TacticalWeaponHolder.MountSide.None);
        IsSniperScoped = (activeSlot == 1) && aiming && (cam != null && 34f >= cam.fieldOfView);

        if (weaponVisuals[1] != null)
        {
            bool shouldShowMesh = (activeSlot == 1) && !IsSniperScoped;
            if (weaponVisuals[1].activeSelf != shouldShowMesh) weaponVisuals[1].SetActive(shouldShowMesh);
        }
    }

    private void EquipSlot(int slot)
    {
        if (activeSlot == slot) return;
        activeSlot = slot;
        for (int i = 0; 3 != i; i++) if (weaponVisuals[i] != null) weaponVisuals[i].SetActive(i == slot);
        if (firearm == null || holder == null) return; firearm.TriggerBoltCock(0.35f);

        if (slot == 0)
        {
            firearm.weaponName = "[1] KA-203 TRISHUL (7.62mm) | G: Frag | V: Melee";
            firearm.isFullAuto = true; firearm.magazineSize = 30; firearm.fireRateRPM = 600f;
            firearm.muzzleVelocity = 715f; firearm.bulletDamage = 38f;
            firearm.verticalRecoil = 1.55f; firearm.horizontalRecoil = 0.6f;
            holder.adsFOV = 55f; holder.adsPosition = new Vector3(0f, -0.065f, 0.28f);
            if (firearm.muzzlePoint != null) firearm.muzzlePoint.localPosition = new Vector3(0f, 0.015f, 0.64f);
        }
        else if (slot == 1)
        {
            firearm.weaponName = "[2] SABER .338 SNIPER | G: Frag | V: Melee";
            firearm.isFullAuto = false; firearm.magazineSize = 10; firearm.fireRateRPM = 65f;
            firearm.muzzleVelocity = 920f; firearm.bulletDamage = 115f;
            firearm.verticalRecoil = 4.2f; firearm.horizontalRecoil = 0.8f;
            holder.adsFOV = 20f; holder.adsPosition = new Vector3(0f, -0.068f, 0.16f);
            if (firearm.muzzlePoint != null) firearm.muzzlePoint.localPosition = new Vector3(0f, 0.015f, 0.90f);
        }
        else
        {
            firearm.weaponName = "[3] PISTOL AUTO 1A (9mm) | G: Frag | V: Melee";
            firearm.isFullAuto = false; firearm.magazineSize = 13; firearm.fireRateRPM = 420f;
            firearm.muzzleVelocity = 380f; firearm.bulletDamage = 26f;
            firearm.verticalRecoil = 1.1f; firearm.horizontalRecoil = 0.35f;
            holder.adsFOV = 64f; holder.adsPosition = new Vector3(0f, -0.052f, 0.34f);
            if (firearm.muzzlePoint != null) firearm.muzzlePoint.localPosition = new Vector3(0f, 0.025f, 0.26f);
        }
    }
}

