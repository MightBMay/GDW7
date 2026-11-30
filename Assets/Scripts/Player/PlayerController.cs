using Sirenix.OdinInspector;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// Rigidbody-based first person controller with step climbing and slope walking limits.<br/>
///
/// <br/>SETUP:
/// <br/>- Attach to a GameObject whose pivot sits at the character's FEET/BOTTOM.
/// 
/// <br/>- Add and size a CapsuleCollider to the Object.
/// 
/// <br/>- Create an empty child GameObject ("CameraHolder") at eye height, put your
///   Camera under it, and assign it to the Camera Holder field.
///   
/// <br/>- Set Ground Mask to whatever layers count as walkable geometry.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour {
    [Tooltip("Empty child transform the camera sits under. Only this rotates up/down.")]
    [SerializeField] private Transform cameraHolder;

    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float groundAcceleration = 14f;
    [Range(0f, 1f)]
    [SerializeField] private float airControlMultiplier = 0.35f;

    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -25f;
    [Tooltip("Small downward push applied while grounded. Keeps the player stuck to slopes/stairs instead of bouncing.")]
    [SerializeField] private float groundStickForce = 3f;

    [SerializeField, NumericStep(step: 0.01f, minValue: 0.01f, maxValue: 10) ] private float mouseSensitivity = 2f;
    [SerializeField] private float maxLookAngle = 85f;


    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float groundCheckDistance = 0.15f;


    [Tooltip("Steepest surface angle, in degrees, that counts as walkable. Anything steeper is treated as a wall and the player slides back down it.")]
    [Range(0f, 89f)]
    [SerializeField] private float maxSlopeAngle = 45f;
    [Tooltip("How fast the player slides down a too-steep slope.")]
    [SerializeField] private float slideAcceleration = 15f;


    [Tooltip("Tallest ledge/stair the player can climb without jumping.")]
    [SerializeField] private float maxStepHeight = 0.3f;
    [Tooltip("How far ahead of the player to check for a step.")]
    [SerializeField] private float stepCheckDistance = 0.5f;
    [Tooltip("How fast the player is raised onto a detected step.")]
    [SerializeField] private float stepClimbSpeed = 8f;
    [Tooltip("Height above the feet the 'is something blocking me' ray starts at. Keep small.")]
    [SerializeField] private float lowerStepRayHeight = 0.05f;

    private Rigidbody rb;
    private CapsuleCollider capsule;

    private Vector2 moveInput;
    private Vector2 lookDelta;
    private bool sprintHeld;
    private bool jumpQueued;
    private float cameraPitch;

    private bool isGrounded;
    private bool onWalkableSlope;
    private Vector3 groundNormal = Vector3.up;

    public bool IsGrounded => isGrounded;
    public bool IsSprinting => sprintHeld && moveInput.sqrMagnitude > 0.01f;

    internal PlayerInputActions playerInput;

    private void Awake() {

        playerInput = new PlayerInputActions();

        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();

        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }


    void SubscribeToInputEvents() {
        //playerInput.Player.Jump.performed += QueueJump;
    }

    void UnsubscribeToInputEvents() {
        //playerInput.Player.Jump.performed -= QueueJump;
    }

    private void OnEnable() {
        playerInput.Enable();
        SubscribeToInputEvents();
    }

    private void OnDisable() {
        playerInput.Disable();
        UnsubscribeToInputEvents();
    }


    private void Update() {
        ReadInput();
        ApplyLook();
    }

    private void FixedUpdate() {
        CheckGround();
        //HandleStep();
        HandleMovement();
        HandleJump();
        ApplyGravity();
    }

    private void ReadInput() {


        moveInput = playerInput.Player.Move.ReadValue<Vector2>();
        lookDelta = playerInput.Player.Look.ReadValue<Vector2>();
        sprintHeld = playerInput.Player.Sprint.IsPressed();

        if (playerInput.Player.Jump.WasPressedThisFrame()) jumpQueued = true;
    }

    //void QueueJump(InputAction.CallbackContext ctx) { jumpQueued = true; }

    [SerializeField] float yaw;

    private void ApplyLook() {
        yaw += lookDelta.x * mouseSensitivity;
        transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

        cameraPitch = Mathf.Clamp(
            cameraPitch - lookDelta.y * mouseSensitivity,
            -maxLookAngle,
            maxLookAngle
        );

        if (cameraHolder != null)
            cameraHolder.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void CheckGround() {
        float radius = capsule.radius * 0.9f;
        Vector3 origin = GetFeetPosition() + Vector3.up * (radius + 0.05f);

        if (Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit,
                groundCheckDistance + 0.05f, groundMask, QueryTriggerInteraction.Ignore)) {
            isGrounded = true;
            groundNormal = hit.normal;
            onWalkableSlope = Vector3.Angle(groundNormal, Vector3.up) <= maxSlopeAngle;
        } else {
            isGrounded = false;
            groundNormal = Vector3.up;
            onWalkableSlope = false;
        }
    }

    private void HandleStep() {
        if (!isGrounded) return;

        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (horizontalVelocity.sqrMagnitude < 0.01f) return;
        Vector3 moveDir = horizontalVelocity.normalized;

        Vector3 feet = GetFeetPosition();
        float castDistance = capsule.radius + stepCheckDistance;

        // a ray just above the feet finds anything tall enough to block walking.
        Vector3 lowerOrigin = feet + Vector3.up * lowerStepRayHeight;
        bool blocked = Physics.Raycast(lowerOrigin, moveDir, castDistance, groundMask);
        if (!blocked) return;

        // a second ray at the max step height. If it's clear, the obstacle is
        // short enough to climb.
        Vector3 upperOrigin = feet + Vector3.up * maxStepHeight;
        bool tooTall = Physics.Raycast(upperOrigin, moveDir, castDistance, groundMask);
        if (tooTall) return;

        rb.position += Vector3.up * (stepClimbSpeed * Time.fixedDeltaTime);
    }



    private void HandleJump() {
        // jumping off a toosteep slope is disallowed.
        if (jumpQueued && isGrounded && onWalkableSlope) {
            float jumpVelocity = Mathf.Sqrt(2f * -gravity * jumpHeight);
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpVelocity, rb.linearVelocity.z);
        }
        jumpQueued = false;
    }

    private void HandleMovement() {
        Vector3 targetDir = transform.TransformDirection(new Vector3(moveInput.x, 0f, moveInput.y));
        targetDir = Vector3.ClampMagnitude(targetDir, 1f);

        float targetSpeed = sprintHeld ? sprintSpeed : walkSpeed;
        Vector3 targetVelocity = targetDir * targetSpeed;
        Vector3 currentVelocity = rb.linearVelocity;

        if (isGrounded && onWalkableSlope) {
            // follow the surface, but keep full speed along it
            float speed = targetVelocity.magnitude;
            targetVelocity = Vector3.ProjectOnPlane(targetVelocity, groundNormal).normalized * speed;
        } else if (!isGrounded) {
            // don't let air control touch vertical velocity (jumps/gravity)
            targetVelocity.y = currentVelocity.y;
        }

        float accel = isGrounded ? groundAcceleration : groundAcceleration * airControlMultiplier;
        rb.linearVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, accel * Time.fixedDeltaTime);

        if (isGrounded && !onWalkableSlope) {
            Vector3 slideDir = Vector3.ProjectOnPlane(Vector3.down, groundNormal).normalized;
            rb.linearVelocity += slideDir * (slideAcceleration * Time.fixedDeltaTime);
        }
    }

    private void ApplyGravity() {
        if (!isGrounded) {
            rb.linearVelocity += Vector3.up * (gravity * Time.fixedDeltaTime);
            return;
        }

        // stick force only on (near) flat ground; slopes are handled by the projection above
        bool flatGround = groundNormal.y > 0.999f;
        if (flatGround && rb.linearVelocity.y < 0f && moveInput.sqrMagnitude >= 0.1f)
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, -groundStickForce, rb.linearVelocity.z);
    }

    private Vector3 GetFeetPosition() {
        Vector3 worldCenter = transform.TransformPoint(capsule.center);
        return worldCenter - transform.up * (capsule.height * 0.5f);
    }

#if UNITY_EDITOR

    private void OnDrawGizmosSelected() {

        if (capsule == null) capsule = GetComponent<CapsuleCollider>();
        Vector3 feet = GetFeetPosition();

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(feet, capsule.radius * 0.9f);

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(feet, feet + Vector3.up * maxStepHeight);

    }

#endif
}