using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [FormerlySerializedAs("moveSpeed")]
    [SerializeField] private float moveForce = 20f;
    [SerializeField] private float brakeForce = 10f;
    [SerializeField] private float jumpForce = 7.5f;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private float fallResetHeight = 0f;
    [SerializeField] private float jumpVelocityThreshold = 0.1f;
    [SerializeField] private bool brakeWhileGrounded = false;
    [SerializeField] private bool brakeWhileAirborne = true;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;

    private Rigidbody rb;
    private Vector2 moveInput;
    private bool jumpRequest;
    private bool isGrounded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true; // stops uncontrolled rolling
        isGrounded = SampleGroundedState();
    }

    private void OnEnable()
    {
        moveAction?.action.Enable();
        jumpAction?.action.Enable();
    }

    private void OnDisable()
    {
        moveAction?.action.Disable();
        jumpAction?.action.Disable();
    }

    private void Update()
    {
        ReadMoveInput();           // poll move input every frame
        QueueJumpIfRequested();    // latch jump presses between physics ticks
        CheckFallDeath();          // kill the player if they fell too far
    }

    private void FixedUpdate()
    {
        isGrounded = SampleGroundedState(); // authoritative ground read happens on physics step
        ApplyMovementForces();              // apply acceleration or braking forces
        ApplyJumpIfQueued();                // fire jump impulse when request is valid
    }

    private void ReadMoveInput()
    {
        moveInput = moveAction != null
            ? moveAction.action.ReadValue<Vector2>()
            : Vector2.zero;
    }

    private void QueueJumpIfRequested()
    {
        if (jumpAction == null)
        {
            return;
        }

        if (jumpAction.action.WasPressedThisFrame() && isGrounded && Mathf.Abs(rb.linearVelocity.y) <= jumpVelocityThreshold)
        {
            jumpRequest = true;
        }
    }

    private void CheckFallDeath()
    {
        if (transform.position.y < fallResetHeight)
        {
            GameOver();
        }
    }

    private bool SampleGroundedState()
    {
        return Physics.CheckSphere(
            transform.position,
            groundCheckRadius,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
    }

    private void ApplyMovementForces()
    {
        Vector3 move = new Vector3(moveInput.x, 0f, moveInput.y);
        float moveMagnitude = move.sqrMagnitude;
        if (moveMagnitude > 1f)
        {
            move.Normalize();
            moveMagnitude = 1f;
        }

        if (moveMagnitude > 0f)
        {
            rb.AddForce(move * moveForce, ForceMode.Acceleration);
            return;
        }

        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        ApplyBrakingForce(horizontalVelocity); // only runs when no movement input
    }

    private void ApplyBrakingForce(Vector3 horizontalVelocity)
    {
        bool shouldBrake = (isGrounded && brakeWhileGrounded) || (!isGrounded && brakeWhileAirborne);
        if (!shouldBrake || horizontalVelocity.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        rb.AddForce(-horizontalVelocity * brakeForce, ForceMode.Acceleration); // oppose current planar motion
    }

    private void ApplyJumpIfQueued()
    {
        if (!jumpRequest)
        {
            return;
        }

        if (!isGrounded)
        {
            jumpRequest = false;
            return;
        }

        if (Mathf.Abs(rb.linearVelocity.y) > jumpVelocityThreshold)
        {
            jumpRequest = false;
            return;
        }

        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;
        rb.linearVelocity = velocity;
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        jumpRequest = false;
    }

    private void GameOver()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver();
        }
        Destroy(gameObject);
        enabled = false; // Stop Update from running
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Check if player touched the finish platform
        if (collision.gameObject.CompareTag("Finish"))
        {
            LevelComplete();
        }
    }

    private void LevelComplete()
    {
        enabled = false; // Stop Update from running so player can't move anymore
        Debug.Log("You made it!");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerLevelComplete();
        }
        Destroy(gameObject, 4f);
    }
}
