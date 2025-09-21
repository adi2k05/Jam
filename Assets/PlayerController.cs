using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float crouchSpeed = 2f;
    public float jumpHeight = 3f;
    public float gravity = -9.81f;

    [Header("Crouch")]
    public float standingHeight = 2f;
    public float crouchHeight = 1f;
    public float crouchTransitionSpeed = 10f;

    [Header("Cameras (No Cinemachine)")]
    public Camera firstPersonCamera;
    public Camera thirdPersonCamera;
    public KeyCode cameraSwapKey = KeyCode.V;

    [Header("Keys")]
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode sprintKey = KeyCode.LeftShift;
    public KeyCode crouchKey = KeyCode.LeftControl;

    // Internals
    private CharacterController controller;
    private Camera activeCam;                 // cached active camera
    private Vector3 velocity;
    private float currentSpeed;
    private bool isGrounded;
    private bool isSprinting;
    private bool isCrouching;
    private bool isFirstPerson = true;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!controller)
        {
            Debug.LogError("CharacterController missing on Player.");
        }
    }

    void Start()
    {
        // Ensure controller has a sensible starting height
        if (controller) controller.height = standingHeight;

        // Pick initial camera safely
        activeCam = (isFirstPerson ? firstPersonCamera : thirdPersonCamera);
        if (activeCam == null)
        {
            // Last-resort fallback (can still be null if no camera is tagged)
            activeCam = Camera.main;
        }

        SetCameraMode(isFirstPerson);

        currentSpeed = walkSpeed;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        GroundCheck();
        HandleInput();
        MovePlayer();       // line ~80 in prior versions now safe
        ApplyGravity();
        HandleCameraSwap();
        StateHandler();
    }

    private void GroundCheck()
    {
        if (!controller) return;
        isGrounded = controller.isGrounded;
        if (isGrounded && velocity.y < 0f) velocity.y = -2f;
    }

    private void HandleInput()
    {
        isSprinting = Input.GetKey(sprintKey) && isGrounded && !isCrouching;

        if (Input.GetKeyDown(crouchKey))
        {
            isCrouching = !isCrouching;
        }

        if (Input.GetKeyDown(jumpKey) && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
    }

    private void MovePlayer()
    {
        if (!controller) return; // Guard against missing component

        float horizontal = Input.GetAxis("Horizontal");
        float vertical   = Input.GetAxis("Vertical");
        Vector3 inputDir = new Vector3(horizontal, 0f, vertical).normalized;

        // Safely get camera yaw; zero if no camera available
        float camYaw = (activeCam != null) ? activeCam.transform.eulerAngles.y : 0f;

        if (inputDir.sqrMagnitude >= 0.01f)
        {
            float targetAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + camYaw;

            // Only rotate avatar in third-person
            if (!isFirstPerson)
                transform.rotation = Quaternion.Euler(0f, targetAngle, 0f);

            Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
            controller.Move(moveDir.normalized * currentSpeed * Time.deltaTime);
        }

        HandleCrouch();
    }

    private void ApplyGravity()
    {
        if (!controller) return;
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    private void HandleCrouch()
    {
        if (!controller) return;

        float targetHeight = isCrouching ? crouchHeight : standingHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);

        // Adjust FP camera height to match controller
        if (isFirstPerson && firstPersonCamera != null)
        {
            Vector3 camLocal = firstPersonCamera.transform.localPosition;
            camLocal.y = controller.height - 0.2f;
            firstPersonCamera.transform.localPosition = camLocal;
        }
    }

    private void HandleCameraSwap()
    {
        if (Input.GetKeyDown(cameraSwapKey))
        {
            isFirstPerson = !isFirstPerson;
            SetCameraMode(isFirstPerson);
        }
    }

    private void SetCameraMode(bool firstPerson)
    {
        // Enable/disable and cache active camera safely
        if (firstPersonCamera != null) firstPersonCamera.gameObject.SetActive(firstPerson);
        if (thirdPersonCamera  != null) thirdPersonCamera.gameObject.SetActive(!firstPerson);

        activeCam = firstPerson ? firstPersonCamera : thirdPersonCamera;

        // Fallback if neither is assigned; try tagged MainCamera once
        if (activeCam == null)
        {
            activeCam = Camera.main; // may still be null if no camera is tagged
        }
    }

    private void StateHandler()
    {
        if (!isGrounded)
            currentSpeed = walkSpeed; // no sprint/crouch in air
        else if (isCrouching)
            currentSpeed = crouchSpeed;
        else if (isSprinting)
            currentSpeed = sprintSpeed;
        else
            currentSpeed = walkSpeed;
    }
}
