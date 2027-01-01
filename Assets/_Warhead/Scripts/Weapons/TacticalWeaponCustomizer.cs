using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalWeaponCustomizer : MonoBehaviour
{
    public TacticalFirearm firearm;
    public TacticalWeaponHolder holder;
    public TacticalLoadoutManager loadout;

    public bool hasOptic = true;
    public bool hasSuppressor = false;
    public bool hasLaser = true;

    private GameObject opticGroup;
    private GameObject suppressorMesh;
    private GameObject laserModule;
    private LineRenderer laserBeam;
    private GUIStyle modHudStyle;
    private float inspectTimer = 0f;

    void Start()
    {
        if (firearm == null) firearm = GetComponent(typeof(TacticalFirearm)) as TacticalFirearm;
        if (holder == null) holder = GetComponentInParent(typeof(TacticalWeaponHolder)) as TacticalWeaponHolder;
        if (loadout == null) loadout = GetComponent(typeof(TacticalLoadoutManager)) as TacticalLoadoutManager;

        TacticalScopeOverlay old2DScope = GetComponent(typeof(TacticalScopeOverlay)) as TacticalScopeOverlay;
        if (old2DScope != null) old2DScope.enabled = false;

        BuildContractWarsAttachments();
        RefreshAttachments();
    }

    private GameObject MakeShape(PrimitiveType pt, Transform p, string n, Vector3 pos, Vector3 rot, Vector3 scl, Color col)
    {
        GameObject g = GameObject.CreatePrimitive(pt);
        g.name = n; g.layer = gameObject.layer; g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localEulerAngles = rot; g.transform.localScale = scl;
        Destroy(g.GetComponent(typeof(Collider)));
        Renderer r = g.GetComponent(typeof(Renderer)) as Renderer;
        if (r != null) r.material.color = col;
        return g;
    }

    private void BuildContractWarsAttachments()
    {
        Color tubeBlack = new Color(0.07f, 0.07f, 0.08f);
        Color knobGray = new Color(0.13f, 0.14f, 0.15f);
        Color crossBlack = new Color(0.02f, 0.02f, 0.02f);
        Color centerRed = new Color(0.9f, 0.12f, 0.12f);

        opticGroup = new GameObject("CW_CylindricalTubeScope");
        opticGroup.layer = gameObject.layer; opticGroup.transform.SetParent(transform, false);
        opticGroup.transform.localPosition = new Vector3(0f, 0.076f, 0.13f);

        MakeShape(PrimitiveType.Cube, opticGroup.transform, "RailClamp", new Vector3(0f, -0.026f, 0f), Vector3.zero, new Vector3(0.032f, 0.014f, 0.09f), knobGray);

        int segs = 16;
        float radius = 0.023f;
        for (int i = 0; segs != i; i++)
        {
            float ang = (i * 360f) / segs;
            float rad = ang * Mathf.Deg2Rad;
            Vector3 segPos = new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f);
            MakeShape(PrimitiveType.Cube, opticGroup.transform, "TubeRing_" + i, segPos, new Vector3(0f, 0f, ang), new Vector3(0.0055f, 0.011f, 0.125f), tubeBlack);
        }

        MakeShape(PrimitiveType.Cylinder, opticGroup.transform, "LeftWindageKnob", new Vector3(-0.030f, 0f, -0.005f), new Vector3(0f, 0f, 90f), new Vector3(0.018f, 0.007f, 0.018f), knobGray);
        MakeShape(PrimitiveType.Cylinder, opticGroup.transform, "TopTurretCap", new Vector3(0f, 0.028f, -0.005f), Vector3.zero, new Vector3(0.014f, 0.005f, 0.014f), knobGray);

        MakeShape(PrimitiveType.Cube, opticGroup.transform, "CrossHorizontal", new Vector3(0f, 0f, 0.01f), Vector3.zero, new Vector3(0.042f, 0.0007f, 0.001f), crossBlack);
        MakeShape(PrimitiveType.Cube, opticGroup.transform, "CrossVertical", new Vector3(0f, 0f, 0.01f), Vector3.zero, new Vector3(0.0007f, 0.042f, 0.001f), crossBlack);
        MakeShape(PrimitiveType.Cube, opticGroup.transform, "OuterThickL", new Vector3(-0.015f, 0f, 0.01f), Vector3.zero, new Vector3(0.013f, 0.0018f, 0.001f), crossBlack);
        MakeShape(PrimitiveType.Cube, opticGroup.transform, "OuterThickR", new Vector3(0.015f, 0f, 0.01f), Vector3.zero, new Vector3(0.013f, 0.0018f, 0.001f), crossBlack);
        MakeShape(PrimitiveType.Cube, opticGroup.transform, "OuterThickB", new Vector3(0f, -0.015f, 0.01f), Vector3.zero, new Vector3(0.0018f, 0.013f, 0.001f), crossBlack);
        MakeShape(PrimitiveType.Cube, opticGroup.transform, "CenterPinDot", new Vector3(0f, 0f, 0.009f), Vector3.zero, new Vector3(0.0016f, 0.0016f, 0.001f), centerRed);

        suppressorMesh = MakeShape(PrimitiveType.Cylinder, transform, "CW_RoundSuppressor", new Vector3(0f, 0.012f, 0.72f), new Vector3(90f, 0f, 0f), new Vector3(0.032f, 0.11f, 0.032f), tubeBlack);
        laserModule = MakeShape(PrimitiveType.Cube, transform, "CW_PEQ15_Laser", new Vector3(0.030f, 0.012f, 0.36f), Vector3.zero, new Vector3(0.020f, 0.022f, 0.075f), knobGray);

        GameObject beamObj = new GameObject("LaserBeam");
        beamObj.transform.SetParent(laserModule.transform, false);
        laserBeam = beamObj.AddComponent(typeof(LineRenderer)) as LineRenderer;
        laserBeam.startWidth = 0.003f; laserBeam.endWidth = 0.003f;
        laserBeam.material = new Material(Shader.Find("Sprites/Default"));
        laserBeam.startColor = new Color(1f, 0.08f, 0.08f, 0.7f);
        laserBeam.endColor = new Color(1f, 0.08f, 0.08f, 0.95f);
        laserBeam.positionCount = 2;
    }
    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.hKey.wasPressedThisFrame) { hasOptic = !hasOptic; RefreshAttachments(); }
            if (kb.jKey.wasPressedThisFrame) { hasSuppressor = !hasSuppressor; RefreshAttachments(); }
            if (kb.kKey.wasPressedThisFrame) { hasLaser = !hasLaser; RefreshAttachments(); }
            if (kb.iKey.wasPressedThisFrame) inspectTimer = (inspectTimer > 0f) ? 0f : 2.6f;
        }
                bool cancelInspect = (Mouse.current != null && (Mouse.current.rightButton.isPressed || Mouse.current.leftButton.isPressed)) || (holder != null && holder.currentMount != TacticalWeaponHolder.MountSide.None);
        if (cancelInspect) inspectTimer = 0f;

        if (inspectTimer > 0f)
        {
            inspectTimer -= Time.deltaTime;
            float p = Mathf.Sin(Mathf.Clamp01(1f - (inspectTimer / 2.6f)) * Mathf.PI);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(14f * p, -38f * p, 28f * p), Time.deltaTime * 10f);
        }
        else
        {
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.identity, Time.deltaTime * 18f);
            SyncBoreAndSightAlignment();
        }
        UpdateLaserRaycast();
    }

    private void RefreshAttachments()
    {
        if (opticGroup != null) opticGroup.SetActive(hasOptic);
        if (suppressorMesh != null) suppressorMesh.SetActive(hasSuppressor);
        if (laserModule != null) laserModule.SetActive(hasLaser);
        if (laserBeam != null) laserBeam.enabled = hasLaser;
        if (firearm != null)
        {
            firearm.isSuppressed = hasSuppressor;
            float recMult = 1.0f;
            if (hasSuppressor) recMult *= 0.78f;
            if (hasOptic) recMult *= 0.85f;
            firearm.attachmentRecoilMult = recMult;
            firearm.hipSpreadDegrees = hasLaser ? 1.15f : 3.45f;
        }
    }

    private void SyncBoreAndSightAlignment()
    {
        if (firearm == null || holder == null) return;
        bool isSniper = firearm.weaponName.Contains("SABER");
        bool isPistol = firearm.weaponName.Contains("PISTOL");

        Transform oldScope = transform.Find("Model_Saber338/ScopeTube");
        if (oldScope != null) oldScope.gameObject.SetActive(false);

        Transform arFrontPost = transform.Find("Model_KA203/FrontPost");
        Transform arRearL = transform.Find("Model_KA203/RearSightL");
        Transform arRearR = transform.Find("Model_KA203/RearSightR");
        if (arFrontPost != null) arFrontPost.gameObject.SetActive(!hasOptic);
        if (arRearL != null) arRearL.gameObject.SetActive(!hasOptic);
        if (arRearR != null) arRearR.gameObject.SetActive(!hasOptic);

        Transform piPost = transform.Find("Model_1A9mm/PistolPost");
        if (piPost != null) piPost.gameObject.SetActive(!hasOptic);

        if (isSniper)
        {
            Transform snMesh = transform.Find("Model_Saber338");
            if (snMesh != null && !snMesh.gameObject.activeSelf) snMesh.gameObject.SetActive(true);
            opticGroup.transform.localPosition = new Vector3(0f, 0.062f, 0.14f);
            opticGroup.transform.localScale = new Vector3(1.15f, 1.15f, 1.85f);
            suppressorMesh.transform.localPosition = new Vector3(0f, 0.012f, 0.94f);
            suppressorMesh.transform.localScale = new Vector3(0.036f, 0.11f, 0.036f);
            laserModule.transform.localPosition = new Vector3(0.034f, -0.005f, 0.38f);
            laserModule.transform.localScale = new Vector3(0.020f, 0.022f, 0.075f);
            holder.adsPosition = hasOptic ? new Vector3(0f, -0.062f, 0.08f) : new Vector3(0f, -0.034f, 0.22f);
            holder.adsFOV = hasOptic ? 20f : 48f;
        }
        else if (isPistol)
        {
            opticGroup.transform.localPosition = new Vector3(0f, 0.058f, 0.11f);
            opticGroup.transform.localScale = new Vector3(0.68f, 0.68f, 0.55f);
            suppressorMesh.transform.localPosition = new Vector3(0f, 0.020f, 0.285f);
            suppressorMesh.transform.localScale = new Vector3(0.024f, 0.052f, 0.024f);
            laserModule.transform.localPosition = new Vector3(0f, -0.008f, 0.185f);
            laserModule.transform.localScale = new Vector3(0.022f, 0.016f, 0.048f);
            holder.adsPosition = hasOptic ? new Vector3(0f, -0.058f, 0.22f) : new Vector3(0f, -0.056f, 0.32f);
            holder.adsFOV = hasOptic ? 56f : 64f;
        }
        else
        {
            opticGroup.transform.localPosition = new Vector3(0f, 0.076f, 0.12f);
            opticGroup.transform.localScale = Vector3.one;
            suppressorMesh.transform.localPosition = new Vector3(0f, 0.012f, 0.69f);
            suppressorMesh.transform.localScale = new Vector3(0.032f, 0.095f, 0.032f);
            laserModule.transform.localPosition = new Vector3(0.030f, 0.010f, 0.35f);
            laserModule.transform.localScale = new Vector3(0.020f, 0.022f, 0.075f);
            holder.adsPosition = hasOptic ? new Vector3(0f, -0.076f, 0.09f) : new Vector3(0f, -0.080f, 0.26f);
            holder.adsFOV = hasOptic ? 42f : 55f;
        }

        holder.mountedWeaponPos = holder.adsPosition;
    }

    private void UpdateLaserRaycast()
    {
        if (!hasLaser || laserBeam == null || laserModule == null) return;
        Vector3 start = laserModule.transform.position + laserModule.transform.forward * 0.045f;
        Vector3 barrelDir = laserModule.transform.forward;

        bool isAds = (Mouse.current != null && Mouse.current.rightButton.isPressed) || (holder != null && holder.currentMount != TacticalWeaponHolder.MountSide.None);
        if (isAds && firearm != null && firearm.playerCamera != null && 0f >= inspectTimer)
        {
            Transform cam = firearm.playerCamera.transform;
            Vector3 convergePt = cam.position + cam.forward * 45f;
            if (Physics.Raycast(cam.position, cam.forward, out RaycastHit cHit, 60f, holder != null ? holder.environmentMask : ~0, QueryTriggerInteraction.Ignore))
            {
                convergePt = cHit.point;
            }
            barrelDir = (convergePt - start).normalized;
        }

        Vector3 end = start + barrelDir * 55f;
        if (Physics.Raycast(start, barrelDir, out RaycastHit hit, 55f, holder != null ? holder.environmentMask : ~0, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.root.CompareTag("Player")) end = hit.point;
        }
        laserBeam.SetPosition(0, start);
        laserBeam.SetPosition(1, end);
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale) return;
        if (modHudStyle == null)
        {
            modHudStyle = new GUIStyle(GUI.skin.box);
            modHudStyle.fontSize = 12; modHudStyle.fontStyle = FontStyle.Bold;
            modHudStyle.alignment = TextAnchor.MiddleRight; modHudStyle.normal.textColor = new Color(0.75f, 0.95f, 0.8f);
        }
        string txt = "CW MODS [I: Inspect | X: Flash] | [H] Optic: " + (hasOptic ? "CW TUBE" : "IRON") + "   [J] Suppressor: " + (hasSuppressor ? "ON" : "OFF") + "   [K] Laser: " + (hasLaser ? "ON" : "OFF");
        GUI.backgroundColor = new Color(0.05f, 0.07f, 0.06f, 0.85f);
        GUI.Box(new Rect(Screen.width - 595f, Screen.height - 112f, 575f, 28f), txt, modHudStyle);
    }
}







