using UnityEngine;

// REQUIRE Rigidbody, not CharacterController
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    // --- Public Parameters ---

    [Header("Movement")]
    public float moveSpeed = 5f;
    public float jumpForce = 8f;
    public LayerMask groundLayer;
    public Transform groundCheck;

    [Header("Gravity Flip")]
    public KeyCode flipKey = KeyCode.Space;
    public KeyCode jumpKey = KeyCode.LeftControl; // Use a dedicated key for jump
    public float globalGravity = 9.81f;           // Store the magnitude

    [Header("Cameras")]
    public Camera thirdPersonCamera; // Used in Town (TPP)
    public Camera sideViewCamera;    // Used in Cave (2.5D)

    // --- Internals ---
    private Rigidbody rb;
    private bool isFlipped = false;   // True if walking on the ceiling
    private bool isGrounded;
    private bool inCaveMode = false;  // True when using 2.5D/Side camera
    private float horizontalInput;

    // --- Setup ---

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("Rigidbody missing on Player. Cannot use gravity flip mechanic.");
        }
    }

    void Start()
    {
        // 1. Initial Setup
        // Prevent player from tipping over when gravity changes
        rb.freezeRotation = true;
        
        // Ensure starting gravity is downward
        Physics.gravity = new Vector3(0, -globalGravity, 0);

        // 2. Camera Setup (Start in TPP/Town mode)
        SetCameraMode(false); // Start in Third Person (TPP)
    }

    // --- Input & Update ---

    void Update()
    {
        // Input is checked here
        horizontalInput = Input.GetAxis("Horizontal");

        if (Input.GetKeyDown(flipKey))
        {
            FlipGravity();
        }

        if (Input.GetKeyDown(jumpKey) && isGrounded)
        {
            HandleJump();
        }
    }

    void FixedUpdate()
    {
        // Physics and movement application
        GroundCheck();
        HandleMovement();
    }

    // --- Core Mechanics ---

    private void GroundCheck()
    {
        if (!rb || groundCheck == null) return;

        // Check direction depends on whether we are flipped or not
        // When Flipped: 'Ground' is UP relative to the world
        Vector3 checkDirection = isFlipped ? transform.up : -transform.up; 
        
        // Use a small sphere cast/check to see if feet are touching the ground layer
        // Raycast is more precise for 2D/2.5D setups than CheckSphere, but CheckSphere works fine.
        isGrounded = Physics.CheckSphere(groundCheck.position, 0.2f, groundLayer);
        
        // Optional: Dampen residual vertical velocity when grounded
        if (isGrounded && rb.linearVelocity.y * (isFlipped ? 1 : -1) < 0.1f)
        {
            // Only zero out if the velocity is still pulling them *away* from the ground
            // rb.velocity = new Vector3(rb.velocity.x, 0f, 0f); // Be careful with this line!
        }
    }

    private void HandleMovement()
    {
        if (!rb) return;

        // Determine the movement direction based on camera and cave state
        Vector3 camForward = Vector3.forward;
        Vector3 camRight = Vector3.right;
        
        // TPP/Town Mode: Use the camera's rotation for forward/back movement (standard 3D movement)
        if (!inCaveMode && thirdPersonCamera != null)
        {
            Transform camT = thirdPersonCamera.transform;
            camForward = Vector3.ProjectOnPlane(camT.forward, Vector3.up).normalized;
            camRight = Vector3.ProjectOnPlane(camT.right, Vector3.up).normalized;
        } 
        // 2.5D/Cave Mode: Lock movement to X-axis relative to the world
        else if (inCaveMode)
        {
            camForward = Vector3.right; // treat X-axis as 'forward' movement
            camRight = Vector3.zero;
        }

        // Calculate horizontal speed
        Vector3 direction = camForward * horizontalInput;

        // Apply movement velocity, preserving vertical velocity (which is handled by physics.gravity)
        Vector3 targetVelocity = direction * moveSpeed;
        rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);

        // Optional: Rotate player to face direction only in Town Mode
        if (!inCaveMode && direction.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 10f);
        }
    }

    private void HandleJump()
    {
        // Jump force is applied opposite the current gravity direction
        Vector3 jumpDirection = isFlipped ? Vector3.down : Vector3.up; 

        // Reset vertical velocity to ensure consistent jump height
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        
        rb.AddForce(jumpDirection * jumpForce, ForceMode.Impulse);
    }
    
    // --- THE CORE MECHANIC ---

    public void FlipGravity()
    {
        // 1. Toggle the state
        isFlipped = !isFlipped;

        // 2. Flip the GLOBAL Gravity Vector
        if (isFlipped)
        {
            Physics.gravity = new Vector3(0, globalGravity, 0); // Upward gravity
        }
        else
        {
            Physics.gravity = new Vector3(0, -globalGravity, 0); // Downward gravity
        }

        // 3. Flip the Player's orientation visually
        // Flip around the X-axis (forward/back) by 180 degrees
        float rotationAmount = 180f;
        transform.rotation *= Quaternion.Euler(rotationAmount, 0, 0);

        // 4. Clean up velocity to prevent weird artifacts
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Dev 3 Note: This is where the sound/VFX for the flip will be triggered.
        Debug.Log("Gravity Flipped to: " + Physics.gravity);
    }

    // --- Camera & State Transitions ---

    public void EnterCaveMode()
    {
        inCaveMode = true;
        SetCameraMode(true); // Switch to Side/2.5D camera
        // Optional: Reset player rotation to be upright relative to the current ground
        // Note: The FlipGravity() function will be called immediately after this!
    }

    private void SetCameraMode(bool useSideView)
    {
        if (thirdPersonCamera != null) thirdPersonCamera.gameObject.SetActive(!useSideView);
        if (sideViewCamera != null) sideViewCamera.gameObject.SetActive(useSideView);
    }
}