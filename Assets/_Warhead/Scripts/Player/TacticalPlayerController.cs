using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class TacticalPlayerController : MonoBehaviour
{
    [Header("Movement Speeds")]
    public float walkSpeed = 4.5f;
    public float sprintSpeed = 7.5f;
    public float crouchSpeed = 2.2f;
    public float jumpHeight = 1.2f;
    public float gravity = -19.62f;

    [Header("Stance & Camera")]
    public Transform cameraPivot;
    public Transform leanPivot;
    public float mouseSensitivity = 0.15f;
    public float standingHeight = 1.8f;
    public float crouchHeight = 1.15f;
    public float stanceSmoothSpeed = 10f;

    [Header("Tactical Q/E Leaning")]
    public float maxLeanAngle = 16f;
    public float maxLeanOffset = 0.32f;
    public float leanSmoothSpeed = 9f;
    public float headCheckRadius = 0.22f;
    public LayerMask obstructionMask = ~0;

    private CharacterController controller;
    private Vector3 velocity;
    private float xRotation = 0f;
    private bool isCrouching = false;
    private float currentLean = 0f;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        HandleMouseLook();
        HandleMovementAndStance();
        HandleTacticalLean();
    }

    private void HandleMouseLook()
    {
        if (Mouse.current == null || Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float mouseX = mouseDelta.x * mouseSensitivity;
        float mouseY = mouseDelta.y * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -85f, 85f);

        cameraPivot.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);
    }

    private void HandleMovementAndStance()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame)
        {
            isCrouching = !isCrouching;
        }

        float targetHeight = isCrouching ? crouchHeight : standingHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * stanceSmoothSpeed);
        controller.center = new Vector3(0f, controller.height * 0.5f, 0f);

        Vector3 camPos = cameraPivot.localPosition;
        camPos.y = controller.height - 0.15f;
        cameraPivot.localPosition = camPos;

        bool grounded = controller.isGrounded || Physics.CheckSphere(transform.position + Vector3.up * 0.15f, 0.35f, obstructionMask, QueryTriggerInteraction.Ignore);

        if (grounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        if (kb.spaceKey.wasPressedThisFrame && grounded && !isCrouching)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        float z = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
        Vector3 move = (transform.right * x + transform.forward * z).normalized;

        bool isSprinting = kb.leftShiftKey.isPressed && !isCrouching && z > 0.1f && Mathf.Abs(currentLean) < 0.1f;
        float currentSpeed = isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : walkSpeed);

        velocity.y += gravity * Time.deltaTime;
        Vector3 finalDisplacement = (move * currentSpeed) + new Vector3(0f, velocity.y, 0f);
        controller.Move(finalDisplacement * Time.deltaTime);
    }

    private void HandleTacticalLean()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        float targetLean = 0f;
        if (kb.qKey.isPressed) targetLean += 1f;
        if (kb.eKey.isPressed) targetLean -= 1f;

        if (Mathf.Abs(targetLean) > 0.01f)
        {
            Vector3 leanDir = -transform.right * targetLean;
            if (Physics.SphereCast(cameraPivot.position, headCheckRadius, leanDir, out RaycastHit hit, maxLeanOffset, obstructionMask, QueryTriggerInteraction.Ignore))
            {
                float safeRatio = Mathf.Clamp01(hit.distance / maxLeanOffset);
                targetLean *= safeRatio;
            }
        }

        currentLean = Mathf.Lerp(currentLean, targetLean, Time.deltaTime * leanSmoothSpeed);

        leanPivot.localRotation = Quaternion.Euler(0f, 0f, currentLean * maxLeanAngle);
        leanPivot.localPosition = new Vector3(-currentLean * maxLeanOffset, 0f, 0f);
    }
}
