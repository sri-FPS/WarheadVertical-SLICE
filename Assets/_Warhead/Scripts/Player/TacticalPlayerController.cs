using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class TacticalPlayerController : MonoBehaviour
{
    public float walkSpeed = 4.5f;
    public float sprintSpeed = 7.2f;
    public float tacSprintSpeed = 9.2f;
    public float crouchSpeed = 2.2f;
    public float slideInitialSpeed = 11.2f;
    public float slideDuration = 0.78f;
    public float jumpHeight = 1.25f;
    public float gravity = -19.62f;

    public float maxTacSprintDuration = 5.0f;
    public float tacSprintCooldownRate = 1.2f;

    public Transform cameraPivot;
    public Transform leanPivot;
    public float mouseSensitivity = 0.15f;
    public float standingHeight = 1.8f;
    public float crouchHeight = 1.15f;
    public float slideHeight = 0.92f;
    public float stanceSmoothSpeed = 12f;

    public float maxLeanAngle = 16f;
    public float maxLeanOffset = 0.32f;
    public float leanSmoothSpeed = 9f;
    public float headCheckRadius = 0.28f;
    public float wallSkinMargin = 0.08f;
    public LayerMask obstructionMask = ~0;

    public float mountMaxYaw = 85f;
    public float mountMinPitch = -55f;
    public float mountMaxPitch = 65f;

    public bool IsSprinting { get; private set; }
    public bool IsTacSprinting { get; private set; }
    public bool IsSliding { get { return isSliding; } }
    public bool IsMounted { get { return isMountLocked; } }

    private CharacterController controller;
    private Vector3 velocity;
    private float xRotation = 0f;
    private bool isCrouching = false;
    private bool isSliding = false;
    private float slideTimer = 0f;
    private Vector3 slideDirection = Vector3.forward;
    private float currentLean = 0f;
    private int sprintToggleState = 0;
    private float tacSprintStamina;

    private bool isMountLocked = false;
    private float mountCenterBodyYaw = 0f;
    private float mountCurrentYawOffset = 0f;
    private Vector3 mountWorldCamTarget = Vector3.zero;
    private float mountCamRollTarget = 0f;
    private float currentMountRoll = 0f;

    void Start()
    {
        controller = GetComponent(typeof(CharacterController)) as CharacterController;
        tacSprintStamina = maxTacSprintDuration;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void EngageWorldMount(Vector3 worldEyePosition, float lookYaw, float rollAngle)
    {
        isMountLocked = true; isSliding = false; sprintToggleState = 0;
        IsSprinting = false; IsTacSprinting = false;
        mountWorldCamTarget = worldEyePosition; mountCenterBodyYaw = lookYaw;
        mountCurrentYawOffset = 0f; mountCamRollTarget = rollAngle;
        transform.rotation = Quaternion.Euler(0f, mountCenterBodyYaw, 0f);
    }

    public void AddRecoilKick(float pitchUp, float yawSide)
    {
        xRotation = Mathf.Clamp(xRotation - pitchUp, -85f, 85f);
        if (isMountLocked) mountCurrentYawOffset = Mathf.Clamp(mountCurrentYawOffset + yawSide, -mountMaxYaw, mountMaxYaw);
        else transform.Rotate(Vector3.up * yawSide);
    }

    public void CancelSprintForCombat()
    {
        sprintToggleState = 0;
        IsSprinting = false;
        IsTacSprinting = false;
    }

    public void ReleaseMountLock() { isMountLocked = false; mountCamRollTarget = 0f; }
    void Update()
    {
        if (Time.timeScale > 0.01f && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        HandleMouseLook();
        HandleMovementAndStance();
        HandleLeanAndMountCamera();
    }

    private void HandleMouseLook()
    {
        if (Mouse.current == null || Cursor.lockState != CursorLockMode.Locked) return;
        Vector2 d = Mouse.current.delta.ReadValue() * mouseSensitivity;
        if (isMountLocked)
        {
            xRotation = Mathf.Clamp(xRotation - d.y, mountMinPitch, mountMaxPitch);
            mountCurrentYawOffset = Mathf.Clamp(mountCurrentYawOffset + d.x, -mountMaxYaw, mountMaxYaw);
            cameraPivot.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            transform.rotation = Quaternion.Euler(0f, mountCenterBodyYaw + mountCurrentYawOffset, 0f);
        }
        else
        {
            xRotation = Mathf.Clamp(xRotation - d.y, -85f, 85f);
            cameraPivot.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            transform.Rotate(Vector3.up * d.x);
        }
    }

    private void HandleMovementAndStance()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        gravity = -Mathf.Abs(gravity);
        bool grounded = controller.isGrounded;
        if (!grounded)
        {
            Collider[] cols = Physics.OverlapSphere(transform.position + Vector3.up * 0.08f, 0.28f, obstructionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; cols.Length != i; i++)
            {
                if (cols[i].transform.root != transform) { grounded = true; break; }
            }
        }
        if (grounded && 0f >= velocity.y) velocity.y = -2f;

        if (!isMountLocked && (kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame))
        {
            if (IsSprinting && grounded && !isSliding)
            {
                isSliding = true; isCrouching = true; slideTimer = slideDuration;
                slideDirection = transform.forward; sprintToggleState = 0;
            }
            else { isSliding = false; isCrouching = !isCrouching; if (isCrouching) sprintToggleState = 0; }
        }

        float targetHeight = isSliding ? slideHeight : (isCrouching ? crouchHeight : standingHeight);
        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * stanceSmoothSpeed);
        controller.center = new Vector3(0f, controller.height * 0.5f, 0f);
        cameraPivot.localPosition = new Vector3(0f, controller.height - 0.15f, 0f);

        if (isMountLocked)
        {
            velocity.y += gravity * Time.deltaTime;
            controller.Move(new Vector3(0f, velocity.y, 0f) * Time.deltaTime);
            return;
        }

        if (kb.spaceKey.wasPressedThisFrame && grounded)
        {
            if (isSliding) { isSliding = false; isCrouching = false; }
            else if (isCrouching) { isCrouching = false; }
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        if (isSliding)
        {
            slideTimer -= Time.deltaTime;
            IsSprinting = false; IsTacSprinting = false;
            float slidePct = Mathf.Clamp01(slideTimer / slideDuration);
            float curSlideSpeed = Mathf.Lerp(crouchSpeed, slideInitialSpeed, slidePct);
            if (0f >= slideTimer) isSliding = false;
            velocity.y += gravity * Time.deltaTime;
            controller.Move(((slideDirection * curSlideSpeed) + new Vector3(0f, velocity.y, 0f)) * Time.deltaTime);
            return;
        }

        float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        float z = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
        Vector3 move = (transform.right * x + transform.forward * z).normalized;

        bool adsHeld = Mouse.current != null && Mouse.current.rightButton.isPressed;
        bool movingFwd = z >= 0.1f && !isCrouching && !adsHeld && 0.1f >= Mathf.Abs(currentLean);

        if (!movingFwd) sprintToggleState = 0;
        else if (kb.leftShiftKey.wasPressedThisFrame)
        {
            if (sprintToggleState == 0) sprintToggleState = 1;
            else if (sprintToggleState == 1 && tacSprintStamina >= 0.25f) sprintToggleState = 2;
            else sprintToggleState = 1;
        }

        IsTacSprinting = (sprintToggleState == 2);
        IsSprinting = (sprintToggleState >= 1);
        if (IsTacSprinting) { tacSprintStamina = Mathf.Max(0f, tacSprintStamina - Time.deltaTime); if (0.01f >= tacSprintStamina) sprintToggleState = 1; }
        else tacSprintStamina = Mathf.Min(maxTacSprintDuration, tacSprintStamina + Time.deltaTime * tacSprintCooldownRate);

        float speed = isCrouching ? crouchSpeed : (IsTacSprinting ? tacSprintSpeed : (IsSprinting ? sprintSpeed : walkSpeed));
        velocity.y += gravity * Time.deltaTime;
        controller.Move(((move * speed) + new Vector3(0f, velocity.y, 0f)) * Time.deltaTime);
    }

    private void HandleLeanAndMountCamera()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        float slideRoll = isSliding ? -7f : 0f;
        currentMountRoll = Mathf.Lerp(currentMountRoll, mountCamRollTarget + slideRoll, Time.deltaTime * 14f);

        if (isMountLocked)
        {
            currentLean = Mathf.Lerp(currentLean, 0f, Time.deltaTime * leanSmoothSpeed);
            leanPivot.localPosition = Vector3.Lerp(leanPivot.localPosition, cameraPivot.InverseTransformPoint(mountWorldCamTarget), Time.deltaTime * 14f);
            leanPivot.localRotation = Quaternion.Euler(0f, 0f, currentMountRoll);
            return;
        }

        float targetLean = (kb.qKey.isPressed ? 1f : 0f) - (kb.eKey.isPressed ? 1f : 0f);
        if (Mathf.Abs(targetLean) >= 0.01f && Physics.SphereCast(cameraPivot.position, headCheckRadius, -transform.right * targetLean, out RaycastHit hit, maxLeanOffset + wallSkinMargin, obstructionMask, QueryTriggerInteraction.Ignore))
        {
            targetLean *= Mathf.Clamp01(Mathf.Max(0f, hit.distance - wallSkinMargin) / maxLeanOffset);
        }
        currentLean = Mathf.Lerp(currentLean, targetLean, Time.deltaTime * leanSmoothSpeed);
        leanPivot.localRotation = Quaternion.Euler(0f, 0f, currentLean * maxLeanAngle + currentMountRoll);
        leanPivot.localPosition = Vector3.Lerp(leanPivot.localPosition, new Vector3(-currentLean * maxLeanOffset, 0f, 0f), Time.deltaTime * 14f);
    }
}



