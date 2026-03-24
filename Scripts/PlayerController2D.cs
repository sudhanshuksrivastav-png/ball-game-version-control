using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
[DisallowMultipleComponent]
public class PlayerController2D : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;            // Horizontal speed when moving left/right
    [SerializeField] private float jumpForce = 12f;           // Upward impulse strength for a jump

    [Header("Grounding")]
    [SerializeField] private Transform groundCheck;           // Empty child placed at the player's feet
    [SerializeField] private float groundCheckRadius = 0.2f;  // Size of the circle used to detect ground beneath feet
    [SerializeField] private LayerMask groundMask;            // Regular ground layers (excludes one-way, we add that in code)
    [SerializeField] private string oneWayPlatformLayer = "OneWayPlatform"; // Name of the one-way platform layer in the project
    [SerializeField] private float dropThroughDuration = 0.35f; // How long we ignore the platform when dropping
    [SerializeField] private float dropInputBuffer = 0.2f;      // Time window to catch a down press before jump

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private int oneWayLayerIndex;
    private bool droppingThroughPlatform;
    private float horizontalInput;
    private bool jumpQueued;
    private float dropBufferTimer;            // Counts down after pressing down; enables drop if jump is pressed soon after
    private Collider2D[] playerColliders;     // All colliders on the player so we can ignore a specific platform collider

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        oneWayLayerIndex = LayerMask.NameToLayer(oneWayPlatformLayer);
        if (oneWayLayerIndex == -1)
        {
            Debug.LogWarning($"One-way platform layer '{oneWayPlatformLayer}' is not defined. Drop-through will be disabled until the layer exists.");
        }

        playerColliders = GetComponents<Collider2D>();
    }

    private void Update()
    {
        horizontalInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetButtonDown("Jump"))
        {
            jumpQueued = true;
        }

        // Buffer the "down" input so the player can press down slightly before hitting jump.
        if (Input.GetAxisRaw("Vertical") < -0.5f)
        {
            dropBufferTimer = dropInputBuffer;
        }
        else
        {
            dropBufferTimer = Mathf.Max(0f, dropBufferTimer - Time.deltaTime);
        }

        HandleFlip();
        UpdateAnimations();
    }

    private void FixedUpdate()
    {
        Move(horizontalInput);
        HandleJumpAndDrop();
    }

    private void Move(float direction)
    {
        // Only affect the x component; keep current y velocity untouched.
        rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
    }

    private void HandleJumpAndDrop()
    {
        bool grounded = IsGrounded(); // True if feet overlap ground or one-way platform layers

        if (!jumpQueued)
        {
            return;
        }

        // Consume the drop buffer over time in FixedUpdate for consistent physics timing.
        dropBufferTimer = Mathf.Max(0f, dropBufferTimer - Time.fixedDeltaTime);
        bool wantsToDrop = dropBufferTimer > 0f;
        if (wantsToDrop && grounded && OnOneWayPlatform() && !droppingThroughPlatform)
        {
            StartCoroutine(DropThroughPlatform());
            jumpQueued = false;
            dropBufferTimer = 0f;
            return;
        }

        if (grounded)
        {
            // Reset downward velocity before applying an impulse jump for a consistent height.
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
        }

        jumpQueued = false;
    }

    private bool IsGrounded()
    {
        if (groundCheck == null)
        {
            return false;
        }

        LayerMask mask = groundMask;
        if (oneWayLayerIndex != -1)
        {
            mask |= 1 << oneWayLayerIndex;
        }

        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, mask);
    }

    private bool OnOneWayPlatform()
    {
        return GetOneWayPlatformCollider() != null;
    }

    private IEnumerator DropThroughPlatform()
    {
        droppingThroughPlatform = true; // Flag stops re-entry while already dropping
        Collider2D platformCollider = GetOneWayPlatformCollider(); // The specific platform we stand on

        if (platformCollider != null)
        {
            foreach (var col in playerColliders)
            {
                if (col != null && col.enabled && !col.isTrigger)
                {
                    Physics2D.IgnoreCollision(col, platformCollider, true);
                }
            }
        }
        else
        {
            // Fallback: ignore the entire layer if we didn't find a specific platform collider.
            Physics2D.IgnoreLayerCollision(gameObject.layer, oneWayLayerIndex, true);
        }

        // Nudge downward to ensure we separate from the platform during the ignore window.
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        rb.AddForce(Vector2.down * jumpForce * 0.5f, ForceMode2D.Impulse);
        yield return new WaitForSeconds(dropThroughDuration);

        if (platformCollider != null)
        {
            foreach (var col in playerColliders)
            {
                if (col != null && col.enabled && !col.isTrigger)
                {
                    Physics2D.IgnoreCollision(col, platformCollider, false);
                }
            }
        }
        else
        {
            // Re-enable collision with the layer if we ignored it above.
            Physics2D.IgnoreLayerCollision(gameObject.layer, oneWayLayerIndex, false);
        }

        droppingThroughPlatform = false;
    }

    private Collider2D GetOneWayPlatformCollider()
    {
        if (groundCheck == null || oneWayLayerIndex == -1)
        {
            return null;
        }

        // Check only the one-way layer beneath the feet; returns the collider if overlapping.
        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, 1 << oneWayLayerIndex);
    }

    private void UpdateAnimations()
    {
        bool grounded = IsGrounded();
        bool walking = Mathf.Abs(horizontalInput) > 0.05f && grounded;
        bool jumping = !grounded;

        if (animator == null)
        {
            return;
        }

        animator.SetBool("Idle", grounded && !walking);
        animator.SetBool("Walk", walking);
        animator.SetBool("Jump", jumping);
    }

    private void HandleFlip()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        if (horizontalInput > 0.05f)
        {
            spriteRenderer.flipX = false;
        }
        else if (horizontalInput < -0.05f)
        {
            spriteRenderer.flipX = true;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
