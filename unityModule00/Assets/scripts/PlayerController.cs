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
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundMask = ~0; // default to all layers unless overridden
    [SerializeField] private float fallResetHeight = 0f;
    [SerializeField] private float jumpVelocityThreshold = 0.1f;
    [SerializeField] private bool brakeWhileGrounded = false;
    [SerializeField] private bool brakeWhileAirborne = true;
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;

    private Rigidbody rb;
    private Vector2 moveInput;
    private bool jumpRequest;
    private bool isGrounded;
    private Vector3 respawnPosition;
    private Quaternion respawnRotation;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        CacheRespawnTransform();
    }

    private void OnEnable()
    {
        CacheRespawnTransform();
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
        moveInput = moveAction != null
            ? moveAction.action.ReadValue<Vector2>()
            : Vector2.zero;

        isGrounded = IsGrounded();

        if (jumpAction != null && jumpAction.action.WasPressedThisFrame() && isGrounded && Mathf.Abs(rb.linearVelocity.y) <= jumpVelocityThreshold)
        {
            jumpRequest = true;
        }

        if (transform.position.y < fallResetHeight)
        {
            GameOver();
        }
    }

    private void FixedUpdate()
    {
        Vector3 move = new Vector3(moveInput.x, 0f, moveInput.y);
        float moveMagnitude = move.sqrMagnitude;
        if (moveMagnitude > 1f)
        {
            move.Normalize();
            moveMagnitude = 1f;
        }

        isGrounded = IsGrounded();

        if (moveMagnitude > 0f)
        {
            rb.AddForce(move * moveForce, ForceMode.Acceleration);
        }
        else
        {
            bool shouldBrake = (isGrounded && brakeWhileGrounded) || (!isGrounded && brakeWhileAirborne);
            if (shouldBrake)
            {
                Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                if (horizontalVelocity.sqrMagnitude > 0.0001f)
                {
                    rb.AddForce(-horizontalVelocity * brakeForce, ForceMode.Acceleration);
                }
            }
        }

        if (jumpRequest && isGrounded && Mathf.Abs(rb.linearVelocity.y) <= jumpVelocityThreshold)
        {
            Vector3 velocity = rb.linearVelocity;
            velocity.y = 0f;
            rb.linearVelocity = velocity;
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            jumpRequest = false;
        }
        else if (jumpRequest && isGrounded == false)
        {
            jumpRequest = false;
        }
    }

    private bool IsGrounded()
    {
        Vector3 checkPosition = groundCheck != null ? groundCheck.position : transform.position;
        int mask = groundMask.value != 0 ? groundMask.value : Physics.DefaultRaycastLayers;
        return Physics.CheckSphere(checkPosition, groundCheckRadius, mask, QueryTriggerInteraction.Ignore);
    }

    private void CacheRespawnTransform()
    {
        if (respawnPoint != null)
        {
            respawnPosition = respawnPoint.position;
            respawnRotation = respawnPoint.rotation;
        }
        else
        {
            respawnPosition = transform.position;
            respawnRotation = transform.rotation;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        CacheRespawnTransform();
    }
#endif

    private void ResetToRespawn()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(respawnPosition, respawnRotation);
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
        enabled = false; // Stop Update from running
        Debug.Log("You made it!");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerLevelComplete();
        }
        Destroy(gameObject, 4f);
    }
}
