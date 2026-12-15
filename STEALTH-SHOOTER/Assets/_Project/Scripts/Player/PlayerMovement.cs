using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 6f;
    [SerializeField] private float crouchSpeed = 3f;
    [SerializeField] private float jumpHeight = 1.4f;
    [SerializeField] private float gravity = -20f;

    [Header("Crouch & Camera")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float standHeight = 2f;
    [SerializeField] private float crouchHeight = 1.2f;
    [SerializeField] private float standCameraY = 1.6f;
    [SerializeField] private float crouchCameraY = 0.95f;
    [SerializeField] private float crouchTransitionSpeed = 12f;
    [SerializeField] private LayerMask ceilingMask;

    [Header("Stealth Detection")]
    [SerializeField] private float baseDetectionRadius = 8f;
    [SerializeField] private float crouchDetectionRadius = 6.5f;
    [SerializeField] private float normalWalkNoiseRadius = 7.5f;
    [SerializeField] private float sneakNoiseRadius = 0f;
    [SerializeField] private float noiseRadiusWhenJump = 10f;

    private CharacterController controller;
    private float verticalVelocity;
    private float jumpNoiseTimer;

    public bool IsCrouching { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsSneaking => IsCrouching && IsMoving;
    public bool IsJumpingNoise => jumpNoiseTimer > 0f;

    public float EffectiveDetectionRadius
    {
        get
        {
            float radius = IsCrouching ? crouchDetectionRadius : baseDetectionRadius;

            if (jumpNoiseTimer > 0f)
            {
                radius = Mathf.Max(radius, noiseRadiusWhenJump);
            }
            else if (IsSneaking)
            {
                radius = Mathf.Max(radius, sneakNoiseRadius);
            }
            else if (IsMoving)
            {
                radius = Mathf.Max(radius, normalWalkNoiseRadius);
            }

            return radius;
        }
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (jumpNoiseTimer > 0f)
        {
            jumpNoiseTimer -= Time.deltaTime;
        }

        float h = 0f;
        float v = 0f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;

        bool wantsCrouch = kb.cKey.isPressed || kb.leftCtrlKey.isPressed;
        if (!wantsCrouch && IsCrouching)
        {
            // Kiểm tra trần/kệ phía trên trước khi đứng dậy
            float checkDist = standHeight - crouchHeight + 0.1f;
            Vector3 origin = transform.position + Vector3.up * crouchHeight;
            bool blockedAbove = ceilingMask.value != 0 &&
                                Physics.Raycast(origin, Vector3.up, checkDist, ceilingMask);
            if (!blockedAbove)
            {
                IsCrouching = false;
            }
        }
        else if (wantsCrouch)
        {
            IsCrouching = true;
        }

        float targetHeight = IsCrouching ? crouchHeight : standHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
        controller.center = new Vector3(0f, controller.height * 0.5f, 0f);

        if (cameraTransform != null)
        {
            float targetCamY = IsCrouching ? crouchCameraY : standCameraY;
            Vector3 camLocalPos = cameraTransform.localPosition;
            camLocalPos.y = Mathf.Lerp(camLocalPos.y, targetCamY, crouchTransitionSpeed * Time.deltaTime);
            cameraTransform.localPosition = camLocalPos;
        }

        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;
        if (cameraTransform != null)
        {
            forward = cameraTransform.forward;
            forward.y = 0f;
            forward.Normalize();

            right = cameraTransform.right;
            right.y = 0f;
            right.Normalize();
        }

        Vector3 moveDir = new Vector3(h, 0f, v);
        IsMoving = moveDir.sqrMagnitude > 0.001f;
        if (IsMoving)
        {
            moveDir = (forward * v + right * h).normalized;
        }

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        if (kb.spaceKey.wasPressedThisFrame && controller.isGrounded)
        {
            if (IsCrouching)
            {
                IsCrouching = false;
                controller.height = standHeight;
                controller.center = new Vector3(0f, standHeight * 0.5f, 0f);
            }
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpNoiseTimer = 0.6f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        float speed = IsCrouching ? crouchSpeed : walkSpeed;
        Vector3 velocity = moveDir * speed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);
    }
}