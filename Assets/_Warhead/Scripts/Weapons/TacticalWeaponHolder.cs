using UnityEngine;
using UnityEngine.InputSystem;

public class TacticalWeaponHolder : MonoBehaviour
{
    public enum MountSide { None, LowCover, LeftWall, RightWall }

    public Camera playerCamera;
    public Transform weaponSwayTransform;
    public TacticalPlayerController playerController;

    public Vector3 hipPosition = new Vector3(0.22f, -0.20f, 0.40f);
    public Vector3 hipRotation = Vector3.zero;
    public Vector3 adsPosition = new Vector3(0f, -0.135f, 0.30f);
    public Vector3 adsRotation = Vector3.zero;

    public Vector3 normalSprintPosition = new Vector3(0.14f, -0.22f, 0.32f);
    public Vector3 normalSprintRotation = new Vector3(12f, -38f, 18f);
    public Vector3 tacSprintPosition = new Vector3(0.16f, -0.16f, 0.26f);
    public Vector3 tacSprintRotation = new Vector3(-58f, -18f, 26f);

    public Vector3 wallCompressedPosition = new Vector3(0.10f, -0.24f, 0.05f);
    public Vector3 wallCompressedRotation = new Vector3(-18f, -26f, 46f);
    public Vector3 wallCantedAdsPosition = new Vector3(0.03f, -0.15f, 0.10f);
    public Vector3 wallCantedAdsRotation = new Vector3(0f, 0f, 40f);

    public Vector3 mountedWeaponPos = new Vector3(0f, -0.135f, 0.28f);
    public float sideMountRollAngle = 11f;

    public float normalFOV = 75f;
    public float adsFOV = 55f;
    public float tacSprintFOV = 82f;
    public float poseSmoothSpeed = 14f;
    public float barrelCheckDistance = 1.15f;
    public float barrelCheckRadius = 0.09f;
    public float mountDetectRange = 1.45f;
    public LayerMask environmentMask = ~0;
    public MountSide currentMount = MountSide.None;

    public float swayAmount = 0.0018f;
    public float maxSwayAmount = 0.04f;
    public float swaySmoothSpeed = 10f;
    public float sprintBobFrequency = 11f;
    public float tacSprintBobFrequency = 15f;
    public float sprintBobAmplitude = 0.025f;

    private TacticalAntiClipCamera antiClip;
    private bool isObstructed = false;
    private float obstructionRatio = 0f;
    private float bobTimer = 0f;
    private float breathStamina = 4.0f;
    private bool isHoldingBreath = false;
    private MountSide availableMount = MountSide.None;
    private Vector3 candidateWorldEyePos;
    private float candidateMountYaw;
    private GUIStyle promptStyle;

    void Start()
    {
        if (playerController == null) playerController = GetComponentInParent(typeof(TacticalPlayerController)) as TacticalPlayerController;
        if (playerCamera != null)
        {
            playerCamera.nearClipPlane = 0.02f;
            playerCamera.fieldOfView = normalFOV;
            antiClip = gameObject.AddComponent(typeof(TacticalAntiClipCamera)) as TacticalAntiClipCamera;
            int weaponBit = antiClip.SetupOverlay(playerCamera, gameObject);
            environmentMask = environmentMask & (~weaponBit);
        }
    }

    void Update()
    {
        if (Mouse.current == null || Keyboard.current == null) return;
        ScanForMountCandidate();
        HandleMountInput();
        CheckWallProximity();
        UpdateWeaponPose();
        UpdateProceduralSwayAndBob();
    }
    private void ScanForMountCandidate()
    {
        if (currentMount != MountSide.None) { availableMount = currentMount; return; }
        availableMount = MountSide.None;
        if (playerCamera == null) return;

        Transform cam = playerCamera.transform;
        Vector3 flatFwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
        if (0.001f >= flatFwd.sqrMagnitude) flatFwd = transform.root.forward;
        flatFwd.Normalize();
        Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd).normalized;
        float baseYaw = Mathf.Atan2(flatFwd.x, flatFwd.z) * Mathf.Rad2Deg;
        Vector3 eyePos = cam.position;

        if (Physics.Raycast(eyePos + Vector3.down * 0.48f, flatFwd, out RaycastHit lowHit, mountDetectRange, environmentMask, QueryTriggerInteraction.Ignore) && (!lowHit.transform.root.CompareTag("Player") && !lowHit.collider.name.StartsWith("Wall_")))
        {
            float topY = lowHit.collider.bounds.max.y;
            bool topClear = !Physics.Raycast(new Vector3(eyePos.x, topY + 0.18f, eyePos.z), flatFwd, lowHit.distance + 0.4f, environmentMask, QueryTriggerInteraction.Ignore);
            if (topClear && (eyePos.y + 0.15f) >= topY && (topY - (eyePos.y - 1.5f)) >= 0.5f)
            {
                availableMount = MountSide.LowCover;
                candidateWorldEyePos = new Vector3(lowHit.point.x, topY + 0.22f, lowHit.point.z) - flatFwd * 0.12f;
                candidateMountYaw = baseYaw;
                return;
            }
        }

        if (Physics.Raycast(eyePos, flatFwd, out RaycastHit wHit, mountDetectRange, environmentMask, QueryTriggerInteraction.Ignore) && (!wHit.transform.root.CompareTag("Player") && !wHit.collider.name.StartsWith("Wall_")))
        {
            for (int step = 1; 6 >= step; step++)
            {
                float off = step * 0.18f;
                if (!Physics.Raycast(eyePos + flatRight * off, flatFwd, wHit.distance + 0.45f, environmentMask, QueryTriggerInteraction.Ignore) && !Physics.Raycast(eyePos, flatRight, off + 0.12f, environmentMask, QueryTriggerInteraction.Ignore))
                {
                    availableMount = MountSide.LeftWall; candidateWorldEyePos = eyePos + flatRight * (off + 0.10f); candidateMountYaw = baseYaw; return;
                }
                if (!Physics.Raycast(eyePos - flatRight * off, flatFwd, wHit.distance + 0.45f, environmentMask, QueryTriggerInteraction.Ignore) && !Physics.Raycast(eyePos, -flatRight, off + 0.12f, environmentMask, QueryTriggerInteraction.Ignore))
                {
                    availableMount = MountSide.RightWall; candidateWorldEyePos = eyePos - flatRight * (off + 0.10f); candidateMountYaw = baseYaw; return;
                }
            }
        }
        else
        {
            bool lHit = Physics.Raycast(eyePos - flatRight * 0.35f, flatFwd, out RaycastHit lh, mountDetectRange, environmentMask, QueryTriggerInteraction.Ignore);
            bool rHit = Physics.Raycast(eyePos + flatRight * 0.35f, flatFwd, out RaycastHit rh, mountDetectRange, environmentMask, QueryTriggerInteraction.Ignore);
            if (lHit && !rHit && (!lh.transform.root.CompareTag("Player") && !lh.collider.name.StartsWith("Wall_"))) { availableMount = MountSide.LeftWall; candidateWorldEyePos = eyePos + flatRight * 0.22f; candidateMountYaw = baseYaw; }
            else if (rHit && !lHit && (!rh.transform.root.CompareTag("Player") && !rh.collider.name.StartsWith("Wall_"))) { availableMount = MountSide.RightWall; candidateWorldEyePos = eyePos - flatRight * 0.22f; candidateMountYaw = baseYaw; }
        }
    }

    private void HandleMountInput()
    {
        var kb = Keyboard.current;
        if (kb.tKey.wasPressedThisFrame)
        {
            if (currentMount != MountSide.None) ExitMount();
            else if (availableMount != MountSide.None) EnterMount(availableMount);
            return;
        }
        if (currentMount != MountSide.None && (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed || kb.spaceKey.wasPressedThisFrame)) ExitMount();
    }

    private void EnterMount(MountSide side)
    {
        currentMount = side;
        if (playerController == null) return;
        float roll = (side == MountSide.LeftWall) ? -sideMountRollAngle : ((side == MountSide.RightWall) ? sideMountRollAngle : 0f);
        playerController.EngageWorldMount(candidateWorldEyePos, candidateMountYaw, roll);
    }

    private void ExitMount() { currentMount = MountSide.None; if (playerController != null) playerController.ReleaseMountLock(); }

    private void CheckWallProximity()
    {
        if (currentMount != MountSide.None) { isObstructed = false; obstructionRatio = 0f; return; }
        Transform cam = playerCamera != null ? playerCamera.transform : transform.parent;
        Vector3 rOrig = cam.position + cam.right * 0.20f - cam.up * 0.12f;
        float closest = barrelCheckDistance; bool found = false;
        if (Physics.SphereCast(cam.position, barrelCheckRadius, cam.forward, out RaycastHit cH, barrelCheckDistance, environmentMask, QueryTriggerInteraction.Ignore) && !cH.transform.root.CompareTag("Player")) { closest = Mathf.Min(closest, cH.distance); found = true; }
        if (Physics.SphereCast(rOrig, barrelCheckRadius, cam.forward, out RaycastHit bH, barrelCheckDistance, environmentMask, QueryTriggerInteraction.Ignore) && !bH.transform.root.CompareTag("Player")) { closest = Mathf.Min(closest, bH.distance); found = true; }
        isObstructed = found; obstructionRatio = found ? Mathf.Clamp01(1.15f - (closest / barrelCheckDistance)) : 0f;
    }

    private void UpdateWeaponPose()
    {
        bool mounted = currentMount != MountSide.None;
        bool ads = Mouse.current.rightButton.isPressed || mounted;
        bool tacSprint = playerController != null && playerController.IsTacSprinting && !mounted && !ads;
        bool normSprint = playerController != null && playerController.IsSprinting && !tacSprint && !mounted && !ads;

        Vector3 tPos = ads ? adsPosition : hipPosition;
        Quaternion tRot = Quaternion.Euler(ads ? adsRotation : hipRotation);

        if (mounted) { tPos = adsPosition; tRot = Quaternion.Euler(adsRotation); }
        else if (tacSprint) { tPos = tacSprintPosition; tRot = Quaternion.Euler(tacSprintRotation); }
        else if (normSprint) { tPos = normalSprintPosition; tRot = Quaternion.Euler(normalSprintRotation); }
        else if (isObstructed && obstructionRatio >= 0.15f)
        {
            if (ads)
            {
                tPos = new Vector3(adsPosition.x, adsPosition.y, Mathf.Lerp(adsPosition.z, adsPosition.z - 0.06f, obstructionRatio));
                tRot = Quaternion.Euler(adsRotation);
            }
            else
            {
                tPos = Vector3.Lerp(hipPosition, wallCompressedPosition, obstructionRatio);
                tRot = Quaternion.Slerp(Quaternion.Euler(hipRotation), Quaternion.Euler(wallCompressedRotation), obstructionRatio);
            }
        }

        transform.localPosition = Vector3.Lerp(transform.localPosition, tPos, Time.deltaTime * poseSmoothSpeed);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, tRot, Time.deltaTime * poseSmoothSpeed);

        if (playerCamera != null)
        {
            isHoldingBreath = ads && Keyboard.current.leftAltKey.isPressed && breathStamina > 0.1f; if (isHoldingBreath) breathStamina = Mathf.Max(0f, breathStamina - Time.deltaTime); else breathStamina = Mathf.Min(4.0f, breathStamina + Time.deltaTime * 0.8f); float fov = ads ? (isHoldingBreath ? adsFOV * 0.86f : adsFOV) : (tacSprint ? tacSprintFOV : normalFOV);
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, fov, Time.deltaTime * poseSmoothSpeed);
            if (antiClip != null) antiClip.SyncFOV();
        }
    }

    private void UpdateProceduralSwayAndBob()
    {
        if (weaponSwayTransform == null || Cursor.lockState != CursorLockMode.Locked) return;
        Vector2 delta = Mouse.current.delta.ReadValue();
        float mult = isHoldingBreath ? 0.01f : ((Mouse.current.rightButton.isPressed || currentMount != MountSide.None) ? 0.2f : 1f);
        Vector3 sway = new Vector3(Mathf.Clamp(-delta.x * swayAmount * mult, -maxSwayAmount, maxSwayAmount), Mathf.Clamp(-delta.y * swayAmount * mult, -maxSwayAmount, maxSwayAmount), 0f);
        Vector3 bob = Vector3.zero;
        if (playerController != null && playerController.IsSprinting && currentMount == MountSide.None)
        {
            float freq = playerController.IsTacSprinting ? tacSprintBobFrequency : sprintBobFrequency;
            float amp = playerController.IsTacSprinting ? sprintBobAmplitude * 1.35f : sprintBobAmplitude;
            bobTimer += Time.deltaTime * freq;
            bob = new Vector3(Mathf.Cos(bobTimer * 0.5f) * amp, Mathf.Abs(Mathf.Sin(bobTimer)) * amp, 0f);
        }
        else bobTimer = 0f;
        weaponSwayTransform.localPosition = Vector3.Lerp(weaponSwayTransform.localPosition, sway + bob, Time.deltaTime * swaySmoothSpeed);
    }

    void OnGUI()
    {
        if (0.01f >= Time.timeScale || (currentMount == MountSide.None && availableMount == MountSide.None)) return; if (currentMount == MountSide.None && Mouse.current != null && Mouse.current.rightButton.isPressed) return;
        if (promptStyle == null)
        {
            promptStyle = new GUIStyle(GUI.skin.box);
            promptStyle.fontSize = 16; promptStyle.fontStyle = FontStyle.Bold;
            promptStyle.alignment = TextAnchor.MiddleCenter; promptStyle.normal.textColor = Color.white;
        }
        string label = (currentMount != MountSide.None) ? "[T]  UNMOUNT" : "[T]  MOUNT";
        GUI.backgroundColor = new Color(0.08f, 0.08f, 0.08f, 0.88f);
        GUI.Box(new Rect((Screen.width - 165f) * 0.5f, Screen.height * 0.62f, 165f, 38f), label, promptStyle);
    }
}




