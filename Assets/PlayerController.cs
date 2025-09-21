using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    public float crouchSpeed = 2f;
    public float jumpHeight = 3f;
    public float gravity = -9.81f;

    [Header("Crouch Settings")]
    public float crouchHeight = 1f;
    public float standingHeight = 2f;
    public float crouchTransitionSpeed = 10f;

    [Header("Camera Settings")]
    public Camera firstPersonCamera;
    public Camera thirdPersonCamera;
    public KeyCode cameraSwapKey = KeyCode.V;

    [Header("Input Keys")]
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode sprintKey = KeyCode.LeftShift;
    public KeyCode crouchKey = KeyCode.LeftControl;

    private CharacterController controller;
    private Vector3 velocity;
    private bool isGrounded;
    private bool isSprinting;
    private bool isCrouching;
    private bool isFirstPerson = true;

    private float currentSpeed;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        currentSpeed = walkSpeed;

        SetCameraMode(isFirstPerson);

        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        GroundCheck();
        HandleInput();
        MovePlayer();
        ApplyGravity();
        HandleCameraSwap();
        StateHandler();
    }

    private void GroundCheck()
    {
        isGrounded = controller.isGrounded;
        if (isGrounded && velocity.y < 0) velocity.y = -2f;
    }

    private void HandleInput()
    {
        isSprinting = Input.GetKey(sprintKey) && isGrounded && !isCrouching;

        if (Input.GetKeyDown(crouchKey)) isCrouching = !isCrouching;

        if (Input.GetKeyDown(jumpKey) && isGrounded)
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
    }

    private void MovePlayer()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        Vector3 direction = new Vector3(horizontal, 0, vertical).normalized;

        if (direction.magnitude >= 0.1f)
        {
            float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg + Camera.main.transform.eulerAngles.y;

            if (!isFirstPerson) transform.rotation = Quaternion.Euler(0, targetAngle, 0);

            Vector3 moveDir = Quaternion.Euler(0, targetAngle, 0) * Vector3.forward;

            controller.Move(moveDir.normalized * currentSpeed * Time.deltaTime);
        }

        HandleCrouch();
    }

    private void ApplyGravity()
    {
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    private void HandleCrouch()
    {
        float targetHeight = isCrouching ? crouchHeight : standingHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);

        if (isFirstPerson && firstPersonCamera != null)
        {
            Vector3 camPos = firstPersonCamera.transform.localPosition;
            camPos.y = controller.height - 0.2f;
            firstPersonCamera.transform.localPosition = camPos;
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
        if (firstPersonCamera != null && thirdPersonCamera != null)
        {
            firstPersonCamera.gameObject.SetActive(firstPerson);
            thirdPersonCamera.gameObject.SetActive(!firstPerson);
        }
    }

    private void StateHandler()
    {
        if (!isGrounded)
        {
            currentSpeed = walkSpeed; // Cannot sprint or crouch in air
        }
        else if (isCrouching)
        {
            currentSpeed = crouchSpeed;
        }
        else if (isSprinting)
        {
            currentSpeed = sprintSpeed;
        }
        else
        {
            currentSpeed = walkSpeed;
        }
    }
}
